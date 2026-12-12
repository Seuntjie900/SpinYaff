<#
.SYNOPSIS
  Page benchmark of SpinYaff: OrmLite baseline against EF Core, on SQLite (see README.md).

.DESCRIPTION
  For each run (a published forum + a data engine):
    1. publishes the SQLite forum project of the worktree (Release) and copies the PerfProbe startup assembly into it,
    2. installs a new forum from the configuration (BoardConfiguration:Install), stops it,
    3. seeds the database with PerfBench seed (users, forums, topics, posts),
    4. starts the forum again, waits until the search index is built, runs PerfBench run, stops the forum.
  At the end PerfBench report writes report.md (the first run is the baseline) and the SQL of each page.

.EXAMPLE
  git worktree add --detach $env:TEMP\wt-base 8520ba0714
  .\run-bench.ps1 -Work $env:TEMP\perf -Runs "base-ormlite=$env:TEMP\wt-base|OrmLite","head-ef=C:\src\YAFNET_own|EF"
#>
param(
    # the folder for the published forums, the databases and the results
    [Parameter(Mandatory = $true)][string]$Work,

    # label=worktree|engine; the first run is the baseline of the report
    [Parameter(Mandatory = $true)][string[]]$Runs,

    [int]$Requests = 200,
    [int]$Warmup = 30,
    [int]$Concurrency = 8,
    [int]$ConcurrentRequests = 400,
    [int]$Users = 500,
    [int]$Topics = 4000,
    [int]$MegaPosts = 2000,
    [int]$Rounds = 1,
    [int]$Port = 5180,
    [string]$Only = "",

    # the database: Sqlite (a file in -Work), or SqlServer, MySql, PostgreSql in a Docker container
    [ValidateSet("Sqlite", "SqlServer", "MySql", "PostgreSql")][string]$Provider = "Sqlite",

    # the container of the database server (SqlServer, MySql, PostgreSql), its port on this machine and the password
    # of its admin user (sa, root, postgres); every run gets its own databases perf_<label> and perf_<label>_seeded
    [string]$DbContainer = "",
    [int]$DbPort = 0,
    [string]$DbPassword = "",

    # skip publish / install / seed when the run folder already has a seeded database
    [switch]$Reuse,

    # only start the forum of the first run (seeded database) and leave it running, to look at it in a browser
    [switch]$Serve
)

$ErrorActionPreference = "Stop"

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$password = "PerfBench-Admin-1!"

New-Item -ItemType Directory -Force $Work | Out-Null
$results = Join-Path $Work "results"
New-Item -ItemType Directory -Force $results | Out-Null

dotnet build -c Release "$here\PerfProbe\PerfProbe.csproj" -o "$Work\tools\probe" | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) { throw "PerfProbe build failed" }
dotnet build -c Release "$here\PerfBench\PerfBench.csproj" -o "$Work\tools\bench" | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) { throw "PerfBench build failed" }

$bench = "$Work\tools\bench\PerfBench.exe"

if ($Provider -ne "Sqlite" -and (-not $DbContainer -or -not $DbPort -or -not $DbPassword)) {
    throw "-DbContainer, -DbPort and -DbPassword are needed for $Provider"
}

function Get-ForumProject([string]$worktree) {
    foreach ($candidate in @("yafsrc\SpinYaff\SpinYaff-$Provider.csproj", "yafsrc\YetAnotherForum.NET\YAF-$Provider.csproj")) {
        $path = Join-Path $worktree $candidate
        if (Test-Path $path) { return $path }
    }
    throw "No $Provider forum project in $worktree"
}

# the database of a run: the SQLite file, or the name of the database on the server
function Get-Database([string]$label) {
    if ($Provider -eq "Sqlite") { return Join-Path $Work "$label.db" }
    return "perf_" + ($label -replace '[^A-Za-z0-9]', '_')
}

function Get-Manifest([string]$label) {
    if ($Provider -eq "Sqlite") { return "$(Get-Database $label).manifest.json" }
    return Join-Path $Work "$label.manifest.json"
}

