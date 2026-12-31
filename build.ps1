param(
    [Parameter(Mandatory=$true)][string]$Game,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$managed = Join-Path $Game 'Rhythm Doctor_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$version = [regex]::Match((Get-Content src\Plugin.cs -Raw), 'BepInPlugin\(Id,"Beat Coach","([\d.]+)"').Groups[1].Value
if (!$version) { throw 'Missing plugin version' }
$cache = "$PSScriptRoot\.cache"
$work = Join-Path $cache ([guid]::NewGuid().ToString('N'))
$plugin = "$work\plugin\BepInEx\plugins\BeatCoach"
New-Item -ItemType Directory -Force -Path $plugin,"$PSScriptRoot\dist" | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Get-Dependency($Name, $Url, $Hash) {
    $file = Join-Path $cache $Name
    if (!(Test-Path $file)) { Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $file }
    if ((Get-FileHash $file).Hash -ne $Hash) { throw "SHA-256 mismatch for $Name" }
    return $file
}
if ($Package) {
    $loader = Get-Dependency 'BepInEx.zip' 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip' '6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755'
    $source = Get-Dependency 'UnityDoorstop-v4.6.0-source.zip' 'https://codeload.github.com/NeighTools/UnityDoorstop/zip/refs/tags/v4.6.0' '95A3D62F5CB2FC792F1DFC61E6B09F78E685E0966401E6F9E6FA58540249E0EA'
    [IO.Compression.ZipFile]::ExtractToDirectory($loader,"$work\full")
    $core = "$work\full\BepInEx\core"
}
$refs = 'mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','Assembly-CSharp','RDTools','UnityEngine.InputLegacyModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.AudioModule','Unity.TextMeshPro' | ForEach-Object { "/r:$managed\$_.dll" }
$refs += @("/r:$core\0Harmony.dll","/r:$core\BepInEx.dll")
$files = (Get-ChildItem src -Filter *.cs -File | Sort-Object Name).FullName
& $csc /nologo /noconfig /nostdlib /target:library /optimize+ /codepage:65001 "/out:$plugin\BeatCoach.dll" $refs $files
if ($LASTEXITCODE) { throw 'Plugin build failed' }
& $csc /nologo "/out:$work\Verify.exe" "/r:$plugin\BeatCoach.dll" "/r:$core\0Harmony.dll" tools\Verify.cs
if ($LASTEXITCODE) { throw 'Verifier build failed' }
& "$work\Verify.exe" $managed $core $plugin
if ($LASTEXITCODE) { throw 'Patch validation failed' }
Copy-Item "$plugin\BeatCoach.dll" dist -Force
if (!$Package) { return }
$bundle = "$work\full\BepInEx\plugins\BeatCoach"
New-Item -ItemType Directory -Path "$bundle\ThirdParty" -Force | Out-Null
Copy-Item "$plugin\BeatCoach.dll" $bundle
Copy-Item ThirdParty\*.txt "$bundle\ThirdParty"
Copy-Item $source "$bundle\ThirdParty"
foreach ($kind in 'Plugin','Full-win-x64') {
    $folder = if ($kind -eq 'Plugin') { "$work\plugin" } else { "$work\full" }
    $zip = "$work\BeatCoach-$version-$kind.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($folder,$zip,[IO.Compression.CompressionLevel]::Optimal,$false,[Text.Encoding]::UTF8)
    Copy-Item $zip dist -Force
    Get-FileHash "dist\BeatCoach-$version-$kind.zip" | Format-List
}
