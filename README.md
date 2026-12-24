<p align="center"><img src="assets/icons/Jade39.png" width="100" alt="Jade39"></p>

<h1 align="center">Jade39 · ‘39的待办</h1>

<p align="center">把今天要做的事留在 Windows 桌面上。无需账号，清单保存在本机。</p>

<p align="center"><a href="https://github.com/Ori-39/Jade39/releases/latest">下载 Windows 11 x64 版</a> · <a href="README.en.md">English</a> · <a href="CHANGELOG.md">更新记录</a></p>

<p align="center">
<img src="assets/screenshots/tasks.png" width="42%" alt="星标筛选与完成时间">
<img src="assets/screenshots/quick.png" width="42%" alt="识别星标和日期">
</p>

## 开始使用

1. 从 [Releases](https://github.com/Ori-39/Jade39/releases/latest) 下载 `Jade39-v1.1.0-win-x64.zip`，解压到一个固定的文件夹。
2. 双击 `Jade39.exe`。请保留旁边的三个 DLL。程序未签名，首次运行时 Windows 可能提示未知发布者。
3. 在底部输入任务并按回车。点任务名可编辑或删除，点日期可打开日历。选好日期后点「保存」。

运行环境为 Windows 11 x64、.NET Framework 4.8 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。界面为简体中文。若启动后找不到窗口，双击托盘图标唤回待办。

从旧版升级时，先从托盘退出程序，再将新版完整解压到原目录。清单和设置保存在程序目录之外，建议升级前备份。

## 快速添加

在添加框输入 `！明天完成 PCB 设计`，下方会出现「明天」和「重要」两个标签。按回车后，任务名为「完成 PCB 设计」，截止日期为明天，并带有星标。点标签上的 × 可取消对应识别，保留原文。

日期放在标题开头，例如 `下周三参加考试`、`1月15日提交作业`。没有写年份时采用下一次到来的日期。星标可用半角 `!` 或全角 `！`。所有识别都在本机完成。

## 日常操作

| 想做什么 | 怎么操作 |
| --- | --- |
| 排序与筛选 | 组内拖动排序。点分组右侧的星星筛选重要事项，筛选时只调整可见任务的顺序。 |
| 折叠分组 | 点「待完成」或「已完成」标题，两组会分别记住展开状态。悬停在截断的标题上可查看全文。 |
| 查看历史 | 已完成任务次日归档。点「已完成」右侧的时钟按日期查看、恢复或删除。进度条只统计待完成与今日已完成任务。 |
| 撤销删除 | 删除后 5 秒内点「撤销」，或在列表中按 `Ctrl + Z`。本次运行最多保留 20 次删除记录。 |
| 调整窗口 | 拖动标题移动，拖右下角缩放。设置中可切换壁纸自动配色、调节背景透明度或开启登录自启。 |
| 切换层级 | 「置顶」让清单留在其他窗口上方。「桌面」模式在切换到其他应用后退到后方。 |
| 暂时收起 | 右击托盘图标选择「隐藏」或「显示」。双击可唤回待办，选择「退出」可关闭程序。 |

[查看日历截图](assets/screenshots/calendar.png) · [查看日历操作动图](assets/screenshots/demo.gif)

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