# the connection string and the provider name of the forum (the seeder uses the same connection string)
function Get-Connection([string]$database) {
    switch ($Provider) {
        "Sqlite" { return @("Data Source=$database;Version=3;", "System.Data.SQLite") }
        "SqlServer" { return @("Data Source=127.0.0.1,$DbPort;Initial Catalog=$database;User Id=sa;Password=$DbPassword;TrustServerCertificate=True;", "Microsoft.Data.SqlClient") }
        "MySql" { return @("Server=127.0.0.1;Port=$DbPort;Database=$database;User Id=root;Password=$DbPassword;AllowLoadLocalInfile=true;CharSet=utf8mb4;", "MySql.Data.MySqlClient") }
        "PostgreSql" { return @("Server=127.0.0.1;Port=$DbPort;Database=$database;User Id=postgres;Password=$DbPassword;", "Npgsql Data Provider") }
    }
}

# runs SQL on the database server, as its admin, with the client in the container
function Invoke-DbAdmin([string[]]$statements) {
    # the tools write notices to stderr (e.g. psql: "does not exist, skipping"): only the exit code counts
    $ErrorActionPreference = "Continue"

    foreach ($sql in $statements) {
        switch ($Provider) {
            "SqlServer" { $output = docker exec $DbContainer /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P $DbPassword -Q $sql 2>&1 }
            "MySql" { $output = docker exec $DbContainer mariadb --skip-ssl -uroot "-p$DbPassword" -e $sql 2>&1 }
            "PostgreSql" { $output = docker exec $DbContainer psql -U postgres -v ON_ERROR_STOP=1 -c $sql 2>&1 }
        }
        if ($LASTEXITCODE -ne 0) { throw "SQL failed on ${DbContainer}: $sql`n$output" }
    }
}

# drops the database (closing its connections) and creates it again, empty or as a copy of another database
function Reset-Database([string]$database, [string]$copyOf = "") {
    switch ($Provider) {
        "SqlServer" {
            if ($copyOf) {
                Invoke-DbAdmin @("IF DB_ID('$database') IS NOT NULL ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [$database] FROM DISK = '/var/opt/mssql/data/$copyOf.bak' WITH REPLACE, MOVE '$database' TO '/var/opt/mssql/data/$database.mdf', MOVE '${database}_log' TO '/var/opt/mssql/data/${database}_log.ldf'; ALTER DATABASE [$database] SET MULTI_USER")
            }
            else {
                Invoke-DbAdmin @("IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database] END; CREATE DATABASE [$database]")
            }
        }
        "MySql" {
            Invoke-DbAdmin @("DROP DATABASE IF EXISTS ``$database``; CREATE DATABASE ``$database`` CHARACTER SET utf8mb4")
            if ($copyOf) {
                $ErrorActionPreference = "Continue"
                # the dump of the seeded database (a pipe from mariadb-dump into mariadb stalls: the server drops the dump)
                $output = docker exec $DbContainer bash -c "mariadb --skip-ssl -uroot -p'$DbPassword' $database < /tmp/$copyOf.sql" 2>&1
                if ($LASTEXITCODE -ne 0) { throw "copy of $copyOf failed: $output" }
                $ErrorActionPreference = "Stop"
                # the statistics are not in the dump: the same as after the seeding
                $tables = (docker exec $DbContainer mariadb --skip-ssl -uroot "-p$DbPassword" -N -e "select group_concat(concat('``', table_name, '``')) from information_schema.tables where table_schema = '$database'")
                Invoke-DbAdmin @("USE ``$database``; ANALYZE TABLE $tables")
            }
        }
        "PostgreSql" {
            $template = if ($copyOf) { " TEMPLATE $copyOf" } else { "" }
            Invoke-DbAdmin @(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname IN ('$database', '$copyOf') AND pid <> pg_backend_pid()",
                "DROP DATABASE IF EXISTS $database",
                "CREATE DATABASE $database$template")
        }
    }
}

