# WorkBuddy 便携版

把官方 WorkBuddy 装进 U 盘或任意 NTFS 非系统盘。程序、登录态、历史会话、工作区和运行环境都随盘走，适合学校机房、还原卡电脑和需要在多台 Windows 设备间切换的使用场景。

本仓库只包含便携启动壳和正式启动器，不包含 WorkBuddy 官方程序本体。

![WorkBuddy 便携控制中心](docs/launcher-preview.png)

## 当前版本

- 正式启动器：`2.2.3.0`
- 原生入口：`WorkBuddy便携版.exe`
- 已验证的便携 WorkBuddy：`5.13.2`
- 运行环境：Windows 10/11 x64
- 文件系统：NTFS

启动器是一个无控制台的原生 Windows 程序，不再依赖快捷方式、PowerShell 启动卡或零散维护 cmd。它会自动定位便携目录、启动 WorkBuddy、识别托盘进程，并在升级时显示真实复制进度。

## 主要功能

- 盘符无关：通过 `.workbuddy\.wb-portable.marker` 定位根目录，U 盘在 `E:`、`F:` 或其他盘符之间变化不需要改配置。
- 自动启动：启动器加载完成后自动拉起 WorkBuddy，状态实时切换为“正在启动”“运行中”。
- 运行控制：运行中按钮悬停显示“结束程序”；结束前只处理当前便携实例，不碰电脑版 WorkBuddy。
- 正式升级：点击“版本升级”立即显示检查状态；运行中会先询问是否结束便携版；确认后显示真实复制百分比、字节量和进度条。
- 更新保护：阻止官方自动更新器在 U 盘上反复下载无法安装的包，升级统一从本机官方版本增量搬运。
- 退出清理：便携版退出后清理本机关联、保护更新缓存，并提示何时可以安全拔盘。
- 独立实例：通过独立数据目录、实例编号和设备身份，与电脑版 WorkBuddy 共存。
- 性能优化：缓存、日志和临时文件按用途分流；首次启动不复制 `app.asar`，不增加额外启动流程。
- 维护中心：原生界面内提供自检、环境修复、版本升级和更新缓存清理。
- 本地优先：不依赖 `gh`、在线启动器或额外下载器。

## 快速开始

### 1. 准备 NTFS 盘

登录态跨机保留依赖 NTFS 目录联接。U 盘如果是 exFAT 或 FAT32，请先备份并格式化为 NTFS。

### 2. 获取项目

把仓库克隆或下载到便携目录，例如：

```text
E:\WorkBuddy
```

目录中必须保留：

```text
WorkBuddy便携版.exe
bin\
程序\versions\
.workbuddy\.wb-portable.marker
```

### 3. 放入官方 WorkBuddy 程序

本机已经安装官方 WorkBuddy 时，可以直接运行搬运脚本：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File bin\upgrade-from-local.ps1 -Root "E:\WorkBuddy" -DryRun
```

确认计划后去掉 `-DryRun` 执行。脚本会扫描本机版本，按数值选择最新版，通过 `robocopy` 增量复制到：

```text
程序\versions\<版本>\
```

也可以把一份完整的官方版本目录手动放入相同位置。必须包含 `WorkBuddy-app.exe` 和 `resources\app.asar`。

### 4. 启动

双击根目录的 `WorkBuddy便携版.exe`。启动器会自动创建本盘的随机设备身份并启动 WorkBuddy，不需要再打开命令行窗口。

## 升级

### 界面升级

1. 在本机电脑版中把官方 WorkBuddy 更新到目标版本。
2. 关闭便携版 WorkBuddy，或直接点击启动器里的“版本升级”并按提示确认结束。
3. 启动器显示升级计划，确认后开始复制。
4. 升级界面实时显示 `正在复制新版本 · NN%` 和进度条；到 100% 后切换为校验与收尾。

### 命令行检查

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File bin\upgrade-from-local.ps1 -Root "E:\WorkBuddy" -DryRun
```

升级属于增量复制，中途拔出 U 盘不会破坏原有可用版本；重新运行可继续补齐。

## 目录结构

