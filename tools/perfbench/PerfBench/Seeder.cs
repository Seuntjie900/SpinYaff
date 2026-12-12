namespace PerfBench;

using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Text.Json;

/// <summary>
/// Fills an installed (empty) forum with a forum-sized, deterministic data set: users, categories, forums, topics and
/// posts, on SQLite, SQL Server, MySQL / MariaDB or PostgreSQL. The rows are copies of the rows the install created
/// (the admin, the first category / forum, the welcome topic and message) with the changed columns, so the seeder
/// works with the schema of the OrmLite install and of the EF migrations alike. The counters (topic, forum and user
/// post counts, last posts) are set at the end, like the forum keeps them.
/// </summary>
internal sealed class Seeder
{
    private readonly Db db;

    private readonly SeedOptions options;

    private readonly Random random = new(42);

    // SQLite stores the dates as text, in the format the install used
    private string dateFormat = "yyyy-MM-dd HH:mm:ss.FFFFFFF";

    // the other databases get DateTime values, with the kind the install's dates have (Npgsql checks it)
    private DateTimeKind dateKind = DateTimeKind.Unspecified;

    public Seeder(Db db, SeedOptions options)
    {
        this.db = db;
        this.options = options;
    }

    public SeedManifest Run()
    {
        var manifest = new SeedManifest { Provider = this.db.Kind.ToString() };

        // a fixed "now": the newest posts are within the last day, so the active topics are not empty
        var now = DateTime.UtcNow;

        var templateUser = this.db.Scalar<long>("select min({UserID}) from {yaf_User} where {Name} = @n", ("@n", this.options.AdminName));
        var templateCategory = this.db.Scalar<long>("select min({CategoryID}) from {yaf_Category}");
        var templateForum = this.db.Scalar<long>("select min({ForumID}) from {yaf_Forum}");
        var templateTopic = this.db.Scalar<long>("select min({TopicID}) from {yaf_Topic}");
        var templateMessage = this.db.Scalar<long>("select min({MessageID}) from {yaf_Message}");
        var boardId = this.db.Scalar<long>("select {BoardID} from {yaf_User} where {UserID} = @u", ("@u", templateUser));

        if (templateUser == 0 || templateForum == 0 || templateTopic == 0 || templateMessage == 0)
        {
            throw new InvalidOperationException("The database has no installed forum (admin, forum, welcome topic).");
        }

        if (this.db.Scalar<long>("select count(*) from {yaf_Topic}") > 1)
        {
            throw new InvalidOperationException("The forum has more than the welcome topic: it is already seeded.");
        }

        var posted = this.db.ScalarObject("select {Posted} from {yaf_Message} where {MessageID} = @m", ("@m", templateMessage));

        if (this.db.Kind == DbKind.Sqlite)
        {
            this.dateFormat = this.DetectDateFormat(Convert.ToString(posted, CultureInfo.InvariantCulture));
            manifest.DateFormat = this.dateFormat;
        }
        else
        {
            this.dateKind = posted is DateTime value ? value.Kind : DateTimeKind.Unspecified;
            manifest.DateFormat = $"DateTime ({this.dateKind})";
        }

        var registeredGroup = this.db.Scalar<long>("select min({GroupID}) from {yaf_Group} where ({Flags} & 4) = 4 and {BoardID} = @b", ("@b", boardId));
        var adminProviderKey = this.db.Scalar<string>("select {ProviderUserKey} from {yaf_User} where {UserID} = @u", ("@u", templateUser));

        using var transaction = this.db.Connection.BeginTransaction();

        // users
        var users = new List<(long Id, string Name, string Display)>();

        var userTable = new TableCopier(this.db, transaction, "yaf_User", "UserID", templateUser);
        var aspNetTable = new TableCopier(this.db, transaction, "yaf_AspNetUsers", "Id", adminProviderKey, keyIsGenerated: false);

        for (var i = 1; i <= this.options.Users; i++)
        {
            var name = $"member{i:D4}";
            var display = $"Member {i:D4}";
            var key = Guid.NewGuid().ToString();
            var joined = now.AddDays(-this.random.Next(30, 900));

            aspNetTable.Insert(new Dictionary<string, object>
            {
                ["Id"] = key,
                ["UserName"] = name,
                ["Email"] = $"{name}@example.com",
                ["LoweredEmail"] = $"{name}@example.com",
                ["LoweredUserName"] = name,
                ["SecurityStamp"] = Guid.NewGuid().ToString(),
                ["CreateDate"] = this.Date(joined),
                ["LastLoginDate"] = this.Date(now.AddDays(-this.random.Next(0, 30)))
            });

            var id = userTable.Insert(new Dictionary<string, object>
            {
                ["ProviderUserKey"] = key,
                ["Name"] = name,
                ["DisplayName"] = display,
                ["Email"] = $"{name}@example.com",
                ["Joined"] = this.Date(joined),
                ["LastVisit"] = this.Date(now.AddHours(-this.random.Next(0, 24 * 30))),
                ["Flags"] = 2, // approved
                ["NumPosts"] = 0,
                ["Points"] = this.random.Next(1, 500),
                ["Signature"] = i % 3 == 0 ? $"[i]{display} - signature with a [url=https://example.com/{i}]link[/url][/i]" : null
            });

            this.db.Execute(transaction, "insert into {yaf_UserGroup} ({UserID}, {GroupID}) values (@u, @g)", ("@u", id), ("@g", registeredGroup));

            users.Add((id, name, display));
        }

        manifest.Users = users.Count;

        // categories and forums
        var categoryTable = new TableCopier(this.db, transaction, "yaf_Category", "CategoryID", templateCategory);
        var forumTable = new TableCopier(this.db, transaction, "yaf_Forum", "ForumID", templateForum);

        var forumIds = new List<long> { templateForum };
        var categories = new List<long> { templateCategory };

        for (var c = 1; c < this.options.Categories; c++)
        {
            categories.Add(categoryTable.Insert(new Dictionary<string, object>
            {
                ["Name"] = $"Category {c + 1}",
                ["SortOrder"] = c + 1
            }));
        }

        foreach (var (category, c) in categories.Select((x, i) => (x, i)))
        {
            for (var f = 0; f < this.options.ForumsPerCategory; f++)
            {
                if (c == 0 && f == 0)
                {
                    continue; // the forum of the install
                }

                var forumId = forumTable.Insert(new Dictionary<string, object>
                {
                    ["CategoryID"] = category,
                    ["ParentID"] = null,
                    ["Name"] = $"Forum {c + 1}.{f + 1}",
                    ["Description"] = $"Discussions about subject {c + 1}.{f + 1}",
                    ["SortOrder"] = f + 1,
                    ["NumTopics"] = 0,
                    ["NumPosts"] = 0,
                    ["LastPosted"] = null,
                    ["LastTopicID"] = null,
                    ["LastMessageID"] = null,
                    ["LastUserID"] = null,
                    ["LastUserName"] = null,
                    ["LastUserDisplayName"] = null
                });

                // the same access as the forum of the install
                this.db.Execute(
                    transaction,
                    "insert into {yaf_ForumAccess} ({GroupID}, {ForumID}, {AccessMaskID}) select {GroupID}, @f, {AccessMaskID} from {yaf_ForumAccess} where {ForumID} = @t",
                    ("@f", forumId),
                    ("@t", templateForum));

                forumIds.Add(forumId);
            }
        }

        manifest.Forums = forumIds.Count;

        // the big forum (topic list paging) is the second forum, the first is the one with the welcome topic
        var bigForum = forumIds[1];
        manifest.BigForumId = bigForum;
        manifest.ForumIds = forumIds;

        // topics and messages
        var topicTable = new TableCopier(this.db, transaction, "yaf_Topic", "TopicID", templateTopic);
        var messageTable = new TableCopier(this.db, transaction, "yaf_Message", "MessageID", templateMessage);

        var totalMessages = 0;
        var oldest = now.AddDays(-700);

        for (var t = 0; t < this.options.Topics; t++)
        {
            // a third of the topics in the big forum, the rest spread over the others
            var forumId = t % 3 == 0 ? bigForum : forumIds[2 + this.random.Next(forumIds.Count - 2)];
            var isMega = t == this.options.Topics / 2;

            if (isMega)
            {
                forumId = bigForum;
            }

            var posts = isMega ? this.options.MegaTopicPosts : 1 + this.random.Next(this.options.MaxPostsPerTopic);

            // topics in time order, the last ~8% within the last day
            var started = t >= this.options.Topics * 92 / 100
                              ? now.AddMinutes(-this.random.Next(60, 24 * 60))
                              : oldest.AddMinutes((double)t / this.options.Topics * 690 * 24 * 60);

            var author = users[this.random.Next(users.Count)];

            var topicId = topicTable.Insert(new Dictionary<string, object>
            {
                ["ForumID"] = forumId,
                ["UserID"] = author.Id,
                ["UserName"] = author.Name,
                ["UserDisplayName"] = author.Display,
                ["Posted"] = this.Date(started),
                ["Topic"] = isMega ? "The mega topic with many posts" : this.Title(),
                ["Description"] = null,
                ["Views"] = this.random.Next(10, 5000),
                ["NumPosts"] = 0,
                ["PollID"] = null,
                ["TopicMovedID"] = null
            });

            if (isMega)
            {
                manifest.MegaTopicId = topicId;
            }

            long firstMessage = 0;
            long lastMessage = 0;
            var lastPosted = started;
            var lastAuthor = author;
            var span = now - started;

            for (var p = 0; p < posts; p++)
            {
                var poster = p == 0 ? author : users[this.random.Next(users.Count)];
                var postedAt = p == 0 ? started : started.AddTicks(span.Ticks / (posts + 1) * p);

                lastMessage = messageTable.Insert(new Dictionary<string, object>
                {
                    ["TopicID"] = topicId,
                    ["ReplyTo"] = p == 0 ? null : firstMessage,
                    ["Position"] = p,
                    ["Indent"] = 0,
                    ["UserID"] = poster.Id,
                    ["UserName"] = poster.Name,
                    ["UserDisplayName"] = poster.Display,
                    ["Posted"] = this.Date(postedAt),
                    ["Message"] = this.Text(users),
                    ["IP"] = "127.0.0.1",
                    ["Edited"] = null,
                    ["EditedBy"] = null,
                    ["EditReason"] = null
                });

                if (p == 0)
                {
                    firstMessage = lastMessage;
                }

                lastPosted = postedAt;
                lastAuthor = poster;
            }

            totalMessages += posts;

            this.db.Execute(
                transaction,
                "update {yaf_Topic} set {NumPosts} = @n, {LastPosted} = @lp, {LastMessageID} = @lm, {LastUserID} = @lu, {LastUserName} = @ln, {LastUserDisplayName} = @ld, {LastMessageFlags} = (select {Flags} from {yaf_Message} where {MessageID} = @lm) where {TopicID} = @t",
                ("@n", posts),
                ("@lp", this.Date(lastPosted)),
                ("@lm", lastMessage),
                ("@lu", lastAuthor.Id),
                ("@ln", lastAuthor.Name),
                ("@ld", lastAuthor.Display),
                ("@t", topicId));
        }

        manifest.Topics = this.options.Topics;
        manifest.Messages = totalMessages;

        // forum and user counters, from the rows
        var lastTopic = this.db.First("t.{TopicID}", "from {yaf_Topic} t where t.{ForumID} = {yaf_Forum}.{ForumID} order by t.{LastPosted} desc");

        this.db.Execute(
            transaction,
            "update {yaf_Forum} set "
            + "{NumTopics} = (select count(*) from {yaf_Topic} t where t.{ForumID} = {yaf_Forum}.{ForumID} and t.{TopicMovedID} is null), "
            + "{NumPosts} = (select coalesce(sum(t.{NumPosts}), 0) from {yaf_Topic} t where t.{ForumID} = {yaf_Forum}.{ForumID} and t.{TopicMovedID} is null), "
            + $"{{LastTopicID}} = ({lastTopic})");

        this.db.Execute(
            transaction,
            """
            update {yaf_Forum} set
              {LastPosted} = (select t.{LastPosted} from {yaf_Topic} t where t.{TopicID} = {yaf_Forum}.{LastTopicID}),
              {LastMessageID} = (select t.{LastMessageID} from {yaf_Topic} t where t.{TopicID} = {yaf_Forum}.{LastTopicID}),
              {LastUserID} = (select t.{LastUserID} from {yaf_Topic} t where t.{TopicID} = {yaf_Forum}.{LastTopicID}),
              {LastUserName} = (select t.{LastUserName} from {yaf_Topic} t where t.{TopicID} = {yaf_Forum}.{LastTopicID}),
              {LastUserDisplayName} = (select t.{LastUserDisplayName} from {yaf_Topic} t where t.{TopicID} = {yaf_Forum}.{LastTopicID})
            """);

        this.db.Execute(
            transaction,
            "update {yaf_User} set {NumPosts} = (select count(*) from {yaf_Message} m where m.{UserID} = {yaf_User}.{UserID})");

        // the access cache of the users (ActiveAccess) and the sessions are built again by the next pages
        this.db.Execute(transaction, "delete from {yaf_ActiveAccess}");
        this.db.Execute(transaction, "delete from {yaf_Active}");

        // the Lucene index is built again with all posts at the next page (UpdateSearchIndexTask)
        this.db.Execute(transaction, "delete from {yaf_Registry} where lower({Name}) in ('lastsearchindexupdated', 'forceupdatesearchindex')");
        this.db.Execute(
            transaction,
            "insert into {yaf_Registry} ({Name}, {Value}, {BoardID}) values ('forceupdatesearchindex', 'True', @b)",
            ("@b", boardId));

        transaction.Commit();

        this.db.Execute(
            null,
            this.db.Analyze("yaf_User", "yaf_AspNetUsers", "yaf_UserGroup", "yaf_Category", "yaf_Forum", "yaf_ForumAccess", "yaf_Topic", "yaf_Message"));

        return manifest;
    }

