param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$LoaderDir=(Join-Path $GameDir 'MelonLoader')
)
$ErrorActionPreference='Stop'
$managed=Join-Path $GameDir 'PWAAT_Data\Managed'
$refs=Join-Path $LoaderDir 'net35'
if((Get-FileHash -LiteralPath "$managed\Assembly-CSharp.dll").Hash -ne '8C419D19C86812497CABF9E29B2C87651156A2D705176DADBFEC9B066747D15F'){throw 'Expected unmodified Steam build 20282248.'}
$compiler="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$names='mscorlib','System','System.Core','Assembly-CSharp','Assembly-CSharp-firstpass','UnityEngine','UnityEngine.CoreModule','UnityEngine.TextRenderingModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.IMGUIModule','UnityEngine.InputModule'
$argsForCsc=@('/nologo','/noconfig','/nostdlib','/target:library','/optimize')
$argsForCsc+=@($names | ForEach-Object {"/r:$managed\$_.dll"})
$argsForCsc+="/r:$refs\MelonLoader.dll","/r:$refs\0Harmony.dll"
$mods=New-Item -ItemType Directory -Force (Join-Path (Split-Path $PSScriptRoot -Parent) 'Mods')
$index=Join-Path ([IO.Path]::GetTempPath()) ('pwaat-'+[Guid]::NewGuid()+'.bin')
try {
    python "$PSScriptRoot\build_index.py" $index "$GameDir\PWAAT_Data\StreamingAssets"
    if($LASTEXITCODE -or (Get-Item $index).Length -le 8){throw 'Index failed.'}
    & $compiler @argsForCsc "/out:$mods\PwaatBilingual.dll" "/resource:$index,index.bin" "$PSScriptRoot\BilingualMod.cs" "$PSScriptRoot\Toggle.cs"
    if($LASTEXITCODE){throw 'Bilingual mod compilation failed.'}
    & $compiler @argsForCsc "/out:$mods\PwaatRoomMouse.dll" "$PSScriptRoot\RoomMouseMod.cs" "$PSScriptRoot\HoverPointer.cs"
    if($LASTEXITCODE){throw 'Room mouse mod compilation failed.'}
} finally {if(Test-Path -LiteralPath $index){Remove-Item -LiteralPath $index}}
