param([Parameter(Mandatory=$true)][string]$GameDir)
$ErrorActionPreference='Stop'
function Hash($path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
$archive=Join-Path $PSScriptRoot 'MelonLoader.x86.zip'
if((Hash $archive) -ne 'D8DCF772E55F1EDBF7E25976E228EF9443F541AED77491FC387E56ED9165A580'){throw '官方加载器压缩包校验失败。'}
if(!(Test-Path -LiteralPath (Join-Path $GameDir 'PWAAT.exe'))){throw '找不到 PWAAT.exe，请传入正确的 -GameDir。'}
if((Hash (Join-Path $GameDir 'PWAAT_Data\Managed\Assembly-CSharp.dll')) -ne '8C419D19C86812497CABF9E29B2C87651156A2D705176DADBFEC9B066747D15F'){throw '游戏脚本版本不匹配，请检查旧式补丁或游戏构建号。'}
if(Get-Process PWAAT -ErrorAction SilentlyContinue){throw '请保存进度并退出游戏，再执行安装。'}
$stage=Join-Path $GameDir ('Pwaat-Install-'+[guid]::NewGuid())
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
    Expand-Archive -LiteralPath $archive -DestinationPath $stage
    $files=@('version.dll','Mods\PwaatBilingual.dll','Mods\PwaatRoomMouse.dll')
    [IO.Directory]::CreateDirectory("$stage\Mods") | Out-Null
    foreach($name in 'PwaatBilingual.dll','PwaatRoomMouse.dll'){
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "Mods\$name") -Destination "$stage\Mods"
    }
    foreach($rel in $files){
        $dest=Join-Path $GameDir $rel
        if((Test-Path -LiteralPath $dest) -and (Hash $dest) -ne (Hash (Join-Path $stage $rel))){throw "检测到同名的其他版本，请先核对文件：$dest"}
    }
    $loader=Join-Path $GameDir 'MelonLoader'
    if(Test-Path -LiteralPath $loader){
        foreach($file in (Get-ChildItem -LiteralPath "$stage\MelonLoader" -File -Recurse)){
            $dest=Join-Path $GameDir $file.FullName.Substring($stage.Length+1)
            if(!(Test-Path -LiteralPath $dest) -or (Hash $dest) -ne (Hash $file.FullName)){throw "现有加载器与官方包不同：$dest"}
        }
    } else {
        [IO.Directory]::Move("$stage\MelonLoader",$loader)
    }
    [IO.Directory]::CreateDirectory((Join-Path $GameDir 'Mods')) | Out-Null
    foreach($rel in @('Mods\PwaatBilingual.dll','Mods\PwaatRoomMouse.dll','version.dll')){
        $dest=Join-Path $GameDir $rel
        if(!(Test-Path -LiteralPath $dest)){[IO.File]::Move((Join-Path $stage $rel),$dest)}
    }
    Write-Host '已安装 MelonLoader 0.7.1 x86 和两个插件。请从 Steam 启动游戏。'
} finally {
    $resolved=(Resolve-Path -LiteralPath $stage).Path
    $parent=(Resolve-Path -LiteralPath $GameDir).Path
    if([IO.Path]::GetDirectoryName($resolved) -eq $parent -and [IO.Path]::GetFileName($resolved) -match '^Pwaat-Install-[0-9a-f-]{36}$'){
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
