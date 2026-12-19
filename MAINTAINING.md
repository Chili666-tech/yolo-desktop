# 维护 YOLO Desktop

## 三个来源

- WinRust 的底栏和灵动岛共用 topbar.exe，任务管理器使用 rtaskmgr-win32.exe。这个预览分支以 WinRust 主分支的固定提交为基础。构建只读取 patches/winrust-main 下的七个补丁，依次处理配置和主题、音乐和灵动岛、底栏交互、Chrome 分组、Oxid 主题兼容、悬浮胶囊玻璃和智能隐藏。旧系列留给 0.2.4 的维护分支。
- Stage Manager for Windows 使用 patches/stage.patch 改动 Go 源码，包括动画节奏、悬停放大、双击桌面、壁纸命中和计时诊断。使用 STAGEMANAGER_DATA_DIR 隔离配置和窗口停放记录。
- DeskFold 是独立 C# 程序。它通过停放记录感知窗口回到前台，自行处理居中、缩放、文件夹分组和壁纸折射。桌面文件和缓存不入库。

## 台前调度对话框重绘

独立补丁 `patches/stage-dialog-repaint.patch` 修复标准 Win32 对话框（`#32770`）从屏幕外返回时背景残留的问题。普通窗口继续沿用原有动画。升级时可独立比对上游是否已修复。

在交互式 Windows 桌面做像素回归时，将 `tests/paintprobe_test.go` 复制到打过补丁的临时源码 `stage_mgr_go/internal/parking/` 下。在 `stage_mgr_go` 运行以下命令。测试创建两个临时对话框和一个子控件，模拟背景内容失效，检查 40 轮切换后的背景颜色。黑色高对比度主题可能跳过测试，请检查是否实际执行。

    go test -tags dialogprobe ./internal/parking -run TestDialogPaintProbe -count=1 -v

## QQ 音乐收起后露边

`patches/stage-qqmusic-edge.patch` 只在停放 QQ 音乐的标准主窗口时跳过位置协商。普通窗口和从预览返回的窗口保留原来的处理。若应用再次把窗口推到边缘，每次停放最多补移一次。

回归时在隔离桌面用 QQ 音乐 22.22 测试。检查窗口收起后与所有显示器的交集都是零，预览、切回和退出台前调度后回到原位，隐藏到托盘后保持隐藏。旧版在右边界留下 100 像素。上游合并同类修复后，可单独撤下这个补丁再跑回归。

## 最大化浏览器留在背景

`patches/stage-browser-background.patch` 在动画交接和窗口位置变化时复查已收起的 Chromium 窗口。浏览器重新覆盖屏幕时，每次收起最多立即补移一次。切回、分组、任务栏预览和退出仍走原有流程。如系统漏发首次切换通知，下次刷新会核对已收起的前台窗口。

在隔离 Windows 桌面，将 `tests/browserprobe_test.go` 复制到补丁源码的 `stage_mgr_go/internal/parking/`，在 `stage_mgr_go` 运行以下测试。它用临时窗口模拟最大化后再次铺回屏幕，检查预览、补移次数、切回位置和退出恢复。

    go test -tags browserprobe ./internal/parking -run TestMaximizedBrowserReflow -count=1 -v

再用独立 Edge 配置、WinRust 底栏和普通测试窗口交替切换。确认最大化与还原两种状态都能收起，切回保留原大小。可在切换动画结束后将测试浏览器移回原坐标且保持后台，验证缩略图和真实窗口同步。上游修复后可独立移除此补丁重测。

如果 Chromium 补移后再次返回，stage-browser-fallback.patch 会将它最小化，并为原窗口保留预览。验收时确认点左侧卡片能恢复最大化窗口。检查窗口所属进程，避免窗口句柄复用后误操作。

底栏智能隐藏用第七个补丁检测露出的最大化窗口。config/Bar/topbar-hide-delay.txt 默认值为 110 毫秒，安装器仅补缺失文件。升级回归要检查已有延迟、贴底唤回、悬停、移出、最大化与 F11。

## 台前调度的卡片透视

独立补丁 patches/stage-depth.patch 在浏览器修复后应用。卡片按所在行朝列表中间偏转。直接点击预览时，旧窗口提前缩小，新窗口先向中央移动再展开。沿用原有时长、速度设置和减少动态效果选项，系统直接切换焦点时保留原来的淡出。移除此补丁时一起更新 Build.ps1 的树校验。

验收时在隔离桌面依次检查四张卡片、左右两侧的角标、悬停放大、快速反向切换和最大化 Chrome。侧栏自动隐藏时，先将指针移到屏幕边缘，等预览显现再点击。确认连续四次切换都能交替取回焦点，窗口不丢失最大化状态。

## Chrome 配置与本机显示器

Chrome 默认窗口复用已有通用固定入口。有精确应用标识或专用配置快捷方式时优先匹配。头像从 Chrome 在本机生成的图标加载，缺失时保留原图标。验收时同时打开默认配置和另一个配置，再给后者开第二个窗口，合并模式下应保留两枚图标。单独安装的网页应用保留原有标识。切换和退出后检查快捷方式仍然存在。

使用跟随系统的双主题时，右键底栏空白处可以在 Oxid 和悬浮胶囊之间切换。Oxid 的外观设置和上次使用的胶囊配色保存在当前用户目录。

