# Makes the download: dist\Dogear-<version>.zip and its SHA-256. Nothing is uploaded.
# Usage, from anywhere:  powershell -ExecutionPolicy Bypass -File tools\release.ps1
# It builds the last commit in a temporary folder, so changes that aren't committed are not in it, and app\ and a running Dogear are left alone.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$dist = Join-Path $root 'dist'
$work = Join-Path ([IO.Path]::GetTempPath()) ('dogear-release-' + [guid]::NewGuid().ToString('n'))
$wanted = 'Dogear.exe', 'Dogear.dll', 'Dogear.deps.json', 'Dogear.runtimeconfig.json', 'Microsoft.Windows.SDK.NET.dll', 'WinRT.Runtime.dll'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

function Run([string]$exe, [string[]]$with) { $out = & $exe $with; if ($LASTEXITCODE) { $out | Out-Host; throw "$exe $($with[0]) failed" }; $out }

# Looks for personal details in every packed file and its name, as plain text (UTF-8) and as UTF-16, in capitals or not.
function Find-Personal([string]$zip, [string[]]$words) {
    $latin = [Text.Encoding]::GetEncoding(28591)      # one character per byte, so any bytes can be searched like text
    $z = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($e in $z.Entries) {
            $m = New-Object IO.MemoryStream; $s = $e.Open(); $s.CopyTo($m); $s.Dispose()
            $text = $e.FullName + "`n" + $latin.GetString($m.ToArray())
            foreach ($w in $words) { foreach ($enc in [Text.Encoding]::UTF8, [Text.Encoding]::Unicode) {
                if ($text.IndexOf($latin.GetString($enc.GetBytes($w)), [StringComparison]::OrdinalIgnoreCase) -ge 0) { "$($e.FullName) contains '$w' ($($enc.WebName))" }
            } }
        }
    } finally { $z.Dispose() }
}

try {
    New-Item -ItemType Directory $work, "$work\pack" | Out-Null
    $commit = Run git @('-C', $root, 'rev-parse', 'HEAD')
    if (Run git @('-C', $root, 'status', '--porcelain')) { Write-Warning "There are changes that aren't committed. They are NOT in this release." }
    Run git @('-C', $root, 'archive', '--format=zip', "--output=$work\src.zip", $commit) | Out-Null
    [IO.Compression.ZipFile]::ExtractToDirectory("$work\src.zip", "$work\src")
    $version = ([xml](Get-Content "$work\src\Dogear.csproj" -Raw)).SelectSingleNode('//Version').InnerText
    if (-not $version) { throw 'No <Version> in Dogear.csproj' }
    "Dogear $version from commit $($commit.Substring(0, 7))"

    Run dotnet @('publish', "$work\src\Dogear.csproj", '-c', 'Release', '-o', "$work\out", '--nologo', '-v', 'quiet', '-nodeReuse:false', '-p:UseSharedCompilation=false', '-p:DebugType=none') | Out-Null
    $built = Get-ChildItem "$work\out" -Recurse -File | Where-Object Extension -ne '.pdb' | ForEach-Object { $_.FullName.Substring("$work\out\".Length) }
    if ($diff = Compare-Object $wanted @($built)) { throw "The build doesn't hold exactly the expected files: " + (($diff | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }) -join ', ') }
    foreach ($f in $wanted) { Copy-Item "$work\out\$f" "$work\pack" }
    $readme = (Get-Content "$work\src\tools\release-README.txt" -Raw).Replace('{version}', $version) -replace "`r?`n", "`r`n"
    [IO.File]::WriteAllText("$work\pack\README.txt", $readme)

    $papers = [ordered]@{ 'LICENSE' = 'LICENSE.txt'; 'THIRD-PARTY.txt' = 'THIRD-PARTY.txt' }
    foreach ($p in $papers.Keys) { [IO.File]::WriteAllText("$work\pack\$($papers[$p])", ((Get-Content "$work\src\$p" -Raw) -replace "`r?`n", "`r`n")) }

    # Every file gets the time of the commit, so the same commit gives the same zip again.
    $time = [DateTimeOffset]::FromUnixTimeSeconds([long](Run git @('-C', $root, 'show', '-s', '--format=%ct', $commit)))
    $name = "Dogear-$version.zip"; $z = [IO.Compression.ZipFile]::Open("$work\$name", 'Create')
    try {
        foreach ($f in $wanted + 'README.txt' + @($papers.Values)) {
            $e = $z.CreateEntry("Dogear/$f", 'Optimal'); $e.LastWriteTime = $time
            $s = $e.Open(); $b = [IO.File]::ReadAllBytes("$work\pack\$f"); $s.Write($b, 0, $b.Length); $s.Dispose()
        }
    } finally { $z.Dispose() }

    $me = $env:USERNAME, (Split-Path $env:USERPROFILE -Leaf), $root, $root.Replace('\', '/'), $work, (git -C $root config user.email) | Where-Object { $_ } | Select-Object -Unique
    if ($found = Find-Personal "$work\$name" $me) { throw "Personal details found, nothing was made:`n" + ($found -join "`n") }
    'No personal details found.'

    New-Item -ItemType Directory -Force $dist | Out-Null
    $hash = (Get-FileHash "$work\$name" -Algorithm SHA256).Hash.ToLower()
    Copy-Item "$work\$name" $dist -Force
    [IO.File]::WriteAllText("$dist\$name.sha256", "$hash  $name`n")
    '{0}  {1:n1} MB' -f "$dist\$name", ((Get-Item "$dist\$name").Length / 1MB)
    "SHA-256  $hash"
}
catch { [Console]::Error.WriteLine("RELEASE FAILED: $_"); exit 1 }
finally { if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue } }
