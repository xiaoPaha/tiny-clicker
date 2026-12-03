# 轻点 · TinyClicker

一个给 Windows 用的轻量鼠标连点器：原生 C# / WinForms 编写，编译后只有一个约 **53 KB** 的 exe。不需要 Python、Node.js、AutoHotkey，也不需要安装器。当前版本 **1.2.1**。

![轻点界面](docs/preview.png)

> 连点中的状态：[查看运行截图](docs/preview-running.png)

## 先看这一点：连点发生在鼠标当前位置

轻点不是“点击当前激活的窗口”，而是**在鼠标指针所在的位置**连续点击。

- 正确的用法：先把鼠标放到目标窗口/目标位置，再按 `F6`。
- 如果点界面上的「开始」按钮，请在启动延迟内把鼠标移出轻点窗口。
- 从 v1.1 开始，如果延迟结束、即将开始点击时鼠标还停在轻点窗口内，程序会自动停下并弹窗提示，避免出现“只能点自己”的情况。
- 程序也会在开始前检查目标窗口的权限；如果目标以管理员身份运行，会提示需要以管理员身份运行轻点。

## 功能

- 支持鼠标左键、右键、中键连点。
- 点击间隔 1 毫秒 ～ 10 分钟。
- 启动延迟 0 ～ 10 秒，留出把鼠标移到目标位置的时间。
- 点击次数 0 ～ 10 亿次；填 `0` 表示一直点到手动停止。
- 全局热键默认 `F6` 开始 / 停止、`F7` 强制停止；可以在界面右下角「更改热键」中换成其他组合。
- 使用 `MOD_NOREPEAT` 注册热键，按住热键不会来回连续触发。
- 开启「随机间隔」后，每次点击间隔在设定值的 **±20%** 内随机波动。
- 开始前检查鼠标位置；鼠标还在轻点窗口内时拒绝误点。
- 开始前检查目标权限；目标为管理员程序时提示提权。
- 单实例运行，避免同时开两个连点器。
- 关闭窗口会立即停止点击，不会在后台继续。
- 自动记住上次设置，保存在 `%APPDATA%\TinyClicker\settings.ini`。
- 纯本地运行：不联网、不截屏、没有遥测。
- 适配 Windows 系统缩放（125%、150% 等）。

## 轻量化

- 可执行文件约 **53 KB**，比 v1.2 的约 67 KB 减少约 21%。
- 只依赖 Windows 自带的 .NET Framework，不携带运行时、安装器或第三方 DLL。
- 图标只保留 16 / 32 / 48 三种必要尺寸，去掉了占用空间最多的大图标。
- 空闲时停止 UI 刷新计时器，只在连点或倒计时期间刷新状态。
- 没有使用 UPX 之类的压缩壳，避免增加杀毒误报、启动解压开销和调试困难。

WinForms 启动后仍需加载系统的 .NET 运行时，任务管理器里会看到几十 MB 的工作集；这是运行时本身的成本，不是 exe 文件大小。如果要求个位数 MB 的常驻内存，需要改用原生 Win32/C++ 重写，而不是继续压 exe。

## 运行

要求：Windows 10 / 11，系统自带的 .NET Framework 4.8。

直接双击：

```text
dist\TinyClicker.exe
```

如果 `dist` 文件夹被删除了，双击 `build.bat` 重新生成即可，不需要安装 Visual Studio。

程序没有数字签名。如果 Windows SmartScreen 提示“未知发布者”，这是未签名小工具的常见情况；请先阅读源码、确认来源后再决定是否运行。模拟鼠标输入类工具也可能被安全软件启发式误报；请从源码自行构建并核对文件，不要为了运行它而关闭杀毒软件。

## 设置文件

默认保存到：

```text
%APPDATA%\TinyClicker\settings.ini
```

如果想把设置放在 exe 旁边（便携模式），可以在启动前设置环境变量：

```bat
set TINYCLICKER_SETTINGS=%CD%\settings.ini
TinyClicker.exe
```

