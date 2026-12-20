param([Parameter(Mandatory)][string]$Game)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'White Knuckle_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$out = Join-Path $PSScriptRoot 'bin'
New-Item $out -ItemType Directory -Force | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = foreach ($name in 'mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','Newtonsoft.Json') {
    "/reference:$managed\$name.dll"
}
& $csc /nologo /target:library /nostdlib /noconfig /codepage:65001 /optimize @refs "/reference:$core\BepInEx.dll" "/reference:$core\Mono.Cecil.dll" "/out:$out\WKCoopUpdater.dll" "$PSScriptRoot\Package.cs" "$PSScriptRoot\Updater.cs"
if ($LASTEXITCODE) { throw 'Plugin build failed' }
& $csc /nologo /target:winexe /optimize /reference:System.Windows.Forms.dll "/out:$out\WKCoopRestart.exe" "$PSScriptRoot\Restart.cs"
if ($LASTEXITCODE) { throw 'Helper build failed' }