    private string DetectDateFormat(string sample)
    {
        string[] formats =
        [
            "yyyy-MM-dd HH:mm:ss.FFFFFFF", "yyyy-MM-dd HH:mm:ss.fffffff", "yyyy-MM-dd HH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFF", "yyyy-MM-ddTHH:mm:ss.fffffff", "yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-dd HH:mm:ss.FFFFFFF'Z'", "yyyy-MM-ddTHH:mm:ss.FFFFFFF'Z'"
        ];

        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(sample, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed)
                && parsed.ToString(format, CultureInfo.InvariantCulture) == sample)
            {
                return format;
            }
        }

        Console.WriteLine($"warning: unknown date format of '{sample}', using {this.dateFormat}");
        return this.dateFormat;
    }

    private object Date(DateTime value) =>
        this.db.Kind == DbKind.Sqlite
            ? value.ToString(this.dateFormat, CultureInfo.InvariantCulture)
            : DateTime.SpecifyKind(value, this.dateKind);

    private static readonly string[] Words =
    [
        "forum", "server", "update", "version", "problem", "solution", "configure", "database", "query", "index",
        "performance", "release", "thanks", "question", "answer", "install", "upgrade", "setting", "theme", "member",
        "post", "topic", "reply", "search", "result", "page", "load", "cache", "memory", "error", "message", "user",
        "admin", "moderator", "category", "board", "feature", "request", "bug", "report", "works", "fine", "after",
        "before", "change", "really", "maybe", "should", "could", "would", "about", "example", "simple", "complex",
        "network", "client", "browser", "mobile", "desktop", "linux", "windows", "docker", "backup", "restore"
    ];

    private string Title()
    {
        var words = Enumerable.Range(0, 3 + this.random.Next(6)).Select(_ => Words[this.random.Next(Words.Length)]);
        var title = string.Join(' ', words);

        return char.ToUpperInvariant(title[0]) + title[1..];
    }

    private string Sentence()
    {
        var text = string.Join(' ', Enumerable.Range(0, 6 + this.random.Next(14)).Select(_ => Words[this.random.Next(Words.Length)]));

        return char.ToUpperInvariant(text[0]) + text[1..] + ".";
    }

    private string Text(List<(long Id, string Name, string Display)> users)
    {
        var text = new StringBuilder();
        var paragraphs = 1 + this.random.Next(4);

        if (this.random.Next(6) == 0)
        {
            text.Append($"[quote={users[this.random.Next(users.Count)].Name}]{this.Sentence()} {this.Sentence()}[/quote]\n");
        }

        for (var p = 0; p < paragraphs; p++)
        {
            for (var s = 0; s < 1 + this.random.Next(4); s++)
            {
                var sentence = this.Sentence();

                text.Append(this.random.Next(8) switch
                {
                    0 => $"[b]{sentence}[/b] ",
                    1 => $"{sentence} [url=https://example.com/page/{this.random.Next(1000)}]see here[/url] ",
                    2 => $"[i]{sentence}[/i] ",
                    _ => sentence + " "
                });
            }

            text.Append("\n\n");
        }

        if (this.random.Next(10) == 0)
        {
            text.Append("[code]var x = 1;\nConsole.WriteLine(x);[/code]\n");
        }

        return text.ToString().TrimEnd();
    }

    /// <summary>
    /// Inserts copies of a template row with some columns changed (the key is generated, or given). The columns the
    /// database computes (SQL Server: computed, identity and rowversion columns) are left out.
    /// </summary>
    private sealed class TableCopier
    {
        private readonly Db db;

        private readonly DbTransaction transaction;

        private readonly string table;

        private readonly string key;

        private readonly bool keyIsGenerated;

        private readonly Dictionary<string, object> template = new(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, Type> types = new(StringComparer.OrdinalIgnoreCase);

        private readonly List<string> columns;

        private readonly string sql;

        public TableCopier(Db db, DbTransaction transaction, string table, string key, object templateKey, bool keyIsGenerated = true)
        {
            this.db = db;
            this.transaction = transaction;
            this.table = table;
            this.key = key;
            this.keyIsGenerated = keyIsGenerated;

            var skipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (db.Kind == DbKind.SqlServer)
            {
                using var computed = db.Command(
                    "select c.name from sys.columns c join sys.types t on t.user_type_id = c.user_type_id where c.object_id = object_id(@t) and (c.is_computed = 1 or c.is_identity = 1 or t.name in ('timestamp', 'rowversion'))",
                    transaction,
                    ("@t", table));

                using var names = computed.ExecuteReader();

                while (names.Read())
                {
                    skipped.Add(names.GetString(0));
                }
            }
            else if (db.Kind == DbKind.PostgreSql)
            {
                // generated columns (e.g. the SearchVector of the EF schema) and identity columns that refuse a value
                using var generated = db.Command(
                    "select column_name from information_schema.columns where table_schema = current_schema() and lower(table_name) = lower(@t) and (is_generated = 'ALWAYS' or identity_generation = 'ALWAYS')",
                    transaction,
                    ("@t", table));

                using var names = generated.ExecuteReader();

                while (names.Read())
                {
                    skipped.Add(names.GetString(0));
                }
            }

            using (var command = db.Command($"select * from {{{table}}} where {db.Quote(table, key)} = @k", transaction, ("@k", templateKey)))
            using (var reader = command.ExecuteReader())
            {
                if (!reader.Read())
                {
                    throw new InvalidOperationException($"{table}: no template row {templateKey}.");
                }

                for (var i = 0; i < reader.FieldCount; i++)
                {
                    this.template[reader.GetName(i)] = reader.GetValue(i);
                    this.types[reader.GetName(i)] = reader.GetFieldType(i);
                }
            }

            this.columns = this.template.Keys
                .Where(c => !skipped.Contains(c) && !(keyIsGenerated && string.Equals(c, key, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var insert =
                $"insert into {db.Quote(table)} ({string.Join(", ", this.columns.Select(c => db.Quote(table, c)))}) values ({string.Join(", ", this.columns.Select((_, i) => $"@p{i}"))})";

            this.sql = keyIsGenerated ? db.InsertReturningKey(insert, table, key) : insert;
        }

        public long Insert(Dictionary<string, object> values)
        {
            foreach (var column in values.Keys.Where(c => !this.template.ContainsKey(c)))
            {
                throw new InvalidOperationException($"{this.table} has no column {column}.");
            }

            using var command = this.db.Connection.CreateCommand();
            command.Transaction = this.transaction;
            command.CommandText = this.sql;

            for (var i = 0; i < this.columns.Count; i++)
            {
                var value = values.TryGetValue(this.columns[i], out var v) ? v : this.template[this.columns[i]];
                Db.AddParameter(command, $"@p{i}", value, this.types[this.columns[i]]);
            }

            if (!this.keyIsGenerated)
            {
                command.ExecuteNonQuery();
                return 0;
            }

            return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
    }
}

internal sealed class SeedOptions
{
    public string AdminName { get; set; } = "admin";

    public int Users { get; set; } = 500;

    public int Categories { get; set; } = 4;

    public int ForumsPerCategory { get; set; } = 5;

    public int Topics { get; set; } = 4000;

    public int MaxPostsPerTopic { get; set; } = 30;

    public int MegaTopicPosts { get; set; } = 2000;
}

internal sealed class SeedManifest
{
    public string Provider { get; set; }

    public int Users { get; set; }

    public int Forums { get; set; }

    public int Topics { get; set; }

    public int Messages { get; set; }

    public long BigForumId { get; set; }

    public long MegaTopicId { get; set; }

    public List<long> ForumIds { get; set; } = [];

    public string DateFormat { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
}
