param([Parameter(Mandatory)][string]$Game, [Parameter(Mandatory)][string]$Setup)
$ErrorActionPreference = 'Stop'
Add-Type -Path "$Game\BepInEx\core\Mono.Cecil.dll"
Add-Type -Path "$PSScriptRoot\bin\WKCoopUpdater.dll"
[void][Reflection.Assembly]::LoadFrom("$PSScriptRoot\bin\WKCoopRestart.exe")
$listing = '[{"name":"WKCoop-Setup-0.4.15.exe","size":5360128,"sha":"c490d5345cd1d32996edc154278d4a8455944f16"}]'
if ([Package]::Latest($listing,[version]'0.4.15') -or [Package]::Latest($listing,[version]'0.5.0')) { throw 'Downgrade or repeat' }
$pkg = [Package]::Latest($listing,[version]'0.4.9')
$data = [IO.File]::ReadAllBytes((Resolve-Path $Setup).Path)
$dll = $pkg.Extract($data)
$data[0] = 0
try { $pkg.Extract($data); throw 'Accepted modified payload' } catch [IO.InvalidDataException] {}
$dir = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))
$file = Join-Path $dir.FullName WKCoop.dll
[IO.File]::WriteAllText($file,'previous')
[IO.File]::WriteAllBytes("$file.pending",$dll)
try { [Restart]::Replace($file,'bad'); throw 'Accepted wrong digest' } catch [IO.InvalidDataException] {}
[Restart]::Replace($file,[Restart]::Digest($dll))
if ([IO.File]::ReadAllText("$file.bak") -ne 'previous' -or
    [Restart]::Digest([IO.File]::ReadAllBytes($file)) -ne [Restart]::Digest($dll)) { throw 'Replacement failed' }
Remove-Item -LiteralPath $file,"$file.bak"
Remove-Item -LiteralPath $dir.FullName
'PASS'
