<p align="center"><img src="assets/icons/Jade39.png" width="100" alt="Jade39"></p>

<h1 align="center">Jade39 · ‘39的待办</h1>

<p align="center">把今天要做的事留在 Windows 桌面上。无需账号，清单保存在本机。</p>

<p align="center"><a href="https://github.com/Ori-39/Jade39/releases/latest">下载 Windows 11 x64 版</a> · <a href="README.en.md">English</a> · <a href="CHANGELOG.md">更新记录</a></p>

<p align="center">
<img src="assets/screenshots/tasks.png" width="42%" alt="待完成和已完成清单">
<img src="assets/screenshots/calendar.png" width="42%" alt="选择截止日期">
</p>

## 开始使用

1. 从 [Releases](https://github.com/Ori-39/Jade39/releases/latest) 下载 `Jade39-v1.0.0-win-x64.zip`，解压到一个固定的文件夹。
2. 双击 `Jade39.exe`。请保留旁边的三个 DLL。程序未签名，首次运行时 Windows 可能提示未知发布者。
3. 在底部输入任务并按回车。点任务名可编辑或删除，点日期可打开日历。选好日期后点「保存」。

运行环境为 Windows 11 x64、.NET Framework 4.8 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。界面为简体中文。若启动后找不到窗口，右击托盘图标，选择「恢复默认位置和大小」。

## 日常操作

| 想做什么 | 怎么操作 |
| --- | --- |
| 规划顺序 | 在同一组内上下拖动任务。星标用于标记重点，不改变排序。 |
| 保留完成记录 | 勾选后移入「已完成」并记录时间。跨天保留，取消勾选可放回待完成组。 |
| 调整窗口 | 拖动标题移动，拖右下角缩放。在设置中调整透明度或开启登录自启。 |
| 切换层级 | 「置顶」让清单留在其他窗口上方。「桌面」模式在切换到其他应用后退到后方。 |
| 暂时收起 | 右击托盘图标选择隐藏，双击图标恢复。退出也在托盘菜单中。 |

[查看日历操作动图](assets/screenshots/demo.gif)

## 数据和备份

按 `Win + R`，输入 `%LOCALAPPDATA%\Jade39`。退出程序后复制 `tasks.json` 即可备份清单。恢复时先另存现有清单，再替换该文件。窗口位置保存在 `window.txt`，同名的 `.bak` 文件保存上一版。清单为明文，不做云同步。截止日期用于标注，不会弹出提醒。

## 从源码构建

在 Windows 11 x64 的 64 位 PowerShell 中，从仓库根目录运行：

```powershell
.\scripts\build.ps1
```

脚本下载固定版本的 WebView2 SDK，校验 SHA-256，调用系统 .NET Framework 编译器并将界面嵌入程序。运行文件在 `dist/Jade39/`，分发压缩包在 `dist/`。构建无需本人电脑上的其他应用。修改图标源文件后可先运行 `scripts/icons.ps1`。

## 许可

项目代码使用 [MIT 许可证](LICENSE)。压缩包内的 Microsoft WebView2 组件适用随包附带的许可和声明。
