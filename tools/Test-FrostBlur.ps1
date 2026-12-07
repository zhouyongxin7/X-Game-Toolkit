param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$workspace = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $OutputDirectory) { $OutputDirectory = Join-Path ([IO.Path]::GetTempPath()) ('XGameToolkit-FrostBlur-' + [guid]::NewGuid().ToString('N')) }
$output = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $output) { throw 'Use a fresh output directory; earlier results are retained.' }
$null = New-Item -ItemType Directory -Path $output
$utf8 = New-Object Text.UTF8Encoding($false)
$manifest = @('src/UI/DesignSystem/Painting/FrostBlur.cs', 'tests/FrostBlurChecks.cs', 'tools/Test-FrostBlur.ps1') | ForEach-Object {
    $original = Join-Path $workspace $_
    $copy = Join-Path $output ([IO.Path]::GetFileName($_))
    Copy-Item -LiteralPath $original -Destination $copy
    [pscustomobject]@{ RelativePath=$_; Original=$original; Frozen=$copy; SHA256=(Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash }
}
$framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$exe = Join-Path $output 'FrostBlurChecks.exe'
$compileLog = Join-Path $output 'compile.log'
$arguments = @('-nologo', '-noconfig', '-nostdlib+', '-target:exe', '-platform:x64', '-optimize+', '-codepage:65001', '-warn:4', ('-out:' + $exe))
$arguments += @('mscorlib.dll', 'System.dll', 'System.Core.dll') | ForEach-Object { '-reference:' + (Join-Path $framework $_) }
$arguments += @((Join-Path $output 'FrostBlur.cs'), (Join-Path $output 'FrostBlurChecks.cs'))
& $compiler @arguments *> $compileLog
if ($LASTEXITCODE -ne 0) { Get-Content -LiteralPath $compileLog; throw 'FrostBlur fixture compilation failed.' }
$start = New-Object Diagnostics.ProcessStartInfo
$start.FileName=$exe; $start.WorkingDirectory=$output; $start.UseShellExecute=$false; $start.CreateNoWindow=$true; $start.WindowStyle='Hidden'
$start.RedirectStandardOutput=$true; $start.RedirectStandardError=$true
$start.StandardOutputEncoding=$utf8; $start.StandardErrorEncoding=$utf8
$child = [Diagnostics.Process]::Start($start)
try {
    $stdout=$child.StandardOutput.ReadToEndAsync(); $stderr=$child.StandardError.ReadToEndAsync()
    if (-not $child.WaitForExit(15000)) { $child.Kill(); throw 'FrostBlur checks timed out without retry.' }
    $child.WaitForExit()
    $text=$stdout.Result+$stderr.Result
    [IO.File]::WriteAllText((Join-Path $output 'FrostBlur-result.txt'), $text, $utf8)
    if ($child.ExitCode -ne 0) { Write-Output $text; throw 'FrostBlur checks failed.' }
    Write-Output $text.Trim()
} finally { $child.Dispose() }
$drift = @($manifest | Where-Object { (Get-FileHash -LiteralPath $_.Original -Algorithm SHA256).Hash -ne $_.SHA256 } | Select-Object -ExpandProperty RelativePath)
$verification = [pscustomobject]@{Passed=$drift.Count -eq 0; SourceManifest=$manifest; SourceDrift=$drift; ProductStarted=$false; VisibleWindows=0; NativeWrites=0; RegistryWrites=0; Boundary='Real FrostBlur.cs only; no WinForms, GDI+ or application entry point'}
$verification | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $output 'verification.json') -Encoding UTF8
if ($drift.Count) { throw 'Sources changed during the checks; results do not describe the current workspace.' }
Write-Output ('OUTPUT ' + $output)
