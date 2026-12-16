# YOLO Desktop

[**下载 Windows x64 安装包**](https://github.com/cyancity/yolo-desktop/releases/latest/download/YOLO-Desktop.exe)　·　[更新记录与 SHA-256](https://github.com/cyancity/yolo-desktop/releases/latest)　·　[反馈问题](https://github.com/cyancity/yolo-desktop/issues)

为 Windows 11 x64 整理的一套个人桌面配置。公开测试，基于 [WinRust v0.8.3](https://github.com/Lemxy/WinRust) 和 [Stage Manager for Windows 0.2.23](https://github.com/e1roy/stage-manager-for-windows)，另含独立的 DeskFold。由 cyancity 维护，与两个上游项目独立发布。

## 从这里开始

下载后运行 YOLO-Desktop.exe，勾选想用的组件，点「安装」。无需手动安装开发环境。已有 WinRust 底栏、台前调度或 DeskFold 的用户，请先退出对应旧程序并关掉它的自启，或取消勾选对应项。首次安装包没有 Windows Authenticode 签名，请先核对发布地址与 SHA-256。遇到组织策略限制时请联系管理员。

| 组件 | 使用方式 |
| --- | --- |
| 悬浮底栏与灵动岛 | 底栏随系统切换浅深色。右键托盘上箭头选择常用图标。播放音乐时将鼠标移到顶部胶囊。 |
| 台前调度 | 左侧预览切换窗口。双击桌面空白处收起，单击保留原来的焦点行为。 |
| DeskFold | 蓝色文件夹打开桌面分组。右键调节默认宽度和玻璃效果。默认不隐藏桌面快捷方式。 |
| Rust 任务管理器 | 从开始菜单的 YOLO Desktop 文件夹打开。系统快捷键继续使用原生任务管理器。 |

同时开启台前调度和 DeskFold 后，在当前普通窗口内按 **Ctrl + Alt + 滚轮** 等比缩放，**Ctrl + Alt + 中键** 复原。默认宽度为工作区的 65%，滑杆可调至 45%～90%。直播多窗布局可暂停自动居中。最大化和全屏窗口跳过缩放。

## Windows 原生入口

Windows 11 运行资源管理器时，左键扬声器打开系统快速设置，右键打开系统音量混合器，中键进入系统蓝牙设置。左键时钟查看日历和通知，右键进入日期时间设置。输入法指示器左键切换布局。可用的面板取决于 Windows 版本。豆包、托盘分组、桌面抽屉和灵动岛保留各自的交互。

## 退出和恢复

- 从开始菜单运行「退出并恢复桌面」，正常退出调度、抽屉与底栏。重新打开用「启动 YOLO Desktop」。若底栏崩溃且原生任务栏未恢复，可按 Win + R 运行 `%LOCALAPPDATA%\YoloDesktop\app\topbar.exe --restore`。
- 开始菜单打开 YOLO Desktop →「一键卸载 YOLO Desktop」，立即卸载，无二次确认。也可从 Windows「已安装的应用」卸载。建议先关闭独立任务管理器。卸载会保留用户设置和本地歌词。重新运行安装包可调整组件和自启。
- 配置在 `%LOCALAPPDATA%\YoloDesktop`，任务管理器配置在 `%APPDATA%\YoloDesktop`。升级只补充缺少的默认文件。没有打包私人快捷方式、账号、系统优化、蓝牙驱动或其他独立软件。
- DeskFold 可选隐藏已分组的快捷方式，仅改变文件隐藏属性，退出时恢复。每组最多显示九个快捷方式。网易云兼容逻辑可能读取本机最近播放记录。在线歌词查询默认关闭。本地同步歌词放在 `%LOCALAPPDATA%\YoloDesktop\WinRust\Island\Lyrics`，文件名采用「歌手 - 歌名.lrc」。同步效果取决于播放器提供的进度。

## 更新方式

安装时可取消「接收 YOLO Desktop 更新提醒」。启用后，启动时和运行期间每 30 分钟从 GitHub 检查一次。新版本会提示，确认后下载并校验签名和 SHA-256，再打开安装器。也可从开始菜单手动「检查更新」。若无法访问 GitHub，继续使用当前版。更新时会短暂重启桌面组件。

默认发布渠道只跟随本仓库的稳定 Release。请勿将上游安装程序覆盖到此目录。上游的新版先经过补丁兼容性检查、编译和人工试用，再随本项目发布。首版未在所有屏幕缩放、显卡、企业权限和播放器组合上实测。建议先在非关键桌面环境试用。

## 开发与许可

[构建和维护指引](MAINTAINING.md) · [修改清单](patches/series.txt) · [第三方许可](licenses)

新增代码以 MIT 许可发布。WinRust 及台前调度的原始版权和许可随安装包提供。