PowerShell：

```powershell
$env:TINYCLICKER_SETTINGS = "$PWD\settings.ini"
.\TinyClicker.exe
```

环境变量指定的路径必须可写。`.gitignore` 已忽略 `settings.ini`，不要把它上传到仓库。

## 使用

1. 打开 `TinyClicker.exe`。
2. 设置点击间隔、鼠标按键、启动延迟和点击次数。
3. **先把鼠标移动到需要点击的目标位置**。
4. 按 `F6` 开始。
5. 需要停止时按 `F7`，或点击红色的「停止连点（F6）」。

如果一定要点界面上的「开始连点」按钮：

1. 设置 2 秒以上的启动延迟。
2. 点击开始按钮后，**立刻把鼠标移到目标窗口**。
3. 延迟结束时，程序会检查鼠标位置和目标的权限；不满足条件会停下并提示，不会盲目点击。

常见问题：

| 现象 | 原因 / 处理 |
| --- | --- |
| 只有轻点窗口自己有反应 | 鼠标还停在轻点窗口上。把鼠标移到目标窗口再按开始热键；鼠标在轻点窗口内会被拦截并提示。 |
| 弹出“目标窗口以管理员身份运行” | 右键 `TinyClicker.exe` → **以管理员身份运行**，再试。不需要管理员权限时不要提权。 |
| 点击数字在涨，但目标程序没反应 | 目标程序屏蔽了模拟输入。部分游戏、反作弊程序、受保护窗口会这样做，轻点无法绕过；也不要在违反规则的地方使用。 |
| 状态显示“已中断” | 看弹出的提示：通常是鼠标在轻点窗口内、目标权限更高，或 Windows 拒绝了模拟点击。 |
| 开始 / 停止热键没反应 | 热键被其他程序占用，界面会红字提示；使用界面按钮，或重启冲突程序后再打开轻点。 |
| 间隔很小但速度上不去 | 目标程序处理能力、系统计时精度和程序自身限速都会影响。间隔建议 ≥ 20 ms。 |

补充说明：

- **推荐用默认的 F6 启动。** 这样启动时鼠标和焦点仍在目标窗口上，不需要抢时间移动鼠标。
- 如果目标程序是以管理员身份运行的，Windows 会拦截普通权限程序发送的模拟点击。这种情况下需要右键以管理员身份运行轻点；不需要管理员权限时不要提权。
- 间隔过短（例如 1 ms）时，部分程序会主动合并或忽略点击，这是目标程序的行为。
- 部分游戏、反作弊程序或受保护窗口会屏蔽模拟输入，这不是连点器本身能绕过的。

## 更改热键

点击窗口右下角的 **更改热键**：

![快捷键设置](docs/hotkey-dialog.png)

1. 点击「开始 / 停止热键」或「强制停止热键」输入框。
2. 直接按下新的组合键。
3. 点击「保存」。

规则：

- 支持 `Ctrl`、`Alt`、`Shift` 组合。
- 单个按键只支持 `F1` ～ `F24`，例如 `F8`、`F9`。
- 字母和数字必须搭配 `Ctrl` 或 `Alt`，避免拦截正常打字。
- 两个热键不能相同。
- 新热键被其他程序占用时，程序会自动恢复原来的热键并提示。
- 修改热键会立即生效，同时写入设置文件。

## 随机间隔

勾选主界面右下角的 **随机间隔** 后，每次点击的等待时间会在设定间隔的 **80% ～ 120%** 之间变化。

- 例如间隔设为 100 ms，实际间隔会在 80 ～ 120 ms 之间随机。
- 最小不会低于 1 ms。
- 它只是让点击节奏不那么机械，**不能保证绕过任何检测程序、反作弊或行为分析**；也不要在违反软件规则或游戏规则的场景使用。

## 构建

双击：

```text
build.bat
```

脚本会自动寻找 Windows 自带的 .NET Framework 编译器，把 `src\*.cs` 编译成：