悬浮胶囊沿用自己的布局、阴影和点击区域。底层使用 Oxid 的折射、模糊与缓存，按当前主题选择亮暗。GPU 尚未就绪、渲染失败或液态玻璃关闭时，回到原有半透明效果。右键底栏空白处可单独启停胶囊折射，选择写入当前用户的 Bar/capsule-glass.txt。Oxid 设置中的色调、清晰度与两种底栏共用。验收时检查同一场景下切换前后边界和图标位置一致。

台前调度使用本机 settings.json 的 displays 字段。公共安装包省略显示器编号。更换主屏后按当前布局重选。

## 上游同步

GitHub Actions 每六小时查看两个上游稳定 Release。发现新版时在临时目录重放补丁。能反向校验的已合入补丁可以跳过，其他冲突须人工解决。候选构建只有仓库读取权限，不接触签名密钥，不能发布。CI 的定时任务可能延迟。

升级时检查上游变更并逐项移除已吸收的补丁。把确认过的提交与树哈希写回 Build.ps1，同步更新 workflow 的版本比较和许可证。一个功能优先保留一个补丁，避免在公共补丁里写入个人路径。当前分支保留上游灵动岛，启用个人配置时使用独立的歌词与媒体事件模块。

## 构建

Windows x64、PowerShell 7.3+、Git、Rust stable MSVC、VS C++ Build Tools、Windows SDK、Go 1.27.3、.NET Framework 4.8 和 NSIS 3。Go 工具链按 go.mod 解析版本。mygo 首次构建可能下载 NSIS。

    ./Build.ps1 -CheckOnly
    ./Build.ps1 -Maker 'C:\Program Files (x86)\NSIS\makensis.exe'
    ./Build.ps1 -Latest -CheckOnly

正式构建只使用固定提交，核对 Git 树并执行 Rust 定向测试和 Go 测试。候选构建可加 -Latest。测试包在 dist 中。本地修改 DeskFold 后可通过 Package.ps1 -Bin 指向包含已构建的两个 Rust 程序和台前调度的目录，重新编译 C# 和安装包。

## 发布

1. 更新 VERSION。使用干净目录从固定提交构建。核查依赖许可、二进制中的用户路径、默认联网开关和配置隔离。
2. 试用浅深色、窗口停放与退出恢复、双击、缩放、媒体会话、升级保留设置和卸载。避免同时启动其他接管桌面的程序。
3. 提交审查过的源码，在持有 Windows CNG 发布密钥的电脑执行 ./Release.ps1 -Action Prepare。脚本只创建草稿，保存对应源码、安装包、校验和与签名清单。编辑草稿说明，勿直接点击发布。测试失败请递增版本号。
4. 先行电脑和普通电脑运行同一套程序。仅维护者在 %LOCALAPPDATA%\YoloDesktop 下创建空文件 preview.on，并在标准位置安装和登录 GitHub CLI，使用有权读取草稿的账号。启动时和每 5 分钟检查最近 20 条发布记录中版本最高的 vX.Y.Z 草稿，没有草稿则检查正式版。普通电脑每 30 分钟检查 latest。两端都在确认后下载并验签，不会静默强制升级。
5. 安装后运行 ./Release.ps1 校验草稿、安装版本、源码与签名。验收通过、确认要公开后，才可执行 ./Release.ps1 -Action Promote -ApproveTag vX.Y.Z。脚本推送对应源码并将原草稿转正，不会重新编译或替换资产。工作流本身没有发布权限。维护者仍需人工核对试用效果与草稿说明。
6. 私钥保存在本机 CNG，未放入源码或 CI。重装系统前要完成签名密钥迁移或过渡。首次安装包没有 Windows Authenticode 签名。

## 本地偏好

公开默认值与维护者的日常配置共用一份。defaults.nsh 和 setup.nsi 逐个列出允许打包的文件。构建时 Check-Defaults.ps1 检查清单，准备草稿、验证和转正时还会使用 -CompareInstalled 对照试用机。遇到差异先确认并脱敏，禁止复制整个个人配置目录。截图与用户程序列表需要人工复核。

抽屉分组模板放在 Drawer/preferences.txt，带账号的别名放在仅限本机的 Drawer/preferences.local.txt。同一键以后者为准。设备坐标、歌词目录、缓存、桌面快捷方式、使用历史、窗口停放记录、联网授权及 preview.on 留在各自电脑。安装器只补充缺失文件，保留用户调整。在线歌词须由使用者选择。

## 发布到 Gitee

GitHub 主仓库发布后，将公开 main 和正式版本标签快进同步至 Gitee 的 santangai_0/yolo-desktop。避免推送试用分支、草稿和本地配置。代码同步不包含发行附件。用相同版本标签在 Gitee 创建发行版，上传刚转正的 YOLO-Desktop.exe、update.txt、SHA256SUMS.txt，禁止重新编译。分别运行 ./Install.ps1 -Source GitHub -VerifyOnly 与 ./Install.ps1 -Source Gitee -VerifyOnly，确认输出版本和哈希完全相同。Gitee 提供 releases/download/latest/update.txt，客户端仅在 GitHub 网络异常时回退，仍需通过签名和哈希验证。
