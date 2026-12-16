# 维护 YOLO Desktop

## 三个来源

- WinRust 的底栏和灵动岛共用 topbar.exe。任务管理器是 rtaskmgr-win32.exe。两者都由源码编译。[补丁顺序](patches/series.txt)中前九项是基础集成，其余包含音乐、玻璃、布局和交互。standalone.patch 最后应用，把主题和常用偏好放进用户目录。
- Stage Manager for Windows 使用 patches/stage.patch 改动 Go 源码，包括动画节奏、悬停放大、双击桌面、壁纸命中和计时诊断。使用 STAGEMANAGER_DATA_DIR 隔离配置和窗口停放记录。
- DeskFold 是独立 C# 程序。它通过停放记录感知窗口回到前台，自行处理居中、缩放、文件夹分组和壁纸折射。桌面文件和缓存不入库。

## 上游同步

GitHub Actions 每六小时查看两个上游稳定 Release。发现新版时在临时目录重放补丁。能反向校验的已合入补丁可以跳过，其他冲突须人工解决。候选构建只有仓库读取权限，不接触签名密钥，不能发布。CI 的定时任务可能延迟。

升级时检查上游变更并逐项移除已吸收的补丁。把确认过的提交与树哈希写回 Build.ps1，同步更新 workflow 的版本比较和许可证。一个功能优先保留一个补丁，避免在公共补丁里写入个人路径。当前 22 号补丁含输入法、原生快捷键与紧凑托盘，按需拆分。

## 构建

Windows x64、PowerShell 7.3+、Git、Rust stable MSVC、VS C++ Build Tools、Windows SDK、Go 1.27.3、.NET Framework 4.8 和 NSIS 3。Go 工具链按 go.mod 解析版本。mygo 首次构建可能下载 NSIS。

    ./Build.ps1 -CheckOnly
    ./Build.ps1 -Maker 'C:\Program Files (x86)\NSIS\makensis.exe'
    ./Build.ps1 -Latest -CheckOnly

正式构建只使用固定提交，核对 Git 树并执行 Rust 定向测试和 Go 测试。候选构建可加 -Latest。测试包在 dist 中。本地修改 DeskFold 后可通过 Package.ps1 -Bin 指向包含已构建的两个 Rust 程序和台前调度的目录，重新编译 C# 和安装包。

## 发布

1. 更新 VERSION。使用干净目录从固定提交构建。核查依赖许可、二进制中的用户路径、默认联网开关和配置隔离。
2. 试用浅深色、窗口停放与退出恢复、双击、缩放、媒体会话、升级保留设置和卸载。避免同时启动其他接管桌面的程序。
3. 在持有本地 Windows CNG 发布密钥的账户运行 ./Sign.ps1。仅发布 dist 中的 YOLO-Desktop.exe、SHA256SUMS.txt、update.txt。签名覆盖版本号和安装包哈希。创建 v 加版本号的 GitHub Release。不要更换同版本资产。
4. 在已安装版本里验证「检查更新」。发布密钥与 Authenticode 独立，公钥随客户端分发。私钥没有放在 Git 或 CI 中，重装发布机前必须先做密钥迁移规划。旧密钥丢失后，旧客户端无法信任新密钥，需要手动重新安装。

维护者已有的个人安装不自动改为公开版。需要单独验证其自启任务及配置，避免覆盖个人环境。
