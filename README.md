# NemesIIS Checker

检查本机是否已安装 [CVE-2026-142748](https://msrc.microsoft.com/update-guide/vulnerability/CVE-2026-142748)（NemesIIS）对应的 .NET Framework 安全更新。该更新由微软于 2026-12-08 发布。补丁检查只读取本机信息，不修改系统。启动后会访问 GitHub Releases，查看是否有新版本。

[English](#english) · [下载 v1.1](https://github.com/zeallag/NemesIISChecker/releases/tag/v1.1)

## 它会看什么

- 当前 Windows 版本，并据此选择微软公开说明中的对应更新。
- 是否安装了 IIS，网站服务是否在运行，ASP.NET 是否启用。
- 是否安装了受影响的 .NET Framework（3.5，以及 4.6.2–4.8.1），以及已安装的更高版本 .NET。更高版本的 .NET 不受此漏洞影响。
- 对应 `System.Web.dll` 是否达到修复版本。已安装的更新记录只作为辅助依据。
- 尚未安装补丁时，列出该系统的相关更新，每一项可以单独下载。Windows Server 2016 与 Windows 10 1607 上，KB5143581 取代 KB5134786；.NET 4.8 仍对应 KB5137295。

判断结果：

| 结果 | 含义 |
| --- | --- |
| 安全 | 已安装对应更新，或本机没有受影响的 .NET Framework（后一种会写明不适用） |
| 危险 | 未安装对应更新，且没有部署 IIS |
| 高危 | 未安装对应更新，同时安装了 IIS 和受影响的 .NET Framework |

没有收录在 2026-12-08 更新说明中的系统仍可运行检查。若同时装有 IIS 和受影响的 .NET Framework，结果为高危，并提示通过 Windows 更新升级系统。

安装更新后需要重启，IIS 才会加载新文件。只回收应用程序池不够。

## 痕迹检查

程序还会查看本机是否留有需要留意的痕迹，包括 IIS 工作进程的子进程、Microsoft Defender 的相关检测、近期的 ASP.NET 临时编译文件，以及 IIS 日志中的异常请求路径。

没有发现痕迹，不能说明这台计算机从未被攻击。仅有临时编译文件或编译器进程，也不能说明已经被入侵。读取 Windows 安全日志需要管理员权限；普通运行时，这一项会标为未能完成。

## 使用

需要已安装 .NET Framework 4.6 或更高版本。支持 Windows 7 SP1 到 Windows 11，以及 Windows Server 2016 到 Windows Server 2025，含 32 位、64 位和 ARM64。

1. 从 [Releases](https://github.com/zeallag/NemesIISChecker/releases/tag/v1.1) 下载 `NemesIISChecker-v1.1.zip` 并解压。
2. 运行 `NemesIISChecker.exe`。界面语言跟随操作系统：简体中文、繁体中文，其他语言使用英文。有新版本时，窗口右上角会出现黄色的「更新到 v…」，点击后从 GitHub 下载新的 zip。
3. 需要时可以使用这些按钮：
   - **重新检查**
   - **下载补丁**：打开微软更新目录中对应的搜索页，请按本机架构选择安装包。
   - **安装补丁**：选择已下载的 `.msu` 或 `.exe`，由 Windows 安装程序继续。程序不会静默安装。
   - **更新操作系统**
   - **以管理员重新检查**：仅在有检查项未能完成、且当前不是管理员时出现。

命令行：

```text
NemesIISChecker.exe --check
NemesIISChecker.exe --check --lang en-US
NemesIISChecker.exe --self-test
```

`--check` 会在程序目录写入 `check-report.txt`。`--lang` 只用于指定界面语言。不带参数启动时，语言跟随系统。

## 从源码生成

用 Visual Studio 2022 或 MSBuild 打开 `NemesIISChecker.sln`，生成 **Release**。目标框架是 .NET Framework 4.6。

```text
MSBuild NemesIISChecker.sln /p:Configuration=Release
```

输出文件在 `src/NemesIISChecker/bin/Release/NemesIISChecker.exe`。

## 依据

- [CVE-2026-142748](https://msrc.microsoft.com/update-guide/vulnerability/CVE-2026-142748)
- [.NET Framework 2026 年 12 月 8 日累积更新](https://learn.microsoft.com/en-us/dotnet/framework/release-notes/2026/12-08-december-cumulative-update)
- [微软对相关 IIS 漏洞的排查说明](https://www.microsoft.com/en-us/security/blog/2026/12/11/critical-asp-net-iis-vulnerabilities-exploitation-mitigation-microsoft-defender-guidance/)

---

## English

NemesIIS Checker looks at the local computer and reports whether the .NET Framework security update for [CVE-2026-142748](https://msrc.microsoft.com/update-guide/vulnerability/CVE-2026-142748) (NemesIIS) is installed. Microsoft published that update on December 8, 2026. The patch check only reads the local machine and does not change the system. On startup it asks GitHub Releases whether a newer version exists.

[中文](#nemesiis-checker) · [Download v1.1](https://github.com/zeallag/NemesIISChecker/releases/tag/v1.1)

### What it checks

- The running Windows version, then the matching update from Microsoft's published guidance.
- Whether IIS is installed, whether the web service is running, and whether ASP.NET is enabled.
- Whether an affected .NET Framework release is installed (3.5 and 4.6.2–4.8.1), and which newer .NET releases are present. Newer .NET releases are not affected.
- Whether `System.Web.dll` has reached the fixed file version. An installed-update record is supporting evidence only.
- When a patch is missing, the related updates for that Windows version are listed, and each one can be downloaded on its own. On Windows Server 2016 and Windows 10 1607, KB5143581 replaces KB5134786. .NET 4.8 still uses KB5137295.

| Result | Meaning |
| --- | --- |
| Safe | The matching update is installed, or the affected .NET Framework is not installed. The second case is described as not applicable. |
| Warning | The matching update is missing and IIS is not installed. |
| Critical | The matching update is missing, and both IIS and an affected .NET Framework are installed. |

Windows versions that are not listed in the December 8, 2026 update guidance can still be checked. If IIS and an affected .NET Framework are both installed, the result is Critical and the program points to Windows Update.

Restart after installing the update so IIS loads the new files. Recycling an application pool is not enough.

### Trace check

The program also looks for local traces worth review: child processes of the IIS worker, related Microsoft Defender detections, recent temporary ASP.NET compilation files, and anomalous request paths in the IIS logs.

Finding no trace does not prove the computer was never attacked. A temporary compilation file or a compiler process alone does not prove a compromise. Reading the Windows Security log requires an administrator. Without that, the check is reported as incomplete.

### Use

.NET Framework 4.6 or later must already be installed. The program runs on Windows 7 SP1 through Windows 11 and on Windows Server 2016 through Windows Server 2025, including 32-bit, 64-bit, and ARM64.

1. Download `NemesIISChecker-v1.1.zip` from [Releases](https://github.com/zeallag/NemesIISChecker/releases/tag/v1.1) and extract it.
2. Run `NemesIISChecker.exe`. The language follows the operating system: Simplified Chinese, Traditional Chinese, or English for every other language. When a newer release exists, a yellow “Update to v…” button appears at the top right and downloads the new zip from GitHub.
3. The window can:
   - **Recheck**
   - **Download the patch**, which opens the matching search page in the Microsoft Update Catalog. Choose the package for this computer's architecture.
   - **Install the patch** by selecting a downloaded `.msu` or `.exe`. Windows setup continues from there. The program does not install it silently.
   - **Update Windows**
   - **Recheck as administrator**, shown only when a check could not finish and the program is not already elevated.

Command line:

```text
NemesIISChecker.exe --check
NemesIISChecker.exe --check --lang en-US
NemesIISChecker.exe --self-test
```

`--check` writes `check-report.txt` next to the program. `--lang` only selects the interface language. With no arguments, the language follows the operating system.

### Build

Open `NemesIISChecker.sln` in Visual Studio 2022 or MSBuild and build **Release**. The project targets .NET Framework 4.6.

```text
MSBuild NemesIISChecker.sln /p:Configuration=Release
```

The program is written to `src/NemesIISChecker/bin/Release/NemesIISChecker.exe`.

### Sources

- [CVE-2026-142748](https://msrc.microsoft.com/update-guide/vulnerability/CVE-2026-142748)
- [December 8, 2026 .NET Framework cumulative update](https://learn.microsoft.com/en-us/dotnet/framework/release-notes/2026/12-08-december-cumulative-update)
- [Microsoft guidance on the related IIS vulnerabilities](https://www.microsoft.com/en-us/security/blog/2026/12/11/critical-asp-net-iis-vulnerabilities-exploitation-mitigation-microsoft-defender-guidance/)