# keeps the seeded database: <database>_seeded (SQL Server: a backup file, MariaDB: a dump file in the container)
function Save-SeededDatabase([string]$database) {
    if ($Provider -eq "SqlServer") {
        Invoke-DbAdmin @("BACKUP DATABASE [$database] TO DISK = '/var/opt/mssql/data/${database}_seeded.bak' WITH INIT, COPY_ONLY")
    }
    elseif ($Provider -eq "MySql") {
        $ErrorActionPreference = "Continue"
        $output = docker exec $DbContainer bash -c "mariadb-dump --skip-ssl -uroot -p'$DbPassword' --single-transaction --routines --triggers $database > /tmp/${database}_seeded.sql" 2>&1
        if ($LASTEXITCODE -ne 0) { throw "dump of $database failed: $output" }
        $ErrorActionPreference = "Stop"
    }
    else {
        Reset-Database "${database}_seeded" $database
    }
}

function Start-Forum([string]$folder, [string]$engine, [string]$database, [switch]$Install) {
    $dll = Get-ChildItem $folder -Filter *.dll | Where-Object { $_.Name -in @("SpinYaff.dll", "YAF.dll", "YetAnotherForum.NET.dll") } | Select-Object -First 1
    if (-not $dll) { throw "No forum dll in $folder" }

    $log = Join-Path $Work "forum-$([IO.Path]::GetFileName($folder)).log"

    # cmd redirects the output to a log file (stopped with taskkill /T)
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = "cmd.exe"
    $info.Arguments = "/c dotnet `"$($dll.FullName)`" >> `"$log`" 2>&1"
    $info.WorkingDirectory = $folder
    $info.UseShellExecute = $false

    $connection, $providerName = Get-Connection $database

    $environment = @{
        "ASPNETCORE_URLS"                                 = "http://localhost:$Port"
        "ASPNETCORE_ENVIRONMENT"                          = "Production"
        "ASPNETCORE_HOSTINGSTARTUPASSEMBLIES"             = "PerfProbe"
        "DOTNET_STARTUP_HOOKS"                            = (Join-Path $folder "PerfProbe.dll")
        "ConnectionStrings__DefaultConnection"            = $connection
        "BoardConfiguration__ConnectionProviderName"      = $providerName
        "BoardConfiguration__UseRateLimiter"              = "false"
        "BoardConfiguration__UseHttpsRedirection"         = "false"
        "BoardConfiguration__Install__ForumName"          = "PerfBench Forum"
        "BoardConfiguration__Install__ForumEmail"         = "forum@example.com"
        "BoardConfiguration__Install__ForumBaseUrlMask"   = "http://127.0.0.1:$Port/"
        "BoardConfiguration__Install__AdminUserName"      = "admin"
        "BoardConfiguration__Install__AdminEmail"         = "admin@example.com"
        "BoardConfiguration__Install__AdminPassword"      = $password
        "Data__Engine"                                    = $engine
        "Logging__LogLevel__Default"                      = "Warning"
        "Logging__LogLevel__Microsoft.Hosting.Lifetime"   = "Information"
    }

    foreach ($key in $environment.Keys) { $info.EnvironmentVariables[$key] = $environment[$key] }

    $process = [System.Diagnostics.Process]::Start($info)

    # wait until the forum answers (the first request installs it from the configuration)
    $deadline = (Get-Date).AddMinutes(5)
    while ((Get-Date) -lt $deadline) {
        if ($process.HasExited) { throw "The forum stopped (exit code $($process.ExitCode)), see $log" }
        try {
            # the install needs a forum page; later the probe (a forum page would add a session of another client)
            $path = if ($Install) { "/" } else { "/__probe/stats" }
            $response = Invoke-WebRequest -UseBasicParsing -Uri "http://127.0.0.1:$Port$path" -TimeoutSec 120
            if ($response.StatusCode -eq 200) { return $process }
        }
        catch { Start-Sleep -Milliseconds 500 }
    }
    throw "The forum did not answer, see $log"
}

function Stop-Forum($process) {
    if ($process -and -not $process.HasExited) {
        taskkill /T /F /PID $process.Id | Out-Null
        $process.WaitForExit(30000) | Out-Null
    }
    Start-Sleep -Seconds 2
}

$onlyArgs = @()
if ($Only) { $onlyArgs = @("--only", $Only) }

$files = @()

# prepare: publish, install, seed
foreach ($run in $Runs) {
    $label, $rest = $run -split "=", 2
    $worktree, $engine = $rest -split "\|", 2

    $folder = Join-Path $Work $label
    $database = Get-Database $label
    $manifest = Get-Manifest $label

    if (-not ($Reuse -and (Test-Path $manifest))) {
        Write-Host "== $label : publish $worktree ($engine, $Provider)"
        if (Test-Path $folder) { Remove-Item -Recurse -Force $folder }
        Remove-Item -Force -ErrorAction SilentlyContinue $manifest

        if ($Provider -eq "Sqlite") {
            Remove-Item -Force -ErrorAction SilentlyContinue "$database*"
        }
        else {
            Reset-Database $database
        }

        # NuGetAudit off: the baseline's 10.0.15 packages have advisories now (the build treats warnings as errors)
        dotnet publish -c Release (Get-ForumProject $worktree) -o $folder -p:NuGetAudit=false | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw "publish of $worktree failed" }

        Copy-Item "$Work\tools\probe\PerfProbe.dll" $folder

        Write-Host "== $label : install"
        $process = Start-Forum $folder $engine $database -Install
        Stop-Forum $process

        Write-Host "== $label : seed"
        if ($Provider -eq "Sqlite") {
            & $bench seed --db $database --users $Users --topics $Topics --mega $MegaPosts | ForEach-Object { Write-Host $_ }
            if ($LASTEXITCODE -ne 0) { throw "seed failed" }

            Copy-Item $database "$database.seeded"
        }
        else {
            $connection, $providerName = Get-Connection $database
            & $bench seed --provider $Provider --cs $connection --manifest $manifest --users $Users --topics $Topics --mega $MegaPosts | ForEach-Object { Write-Host $_ }
            if ($LASTEXITCODE -ne 0) { throw "seed failed" }

            Save-SeededDatabase $database
        }
    }
}

# measure: the runs one after the other, round after round (a disturbance of the machine hits all runs alike)
for ($round = 1; $round -le $Rounds; $round++) {
foreach ($run in $Runs) {
    $label, $rest = $run -split "=", 2
    $worktree, $engine = $rest -split "\|", 2

    $folder = Join-Path $Work $label
    $database = Get-Database $label
    $manifest = Get-Manifest $label

    Write-Host "== $label : run (round $round)"
    Copy-Item -Force "$Work\tools\probe\PerfProbe.dll" $folder
    # every run starts from the seeded database and builds the search index again
    if ($Provider -eq "Sqlite") {
        Copy-Item -Force "$database.seeded" $database
        Remove-Item -Force -ErrorAction SilentlyContinue "$database-wal", "$database-shm"
    }
    else {
        Reset-Database $database "${database}_seeded"
    }
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $folder "wwwroot\Search_Data")

    $process = Start-Forum $folder $engine $database

    if ($Serve) {
        Write-Host "== $label : running on http://127.0.0.1:$Port/ (stop with: taskkill /T /F /PID $($process.Id))"
        return
    }

    try {
        $out = Join-Path $results "$label.r$round.json"
        & $bench run --url "http://127.0.0.1:$Port" --label $label --manifest $manifest --password $password `
            --requests $Requests --warmup $Warmup --concurrency $Concurrency --concurrent-requests $ConcurrentRequests --out $out @onlyArgs | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw "run failed" }
        $files += $out
    }
    finally {
        Stop-Forum $process
    }
}
}

& $bench report --out (Join-Path $results "report.md") @files