```text
WorkBuddy\
├── WorkBuddy便携版.exe          正式启动器
├── bin\                         启动、自检、修复与升级引擎
├── launcher\
│   ├── src\                     C# 启动器源码
│   ├── resources\               界面资源、字体与图标
│   ├── tests\                   自动测试源码
│   ├── build.ps1                构建脚本
│   └── test.ps1                 测试脚本
├── docs\                        界面预览与说明
├── 程序\versions\              官方程序版本，本体不入库
├── .workbuddy\                 配置与便携标记，运行数据不入库
├── AppData\                    Chromium 用户数据，不入库
├── localdata\                  登录态与本机目录联接目标，不入库
├── data\                       临时文件与备份，不入库
├── logs\                       运行日志，不入库
└── workspace\                  工作区产物，不入库
```

## 盘符与设备身份

### 根目录定位

启动器从 EXE 所在目录向上查找 `.workbuddy\.wb-portable.marker`，不依赖盘符。标记内容是固定令牌：

```text
WB-PORTABLE-1
```

它不会保存 `E:\...` 或 `F:\...` 这类绝对路径。

### 设备身份

每块盘第一次运行时在 `.workbuddy\device-id` 生成随机 GUID，并写入 `device-id.machine`。启动引擎会通过环境变量同时固定 WorkBuddy 的 `deviceId` 与 `machineId`，避免换电脑后被识别成新设备。

仓库不包含任何真实设备 ID、登录凭据、会话数据库或 API Key。

### 盘符变化后的路径修复

启动准备脚本会检查运行时联接、数据库与工作区中的旧盘符，并把能安全修复的路径统一到当前根目录。无法安全修复的内容会跳过，不会为了改路径破坏数据。

## 退出与拔盘

1. 先正常关闭 WorkBuddy。
2. 启动器监护进程会在 2 到 3 秒内清理本机关联。
3. 看到可以安全拔出提示后再弹出 U 盘。

不要在 WorkBuddy 运行时直接拔盘。

## 安全边界

- 便携版会把登录态保存在 U 盘。U 盘本身相当于登录密钥，离开身边时建议使用 BitLocker To Go 或 VeraCrypt。
- 不要公开上传 `.workbuddy\device-id`、`device-id.machine`、`portable.conf`、数据库、日志或任何账号令牌。
- 本项目不修改官方 WorkBuddy 的代码签名，也不分发官方程序。
- 自动更新保护只阻止可移动盘上已经确认失效的更新流程，不替代从本机官方版本升级。
- 本机电脑版与便携版使用独立实例配置；结束便携版不会强制结束电脑版。

## 从源码构建

需要 Windows 自带的 .NET Framework 4.x C# 编译器：

```powershell
powershell -ExecutionPolicy Bypass -File .\launcher\build.ps1
```

构建并发布到仓库根目录：

```powershell
powershell -ExecutionPolicy Bypass -File .\launcher\build.ps1 -Publish
```

构建并运行全部自动测试：

```powershell
powershell -ExecutionPolicy Bypass -File .\launcher\build.ps1 -Test
```

当前测试覆盖：

- 运行中按钮悬停文字切换
- 缓存、日志与历史提交目录的性能迁移
- 升级进度条在 0%、37%、100% 时的真实绘制

GitHub Actions 会在 Windows 上重新编译启动器并运行上述测试，在 Linux 上检查 Python 语法。

## 常见问题

### 双击后找不到 WorkBuddy

确认路径是：

```text
程序\versions\<版本>\WorkBuddy-app.exe
```

并且同目录存在 `resources\app.asar`。也可以运行维护中心的“修复环境”。

### 版本升级点击后没有复制

说明本机没有比便携版更高的官方版本，或者空间不足。启动器会在主界面和弹窗中显示检查结果。

### 任务栏出现两个 WorkBuddy

启动器会为便携版使用独立实例身份。请确认使用的是本仓库的正式 `WorkBuddy便携版.exe`，而不是旧的 PowerShell 启动卡。

### 换到机房后盘符变了

不需要改配置。双击任意位置的 `WorkBuddy便携版.exe`，它会通过标记文件定位根目录并修复运行时路径。

## 授权

本仓库的启动器源码、脚本和文档使用 MIT License，见 [LICENSE](LICENSE)。

WorkBuddy 官方程序、名称和商标归其权利人所有，不在本仓库分发。
