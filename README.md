# 逆转裁判123 翻译 Mod

适用于《逆转裁判123：成步堂精选集》Windows Steam 版（构建号 `20282248`）。使用 MelonLoader，按 F8 或手柄 L3 / LS 即可在当前对白的简体中文和英文之间切换。另附可单独安装的调查放大镜鼠标跟随插件。

## 第一步：安装 MelonLoader

1. 退出游戏。在 Steam 库里右键游戏，选择 **管理 → 浏览本地文件**。含有 `PWAAT.exe` 的文件夹就是下文的**游戏目录**。
2. 在官方发布页的 **Assets** 中下载 **`MelonLoader.x86.zip`**。已验证的版本是 **0.7.1**。这款游戏是 32 位，即使 Windows 是 64 位也要选 x86。[MelonLoader 0.7.1 官方下载页](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.1)
3. 把压缩包里的 `MelonLoader` 文件夹和 `version.dll` 解压到游戏目录。`version.dll` 应与 `PWAAT.exe` 在同一层。
4. 从 Steam 启动游戏，到标题画面后退出。打开游戏目录里的 `MelonLoader\Latest.log`，看到 `MelonLoader v0.7.1` 就可以继续。已经装好这个版本的玩家可以直接从第二步开始。

## 第二步：安装 Mod

**已有插件 DLL 的玩家**直接跳到「复制到游戏」。从 GitHub 下载源码的玩家，请先在本机编译一次。

### 从源码生成 DLL

下载并解压本仓库，或用 Git 克隆仓库。在包含 `README.md` 和 `Source` 的文件夹打开 PowerShell。构建需要 Python 3 和 Windows .NET Framework 4.x 的 C# 编译器。把第一行的示例路径换成第一步找到的游戏目录，然后依次运行：

```powershell
$game = 'D:\Games\SteamLibrary\steamapps\common\Phoenix Wright Ace Attorney Trilogy'
python -m pip install pycryptodome
powershell -NoProfile -ExecutionPolicy Bypass -File .\Source\Build.ps1 -GameDir $game
```

编译完成后，**源码目录**下的 `Mods` 文件夹里会出现两个文件：

| 文件 | 游戏内操作 |
| --- | --- |
| `PwaatBilingual.dll` | 在简中或英文对白中按 **F8** 或**按下左摇杆（L3 / LS）**，查看当前这句的另一种官方文本，再按一次切回。 |
| `PwaatRoomMouse.dll` | 在房间里点「调查」，移动鼠标让放大镜跟随，单击线索进行调查。 |

### 复制到游戏

退出游戏，把想用的 DLL 复制到**游戏目录下的 `Mods` 文件夹**。如果这个文件夹还不存在，就在 `PWAAT.exe` 旁新建一个。两个都安装时，目录如下：

```text
Phoenix Wright Ace Attorney Trilogy/
├── PWAAT.exe
├── version.dll
├── MelonLoader/
└── Mods/
    ├── PwaatBilingual.dll
    └── PwaatRoomMouse.dll
```

从 Steam 启动游戏。到标题画面后，在 `MelonLoader\Latest.log` 中搜索 `PWAAT Bilingual Dialogue` 或 `PWAAT Room Mouse`，即可确认对应 Mod 已加载。

## 卸载 Mod

退出游戏，从游戏目录的 `Mods` 文件夹移走对应 DLL 即可。

## 对白从哪里来？

构建时，脚本读取玩家本机的中英文剧本，按说话人和演出指令匹配对白页。插件内的索引只保存文件名、文件哈希和页位置。游戏运行时，插件才从本机读取当前这句台词。部分台词有删改或分页差异，找不到对应页时会保留原文。
