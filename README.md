# asmr_player

Windows x64 本地音声与视频播放器。按作品浏览封面，用声优、社团、系列和标签筛选，打开作品后可以选择章节、切换插画和调整电影字幕。

播放器离线运行，只读扫描作品目录。收藏、半星评分、进度和个人修改保存在当前 Windows 用户的本地数据库中。

## 第一次使用

1. 完整解压 Windows x64 版本，打开 `asmr_player.exe`。如果拿到的是源码，先按下方步骤构建。
2. 每部作品使用独立目录。最简单的结构是 `作品库/LOCAL-0001 - 夜雨/audio/main/01 - 雨声.wav`。
3. 在首页点击「选择作品库」，选中最外层的「作品库」。打开封面查看章节，点击底部播放栏的封面进入沉浸模式。

WAV 和 MP3 可以作为同一章的不同音质。可选的 `work.json` 用于补充标题、声优和标签。播放器不会替你移动、重命名或下载作品。

[使用说明](docs/使用说明.md) · [目录与字幕命名](docs/音声库目录规范.md) · [标签分类](docs/标签分类规范.md)

## 从源码运行

在 Windows x64 上安装 .NET 10 SDK 和 PowerShell 7，在仓库根目录运行以下命令。首次还原依赖需要访问 NuGet。

```powershell
dotnet restore src --locked-mode
dotnet run --project src --no-restore
```

## 打包与测试

```powershell
./scripts/package.ps1
./scripts/test.ps1
```

打包生成 `dist/asmr_player/` 和 `dist/asmr_player-win-x64.zip`。测试还需要 FFmpeg，可用 `./scripts/test.ps1 -Ffmpeg "路径\ffmpeg.exe"` 指定程序。测试会生成合成音视频，在 `.build/QA` 内使用独立数据库。

## 源码导览

| 目录 | 用途 |
| --- | --- |
| [src/Views](src/Views) | 窗口导航、作品页、播放界面和设置 |
| [src/ViewModels](src/ViewModels) | 作品库筛选状态、搜索与排序 |
| [src/Models](src/Models) | 作品、章节、用户偏好与收听记录 |
| [src/Services](src/Services) | 目录扫描、数据库、播放引擎与字幕解析 |
| [src/Controls](src/Controls) | 共用界面组件与图片加载 |
| [tests](tests) 和 [scripts](scripts) | 自测、测试素材生成与打包 |
| [docs](docs) | 使用、设计与开发文档 |

[从启动到播放的代码路径](docs/源码导览.md) · [技术选型与验收](docs/技术选型与验收.md)

## 许可证

asmr_player 的原创代码采用 [GNU 通用公共许可证第 3 版](LICENSE)（`GPL-3.0-only`）。你可以按该许可证使用、修改和再分发程序。软件按现状提供，不附带任何担保。

第三方组件各自遵循其原有许可证，详见[组件说明](licenses/NOTICE.md)。仓库不包含用户的作品库或收听记录。
