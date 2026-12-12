namespace PerfBench;

using System.Data.Common;
using System.Globalization;
using System.Text.RegularExpressions;

using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;

using MySql.Data.MySqlClient;

using Npgsql;

/// <summary>
/// The database the seeder writes to: SQLite (a file), SQL Server, MySQL / MariaDB or PostgreSQL. The SQL of the
/// seeder writes the identifiers as {Name}; they are replaced by the quoted names of the database (the case of the
/// names can differ between the OrmLite and the EF schema of PostgreSQL, so the real names are looked up).
/// </summary>
internal sealed partial class Db : IDisposable
{
    private readonly Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase);

    // the exact names, to prefer a name with the case the SQL wrote when two tables differ in case (ID and Id)
    private readonly HashSet<string> exactNames = new(StringComparer.Ordinal);

    // the columns of each table: a column of a table is looked up there first
    private readonly Dictionary<string, Dictionary<string, string>> tableColumns = new(StringComparer.OrdinalIgnoreCase);

    private Db(DbKind kind, DbConnection connection)
    {
        this.Kind = kind;
        this.Connection = connection;
    }

    public DbKind Kind { get; }

    public DbConnection Connection { get; }

    /// <summary>
    /// Opens the database: provider Sqlite (connection = the file), SqlServer, MySql or PostgreSQL.
    /// </summary>
    public static Db Open(string provider, string connection)
    {
        var kind = Enum.Parse<DbKind>(provider, ignoreCase: true);

        DbConnection db = kind switch
        {
            DbKind.Sqlite => new SqliteConnection($"Data Source={connection};Pooling=False"),
            DbKind.SqlServer => new SqlConnection(connection),
            DbKind.MySql => new MySqlConnection(connection),
            DbKind.PostgreSql => new NpgsqlConnection(connection),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        };

        db.Open();

        var result = new Db(kind, db);
        result.LoadNames();

        return result;
    }

    public void Dispose() => this.Connection.Dispose();

    /// <summary>
    /// The quoted name of a table or column, with the case it has in the database.
    /// </summary>
    public string Quote(string name) => this.QuoteName(this.exactNames.Contains(name) ? name : this.names.GetValueOrDefault(name, name));

    /// <summary>
    /// The quoted name of a column of a table, with the case it has in that table.
    /// </summary>
    public string Quote(string table, string column) =>
        this.tableColumns.TryGetValue(table, out var columns) && columns.TryGetValue(column, out var found)
            ? this.QuoteName(found)
            : this.Quote(column);

    private string QuoteName(string real)
    {

        return this.Kind switch
        {
            DbKind.SqlServer => $"[{real}]",
            DbKind.MySql => $"`{real}`",
            _ => $"\"{real}\""
        };
    }

    /// <summary>
    /// Replaces the {Name} identifiers of the SQL by the quoted names.
    /// </summary>
    public string Sql(string sql) => Identifier().Replace(sql, m => this.Quote(m.Groups[1].Value));

    /// <summary>
    /// The SQL that returns the key of the row the insert added.
    /// </summary>
    public string InsertReturningKey(string insert, string table, string key) =>
        this.Kind switch
        {
            DbKind.Sqlite => $"{insert}; select last_insert_rowid();",
            DbKind.SqlServer => $"{insert}; select cast(scope_identity() as bigint);",
            DbKind.MySql => $"{insert}; select last_insert_id();",
            _ => $"{insert} returning {this.Quote(table, key)}"
        };

    /// <summary>
    /// A select of the first row (a sub-query): top 1 on SQL Server, limit 1 elsewhere.
    /// </summary>
    public string First(string columns, string rest) =>
        this.Kind == DbKind.SqlServer ? $"select top 1 {columns} {rest}" : $"select {columns} {rest} limit 1";

    /// <summary>
    /// The statistics of the tables are updated after the seeding, like SQLite's analyze.
    /// </summary>
    public string Analyze(params string[] tables) =>
        this.Kind switch
        {
            DbKind.SqlServer => "exec sp_updatestats",
            DbKind.MySql => $"analyze table {string.Join(", ", tables.Select(this.Quote))}",
            _ => "analyze"
        };

    public DbCommand Command(string sql, DbTransaction transaction, params (string Name, object Value)[] parameters)
    {
        var command = this.Connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = this.Sql(sql);
        command.CommandTimeout = 600;

        foreach (var (name, value) in parameters)
        {
            AddParameter(command, name, value);
        }

        return command;
    }

    public static void AddParameter(DbCommand command, string name, object value, Type type = null)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;

        // a null without a type is text for SqlClient, which SQL Server does not convert to varbinary
        if (value is null or DBNull && type == typeof(byte[]))
        {
            parameter.DbType = System.Data.DbType.Binary;
        }
        command.Parameters.Add(parameter);
    }

    public T Scalar<T>(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = this.Command(sql, null, parameters);

        var result = command.ExecuteScalar();

        return result is null or DBNull ? default : (T)Convert.ChangeType(result, typeof(T), CultureInfo.InvariantCulture);
    }

    public object ScalarObject(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = this.Command(sql, null, parameters);

        return command.ExecuteScalar();
    }

    public void Execute(DbTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = this.Command(sql, transaction, parameters);

        command.ExecuteNonQuery();
    }

    private void LoadNames()
    {
        if (this.Kind == DbKind.Sqlite)
        {
            return;
        }

        var schema = this.Kind switch
        {
            DbKind.SqlServer => "table_schema = schema_name()",
            DbKind.MySql => "table_schema = database()",
            _ => "table_schema = current_schema()"
        };

        using var command = this.Connection.CreateCommand();
        command.CommandText = $"select table_name, column_name from information_schema.columns where {schema} and lower(table_name) like 'yaf%'";

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var table = reader.GetString(0);
            var column = reader.GetString(1);

            this.names.TryAdd(table, table);
            this.names.TryAdd(column, column);
            this.exactNames.Add(table);
            this.exactNames.Add(column);

            if (!this.tableColumns.TryGetValue(table, out var columns))
            {
                columns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                this.tableColumns[table] = columns;
            }

            columns.TryAdd(column, column);
        }

        if (this.names.Count == 0)
        {
            throw new InvalidOperationException("The database has no yaf_ tables: install the forum first.");
        }
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Identifier();
}

internal enum DbKind
{
    Sqlite,

    SqlServer,

    MySql,

    PostgreSql
}