```text
dist\TinyClicker.exe
```

构建过程不需要 NuGet、联网或管理员权限。

如果修改了图标生成脚本，可重新生成 `assets\app.ico`：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\make-icon.ps1
```

## 测试

```bat
tests\run-tests.bat
```

会运行设置读写、参数校验、引擎完成 / 停止 / 失败 / 延迟、点击前目标检查、随机间隔和热键规则等测试。

测试结果（本机验证）：

```text
PASS  settings round-trip
PASS  settings validation
PASS  engine completes fixed count
PASS  engine stops promptly
PASS  engine reports input failure
PASS  engine waits for start delay
PASS  engine preflight stops before clicking
PASS  target guard rejects own window
PASS  random interval stays in range
PASS  hotkey rules and display
```

另外用独立的测试目标窗口做过端到端验证：真实按下 F6 后，目标窗口收到连续点击；按 F7 后停止；直接关闭连点器窗口也会立刻停止。v1.1 起还验证了鼠标停留在轻点窗口上时会阻止启动并弹出提示。v1.2 还实际验证了自定义 `Ctrl+F8` 启动、`Ctrl+F9` 停止，以及开启随机间隔后的连点。

## 项目结构

```text
tiny-clicker/
├─ src/
│  ├─ Program.cs          程序入口、单实例
│  ├─ MainForm.cs         主界面与交互
│  ├─ ClickEngine.cs      后台连点线程
│  ├─ NativeMethods.cs    SendInput / 热键等 Win32 调用
│  ├─ TargetInspector.cs  点击前检查鼠标位置与目标权限
│  ├─ HotkeyGesture.cs    热键组合的表示、校验和显示
│  ├─ HotkeySettingsForm.cs 热键录制对话框
│  ├─ AppSettings.cs      settings.ini 读写
│  ├─ Theme.cs            颜色、字体、DPI 缩放
│  ├─ UiControls.cs       圆角按钮、标题栏、状态卡片
│  └─ AssemblyInfo.cs     版本信息
├─ assets/
│  ├─ app.manifest        Windows 清单（普通权限、系统 DPI）
│  └─ app.ico             应用图标
├─ docs/                  README 截图
├─ scripts/
│  └─ make-icon.ps1       图标生成脚本
├─ tests/
│  ├─ SelfTest.cs
│  └─ run-tests.bat
├─ build.bat
├─ GITHUB_PRIVATE_REPO.md  GitHub 私人仓库上传教程
├─ .gitignore
└─ README.md
```

## 实现说明

- 点击由 `SendInput` 注入，按下和抬起成对发送。
- 点击线程是后台线程，UI 只读取线程安全的状态；关闭窗口会先停止并等待线程退出。
- 启动延迟结束时先做一次目标检查：鼠标若仍在轻点窗口上，或目标进程权限高于本程序，则直接中止并显示原因。
- 使用 `RegisterHotKey` + `MOD_NOREPEAT` 注册自定义热键，组合键通过录制对话框设置。
- 「随机间隔」按 80% ～ 120% 的比例调整每次等待时间，最小 1 ms。
- 运行期间临时请求 1 ms 系统计时精度，结束后恢复。
- 界面在 96 DPI 基准尺寸上自行按系统缩放布局，避免 .NET Framework 代码创建窗体时 DPI 自动缩放不稳定的问题。
- 设置写入 `%APPDATA%\TinyClicker\settings.ini`，不写入程序目录，便于把 exe 放在任意位置。

## 上传到 GitHub

详细步骤见 [GITHUB_PRIVATE_REPO.md](GITHUB_PRIVATE_REPO.md)。仓库应选择 **Private**；推荐只上传源码、文档和脚本，不上传 `dist\` 构建产物。

## 说明

请只在你有权操作的软件和场景中使用。不要用它绕过游戏规则、刷量或干扰他人。仓库暂未附带开源许可证，默认保留所有权利；如果要公开分享，建议自行补充许可证（例如 MIT）。
