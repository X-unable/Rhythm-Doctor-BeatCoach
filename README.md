# 节拍助手 · Beat Coach

[English](README.en.md) · [下载最新版本](https://github.com/X-unable/Rhythm-Doctor-BeatCoach/releases/latest)

《节奏医生》的非官方练习插件，适用于 Windows x64 的 Unity Mono 版。你可以看下一拍的按键时机，退回刚错过的小节，或者把最难的几小节单独循环。

> **只想练习？** 第一次演奏前，进入 **设置 → 节拍助手 → 成绩保存**，选择 **仅练习**。默认的「正常结算」允许游戏记录包括全自动在内的辅助成绩。

## 安装

**大多数玩家下载 `Full-win-x64.zip` 结尾的完整版即可。** 在 [Releases](https://github.com/X-unable/Rhythm-Doctor-BeatCoach/releases/latest) 的 Assets 中二选一。GitHub 自动生成的 Source code 是源码，不能直接安装。

1. 退出游戏。在 Steam 库中右键《节奏医生》，选择 **管理 → 浏览本地文件**。找到 `Rhythm Doctor.exe` 所在的目录。
2. 按照下表解压。压缩包里的 `BepInEx` 文件夹应与游戏程序并排，外面不要多套一层文件夹。
3. 从 Steam 启动游戏，在主菜单或暂停菜单的设置里找到带心电图图标的「节拍助手」。

| 下载哪个包 | 怎么装 |
| --- | --- |
| **Full-win-x64** · 首次安装 | 把压缩包内的全部内容解压到游戏根目录。包含 BepInEx 5.4.23.6 和 HarmonyX。若已有 `winhttp.dll` 或 `doorstop_config.ini`，请先确认加载器类型，避免覆盖其他 Mod。 |
| **Plugin** · 已安装兼容的 BepInEx 5 | 把包内的 `BepInEx` 文件夹合并到游戏根目录，更新时仅替换原有的 `BeatCoach.dll`。无需再装完整版。 |

最终应当只有一份 `BepInEx/plugins/BeatCoach/BeatCoach.dll`。如果你用过直接修改游戏 DLL 的旧版，请先恢复原版 `Assembly-CSharp.dll`，移出旧的 `Rhythm Doctor_Data/Managed/Coach.dll`。

### BepInEx 5

[BepInEx](https://github.com/BepInEx/BepInEx) 是游戏启动时加载插件的框架。它会从 `BepInEx/plugins` 加载节拍助手，再由助手通过 HarmonyX 在运行时接入游戏。安装插件无需替换游戏原版 DLL。

**使用完整版时，无需单独安装 BepInEx。** 如果想自己安装框架，再搭配纯插件包，请按以下步骤操作。

1. 打开 [BepInEx 5.4.23.6 官方发布页](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)，在 Assets 中选择 `BepInEx_win_x64_5.4.23.6.zip`。这是完整版使用的 Windows 64 位版本。
2. 参照 [BepInEx 5 官方安装指南](https://docs.bepinex.dev/articles/user_guide/installation/index.html)，把压缩包里的全部内容解压到 `Rhythm Doctor.exe` 所在目录。启动一次游戏，再退出。
3. 确认生成了 `BepInEx/config/BepInEx.cfg`，再按上表安装 **Plugin 纯插件包**。重新启动后，可在 `BepInEx/LogOutput.log` 中搜索 `Beat Coach` 确认插件是否加载。

## 练一段

<img align="right" width="100" src="assets/stranger.gif" alt="神秘人的像素头像">

安装插件后，每个存档首次进入主线选关界面时，神秘人都会打来一通电话。老存档也适用，看完或跳过后不会再自动播放。按空格继续，Esc 跳过。在主线选关界面，等对白结束并关闭菜单后，单按 **Home** 即可回看教学。这个快捷键不受练习面板改键影响。

假设你总在第 8 到第 11 小节失手。在第 8 小节按 **F5**，第 11 小节按 **F6**，再按 **F7**。助手会循环这四小节，再按一次 F7 就能接着演奏。错过起点时，可以用 **F2** 打开练习面板微调范围。

提示条上，光点到达白色 **NOW** 线时按下。**TAP** 表示点按，**HOLD** 表示按住，**UP** 表示松开。进度前的 **≈** 代表时长由音轨估算。

### 默认快捷键

| 按键 | 功能 |
| --- | --- |
| Home | 在主线选关界面回看神秘人教学（固定按键） |
| F1 | 切换全自动演奏。开始游戏和推进对白仍需自己操作 |
| F2 | 打开或关闭练习面板 |
| F3 | 使用辅助后从头重开 |
| F4 | 跳到起点 A |
| F5 / F6 | 将当前小节设为第一小节 / 最后一小节 |
| F7 | 开始或停止循环 |
| F9 / F10 | 显示或隐藏提示条 / 在屏幕上下方切换 |
| PgUp / PgDn | 快退 / 快进，默认每次两小节 |
| `[` / `]`、`,` / `.` | 在练习面板中微调起点和终点 |

在 **设置 → 节拍助手 → 助手快捷键** 中改键。设置和按键保存在游戏根目录的 `BeatCoach.ini`。

### 成绩保存

| 模式 | 结算规则 |
| --- | --- |
| 正常结算（默认） | 交给游戏按原有规则结算，包括使用全自动、跳转或循环的对局 |
| 自动判断 | 显示提示或进度条、打开面板、标记范围、实际代按、跳转或循环都会触发 **NO RANK**。中途关闭不会清除记录，从头重开后重新判断 |
| 仅练习 | 无论是否用过辅助，均跳过常规评级 |

想在「自动判断」下手动计分，请在开演前隐藏提示条并关闭全自动。跳过评级不保证隔离 Steam 成就或其他进度统计。

## 兼容性与卸载

- 支持使用标准判定的官方关卡和自制谱面。特殊脚本、分支、换曲和编辑器试玩可能影响提示、跳转或全自动。快退只能回到本次演奏中已记录的同一音轨位置。
- 设置里找不到插件时，检查 `BepInEx/LogOutput.log` 中的 `Beat Coach` 记录。游戏更新可能改变补丁所依赖的内部方法。
- 卸载时退出游戏，将 `BepInEx/plugins/BeatCoach` 移出游戏目录。保留 `BeatCoach.ini` 可以沿用配置。其他插件可能仍依赖 BepInEx。

## 从源码构建

需要 Windows、PowerShell、.NET Framework 4.x 编译器和本地游戏文件。在仓库根目录运行以下命令，替换成自己的游戏路径。

```powershell
.\build.ps1 -Game 'D:\Steam\steamapps\common\Rhythm Doctor' -Package
```

`-Package` 会下载并校验固定版本的依赖，离线检查补丁并在 `dist/` 生成两个安装包。已有 BepInEx 5 时可省略该参数，只构建插件。构建不会启动或修改游戏。

本项目与游戏开发团队无隶属关系，不含游戏本体。完整版随附的第三方许可证和来源见 [ThirdParty](ThirdParty/)。
