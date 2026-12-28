# Exports the game for Windows and zips it: builds/Space.exe and builds/Space.zip.
# The names never change, so the last build is replaced, but only when the new one worked.
# powershell -ExecutionPolicy Bypass -File tools/build_windows.ps1
$ErrorActionPreference = 'Stop'

$godot = 'D:\Godot\Godot_v4.7.1-stable_mono_win64\Godot_v4.7.1-stable_mono_win64_console.exe'
$project = Split-Path $PSScriptRoot -Parent
$builds = Join-Path $project 'builds'
$zip = Join-Path $builds 'Space.zip'
# A folder of its own, because Godot can't write over a game that is running
$new = Join-Path $builds 'new'
$newExe = Join-Path $new 'Space.exe'
$newZip = Join-Path $new 'Space.zip'

$start = Get-Date
if (Test-Path $new) { Remove-Item $new -Recurse -Force }
New-Item -ItemType Directory -Force $new | Out-Null

# Godot starts the phone tool adb when it isn't running, and then never ends, because it
# waits for everything that it has started. So it is started here first, in a window of
# its own, or whoever runs this script would wait for it instead.
$adb = Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'
if ((Test-Path $adb) -and -not (Get-Process adb -ErrorAction SilentlyContinue)) {
	$starter = Start-Process $adb 'start-server' -WindowStyle Hidden -PassThru
	# Not -Wait, which would also wait for the server
	if (-not $starter.WaitForExit(15000)) { Write-Host 'adb is slow to start, so the export may not end by itself.' }
}

# The same goes for the servers that the C# compiler leaves behind for the next build
$env:UseSharedCompilation = 'false'
$env:MSBUILDDISABLENODEREUSE = '1'

# Without the line for every packed file, so that errors can be seen.
# Windows PowerShell would stop at the first line of stderr otherwise.
$ErrorActionPreference = 'Continue'
& $godot --headless --path $project --export-release 'Windows Desktop' $newExe 2>&1 |
	ForEach-Object { "$_" } | Where-Object { $_ -notmatch 'savepack' } | Tee-Object -Variable output
$code = $LASTEXITCODE
$ErrorActionPreference = 'Stop'

# Godot says that all went well when the C# code doesn't compile, and exports a game without it
$isCodeBroken = [bool]($output -match 'Export \.NET Project|Failed to build project')
if ($isCodeBroken) {
	# Only to show what is wrong
	dotnet build (Join-Path $project 'Space.csproj') -c ExportRelease -v quiet -nologo
}
if ($isCodeBroken -or $code -ne 0 -or -not (Test-Path $newExe)) {
	Remove-Item $new -Recurse -Force
	Write-Host 'BUILD FAILED. The last build was not changed.'
	exit 1
}

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($newZip, 'Create')
try {
	[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $newExe, 'Space.exe') | Out-Null
}
finally { $archive.Dispose() }
Move-Item $newZip $zip -Force

try {
	Get-ChildItem $new | Move-Item -Destination $builds -Force
}
catch {
	Write-Host 'Space.exe is still the old one, because the game is running. The zip has the new one.'
}
Remove-Item $new -Recurse -Force

$seconds = [int]((Get-Date) - $start).TotalSeconds
Write-Host ("Done in {0} s: {1} ({2:N0} MB)" -f $seconds, $zip, ((Get-Item $zip).Length / 1MB))
