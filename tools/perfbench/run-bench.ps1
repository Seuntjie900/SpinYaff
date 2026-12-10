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

function Get-ForumProject([string]$worktree) {
    foreach ($candidate in @("yafsrc\SpinYaff\SpinYaff-Sqlite.csproj", "yafsrc\YetAnotherForum.NET\YAF-Sqlite.csproj")) {
        $path = Join-Path $worktree $candidate
        if (Test-Path $path) { return $path }
    }
    throw "No SQLite forum project in $worktree"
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

    $environment = @{
        "ASPNETCORE_URLS"                                 = "http://localhost:$Port"
        "ASPNETCORE_ENVIRONMENT"                          = "Production"
        "ASPNETCORE_HOSTINGSTARTUPASSEMBLIES"             = "PerfProbe"
        "DOTNET_STARTUP_HOOKS"                            = (Join-Path $folder "PerfProbe.dll")
        "ConnectionStrings__DefaultConnection"            = "Data Source=$database;Version=3;"
        "BoardConfiguration__ConnectionProviderName"      = "System.Data.SQLite"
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
    $database = Join-Path $Work "$label.db"

    if (-not ($Reuse -and (Test-Path "$database.manifest.json"))) {
        Write-Host "== $label : publish $worktree ($engine)"
        if (Test-Path $folder) { Remove-Item -Recurse -Force $folder }
        Remove-Item -Force -ErrorAction SilentlyContinue "$database*"

        # NuGetAudit off: the baseline's 10.0.15 packages have advisories now (the build treats warnings as errors)
        dotnet publish -c Release (Get-ForumProject $worktree) -o $folder -p:NuGetAudit=false | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw "publish of $worktree failed" }

        Copy-Item "$Work\tools\probe\PerfProbe.dll" $folder

        Write-Host "== $label : install"
        $process = Start-Forum $folder $engine $database -Install
        Stop-Forum $process

        Write-Host "== $label : seed"
        & $bench seed --db $database --users $Users --topics $Topics --mega $MegaPosts | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) { throw "seed failed" }

        Copy-Item $database "$database.seeded"
    }
}

# measure: the runs one after the other, round after round (a disturbance of the machine hits all runs alike)
for ($round = 1; $round -le $Rounds; $round++) {
foreach ($run in $Runs) {
    $label, $rest = $run -split "=", 2
    $worktree, $engine = $rest -split "\|", 2

    $folder = Join-Path $Work $label
    $database = Join-Path $Work "$label.db"

    Write-Host "== $label : run (round $round)"
    Copy-Item -Force "$Work\tools\probe\PerfProbe.dll" $folder
    # every run starts from the seeded database and builds the search index again
    Copy-Item -Force "$database.seeded" $database
    Remove-Item -Force -ErrorAction SilentlyContinue "$database-wal", "$database-shm"
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $folder "wwwroot\Search_Data")

    $process = Start-Forum $folder $engine $database

    if ($Serve) {
        Write-Host "== $label : running on http://127.0.0.1:$Port/ (stop with: taskkill /T /F /PID $($process.Id))"
        return
    }

    try {
        $out = Join-Path $results "$label.r$round.json"
        & $bench run --url "http://127.0.0.1:$Port" --label $label --manifest "$database.manifest.json" --password $password `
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
