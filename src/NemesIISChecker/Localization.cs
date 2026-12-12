using System.Collections.Generic;
using System.Globalization;

namespace NemesIISChecker
{
    internal static class L
    {
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Hans = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Hant = new Dictionary<string, string>();

        static L()
        {
            Add("AppTitle", "NemesIIS patch check — CVE-2026-142748", "NemesIIS 补丁检查 — CVE-2026-142748", "NemesIIS 補丁檢查 — CVE-2026-142748");
            Add("HeaderTitle", "NemesIIS patch check", "NemesIIS 补丁检查", "NemesIIS 補丁檢查");
            Add("HeaderSubtitle", "CVE-2026-142748 · CVSS 9.8 · CISA KEV · December 8, 2026", "CVE-2026-142748 · CVSS 9.8 · CISA KEV · 2026-12-08", "CVE-2026-142748 · CVSS 9.8 · CISA KEV · 2026-12-08");
            Add("AppUpdateChecking", "Checking for updates…", "正在检查更新…", "正在檢查更新…");
            Add("AppUpdateCurrent", "Up to date", "已是最新版本", "已是最新版本");
            Add("AppUpdateReady", "Update to {0}", "更新到 {0}", "更新到 {0}");
            Add("AppUpdateFailed", "Could not check for updates", "无法检查更新", "無法檢查更新");
            Add("AppUpdateSaveTitle", "Download the new version", "下载新版本", "下載新版本");
            Add("AppUpdateDownloading", "Downloading…", "正在下载…", "正在下載…");
            Add("AppUpdateDownloadingStatus", "Downloading {0} from GitHub…", "正在从 GitHub 下载 {0}…", "正在從 GitHub 下載 {0}…");
            Add("AppUpdateSaved", "Saved the new version to {0}", "新版本已下载到 {0}", "新版本已下載到 {0}");
            Add("AppUpdateDownloadFailed", "The download failed: {0}", "下载失败：{0}", "下載失敗：{0}");
            Add("CheckingTitle", "Checking", "正在检查", "正在檢查");
            Add("CheckingSummary", "Reading the operating system, IIS, .NET Framework, installed updates, and local traces.", "正在读取操作系统、IIS、.NET Framework、已安装更新和本机痕迹。", "正在讀取作業系統、IIS、.NET Framework、已安裝更新和本機痕跡。");
            Add("RiskSafe", "Safe", "安全", "安全");
            Add("RiskWarning", "Warning", "危险", "危險");
            Add("RiskCritical", "Critical", "高危", "高危");
            Add("CardOs", "Operating system", "操作系统", "作業系統");
            Add("CardIis", "IIS", "IIS", "IIS");
            Add("CardDotNet", ".NET", ".NET", ".NET");
            Add("CardPatch", "Patch", "补丁", "補丁");
            Add("DetailTitle", "Details", "检查详情", "檢查詳情");
            Add("BtnRecheck", "Check again", "重新检查", "重新檢查");
            Add("BtnDownload", "Download patch", "下载补丁", "下載補丁");
            Add("BtnDownloadOne", "Download", "下载", "下載");
            Add("PatchReplaces", "Replaces {0}. Install this package.", "取代 {0}，应安装此包", "取代 {0}，應安裝此套件");
            Add("PatchReplaced", "Replaced by {0}.", "已被 {0} 取代", "已被 {0} 取代");
            Add("PatchMaybe", "May apply, depending on the installed .NET Framework.", "是否需要取决于已安装的 .NET Framework", "是否需要取決於已安裝的 .NET Framework");
            Add("BtnInstall", "Install patch", "安装补丁", "安裝補丁");
            Add("BtnUpdate", "Update Windows", "更新操作系统", "更新作業系統");
            Add("BtnElevate", "Recheck as administrator", "以管理员重新检查", "以系統管理員重新檢查");
            Add("StatusChecking", "Checking…", "正在检查…", "正在檢查…");
            Add("StatusReady", "Last check: {0}", "上次检查：{0}", "上次檢查：{0}");
            Add("StatusDownload", "Opened the Microsoft Update Catalog for {0}. Download the {1} package.", "已打开微软更新目录：{0}。请下载 {1} 安装包。", "已開啟 Microsoft Update Catalog：{0}。請下載 {1} 安裝套件。");
            Add("StatusUpdate", "Opened Windows Update.", "已打开 Windows 更新。", "已開啟 Windows Update。");
            Add("StatusInstall", "The installer was started. Restart the computer, then check again.", "已启动安装程序。请重启后再检查。", "已啟動安裝程式。請重新啟動後再檢查。");
            Add("StatusElevateFailed", "Administrator approval was not granted.", "未获得管理员权限。", "未取得系統管理員權限。");
            Add("IisNone", "Not installed", "未安装", "未安裝");
            Add("IisYes", "Installed ({0})", "已安装（{0}）", "已安裝（{0}）");
            Add("IisRunning", "Web service is running", "网站服务正在运行", "網站服務正在執行");
            Add("IisStopped", "Web service is stopped", "网站服务已停止", "網站服務已停止");
            Add("IisServiceMissing", "Web service is not installed", "未安装网站服务", "未安裝網站服務");
            Add("IisServiceUnknown", "Web service status is unknown", "无法确认网站服务状态", "無法確認網站服務狀態");
            Add("AspNetYes", "ASP.NET is enabled", "ASP.NET 已启用", "ASP.NET 已啟用");
            Add("AspNetNo", "ASP.NET was not detected", "未检测到 ASP.NET 组件", "未偵測到 ASP.NET 元件");
            Add("AspNetUnknown", "ASP.NET status is unknown", "无法确认 ASP.NET 组件", "無法確認 ASP.NET 元件");
            Add("DotNetNone", "Affected .NET Framework is not installed", "未安装受影响的 .NET Framework", "未安裝受影響的 .NET Framework");
            Add("DotNetModernNone", ".NET 5 or later is not installed", "未安装 .NET 5 及以上版本", "未安裝 .NET 5 及以上版本");
            Add("DotNetModernSome", ".NET {0} (not affected)", ".NET {0}（不受此漏洞影响）", ".NET {0}（不受此漏洞影響）");
            Add("PatchNoneNeeded", "No matching update applies", "没有需要安装的对应更新", "沒有需要安裝的對應更新");
            Add("PatchOk", "{0} is installed", "已安装 {0}", "已安裝 {0}");
            Add("PatchMissing", "Missing {0}", "缺少 {0}", "缺少 {0}");
            Add("PatchAmbiguous", "More than one update could apply", "可能对应多个更新", "可能對應多個更新");
            Add("PatchUncovered", "No published update for this .NET version", "该 .NET 版本没有公布的更新", "此 .NET 版本沒有公布的更新");
            Add("FileOk", "System.Web.dll meets the fixed build", "System.Web.dll 已达到修复版本", "System.Web.dll 已達到修復版本");
            Add("FileLow", "System.Web.dll is older than the fixed build", "System.Web.dll 低于修复版本", "System.Web.dll 低於修復版本");
            Add("FileMissing", "System.Web.dll was not found", "未找到 System.Web.dll", "找不到 System.Web.dll");
            Add("KbYes", "Update record found", "已找到更新记录", "已找到更新記錄");
            Add("KbNo", "Update record not found", "未找到更新记录", "找不到更新記錄");
            Add("RebootYes", "A restart is pending", "系统正在等待重启", "系統正在等待重新啟動");
            Add("RebootNo", "No pending restart was detected", "未检测到待重启项", "未偵測到待重新啟動項目");
            Add("OsClient", "Client", "客户端", "用戶端");
            Add("OsServer", "Server", "服务器", "伺服器");
            Add("SummaryPatched", "The .NET Framework security update for this version of Windows is installed.", "已安装适用于本机 Windows 版本的 .NET Framework 安全更新。", "已安裝適用於本機 Windows 版本的 .NET Framework 安全性更新。");
            Add("SummaryPatchedReboot", "The update is installed. Restart the computer so IIS loads the new files.", "更新已安装。请重启计算机，让 IIS 加载新文件。", "更新已安裝。請重新啟動電腦，讓 IIS 載入新檔案。");
            Add("SummaryNoIis", "The update is not installed, and IIS is not deployed.", "未安装对应补丁，且未部署 IIS。", "未安裝對應補丁，且未部署 IIS。");
            Add("SummaryExposed", "The update is not installed, and both IIS and an affected .NET Framework are installed.", "未安装对应补丁，且已安装 IIS 与受影响的 .NET Framework。", "未安裝對應補丁，且已安裝 IIS 與受影響的 .NET Framework。");
            Add("SummaryNa", "An affected .NET Framework (3.5, 4.6.2 through 4.8.1) is not installed. This vulnerability does not apply. .NET 5 and later are not affected.", "未安装受影响的 .NET Framework（3.5、4.6.2 至 4.8.1），此漏洞不适用。.NET 5 及更高版本不受影响。", "未安裝受影響的 .NET Framework（3.5、4.6.2 至 4.8.1），此漏洞不適用。.NET 5 及更高版本不受影響。");
            Add("SummaryOldNoIis", "This Windows version is outside the December 8, 2026 update list, and IIS is not deployed. Upgrade Windows.", "当前 Windows 版本不在 2026-12-08 的更新列表中，且未部署 IIS。请升级操作系统。", "目前的 Windows 版本不在 2026-12-08 的更新清單中，且未部署 IIS。請升級作業系統。");
            Add("SummaryOldExposed", "This Windows version has no published update for this vulnerability, and both IIS and an affected .NET Framework are installed. Upgrade Windows.", "当前 Windows 版本没有该漏洞的官方补丁，且已安装 IIS 与受影响的 .NET Framework。请升级操作系统。", "目前的 Windows 版本沒有此漏洞的官方補丁，且已安裝 IIS 與受影響的 .NET Framework。請升級作業系統。");
            Add("SummaryIncomplete", "The system information could not be read completely, so the computer cannot be treated as patched.", "系统信息读取不完整，不能判定为已安装补丁。", "系統資訊讀取不完整，不能判定為已安裝補丁。");
            Add("SummaryAmbiguous", ".NET Framework 3.5 is installed, but the matching 4.x update could not be chosen automatically.", "已安装 .NET Framework 3.5，但无法自动确定对应的 4.x 更新。", "已安裝 .NET Framework 3.5，但無法自動決定對應的 4.x 更新。");
            Add("SummaryMissingKb", " Missing {0}.", " 缺少 {0}。", " 缺少 {0}。");
            Add("RuleText", "Safe means the matching update is installed. Warning means it is missing and IIS is not deployed. Critical means it is missing while IIS and an affected .NET Framework are both installed.", "安全表示已安装对应补丁。危险表示未安装补丁且未部署 IIS。高危表示未安装补丁，同时安装了 IIS 和受影响的 .NET Framework。", "安全表示已安裝對應補丁。危險表示未安裝補丁且未部署 IIS。高危表示未安裝補丁，同時安裝了 IIS 和受影響的 .NET Framework。");
            Add("FootNote", "This program only reads this computer. It does not contact an external server and it does not change the system. Restart after installing the update. Recycling an IIS application pool does not finish the fix.", "本工具只读取本机信息，不连接外部服务器，也不修改系统。安装更新后需要重启。仅回收 IIS 应用程序池不能完成修复。", "本工具只讀取本機資訊，不會連線到外部伺服器，也不會修改系統。安裝更新後需要重新啟動。只回收 IIS 應用程式集區不能完成修復。");
            Add("CompromiseNoneTitle", "No suspicious traces", "未发现可疑迹象", "未發現可疑跡象");
            Add("CompromiseLeadTitle", "Traces need review", "发现需复核的痕迹", "發現需複查的痕跡");
            Add("CompromiseSuspiciousTitle", "Suspicious traces", "发现可疑攻击痕迹", "發現可疑攻擊痕跡");
            Add("CompromiseUnknownTitle", "Not enough evidence", "证据不足", "證據不足");
            Add("CompromiseNoneBody", "No suspicious local trace was found. That does not prove the computer was never attacked. Microsoft says a clean result still needs the security update on exposed servers.", "未发现可疑的本机痕迹。这不能证明计算机从未被攻击。微软指出，对外提供服务的服务器仍须安装安全更新。", "未發現可疑的本機痕跡。這不能證明電腦從未遭受攻擊。Microsoft 指出，對外提供服務的伺服器仍須安裝安全性更新。");
            Add("CompromiseLeadBody", "There are traces that also occur during normal ASP.NET compilation or that only match a suspicious request shape. Review them before treating the computer as compromised.", "这些痕迹也可能来自正常的 ASP.NET 编译，或只是请求路径的异常形状。在判定遭到入侵之前需要人工复核。", "這些痕跡也可能來自正常的 ASP.NET 編譯，或只是要求路徑的異常形狀。在判定遭到入侵之前需要人工複查。");
            Add("CompromiseSuspiciousBody", "A trace matches Microsoft's published hunting guidance: Defender detected a related family, or the IIS worker process started a shell or discovery command. Patching does not remove access an attacker already obtained.", "发现与微软公开排查建议相符的痕迹：Defender 报出相关检测家族，或 IIS 工作进程启动了命令行或侦察程序。只安装补丁不能消除攻击者已经取得的访问。", "發現與 Microsoft 公開調查建議相符的痕跡：Defender 出現相關偵測家族，或 IIS 工作行程啟動了命令列或偵察程式。只安裝補丁不能消除攻擊者已經取得的存取。");
            Add("CompromiseUnknownBody", "IIS is installed, but the local logs or process data could not be read. Run the check again as administrator. A skipped check is not a clean result.", "已安装 IIS，但未能读取本机日志或进程信息。请以管理员身份重新检查。跳过的检查不能当作没有问题。", "已安裝 IIS，但未能讀取本機日誌或處理程序資訊。請以系統管理員身分重新檢查。略過的檢查不能當作沒有問題。");
            Add("CompromiseNoIis", "IIS is not installed, so this vulnerability has no direct entry point on this computer.", "未安装 IIS，此漏洞在本机没有直接入口。", "未安裝 IIS，此漏洞在本機沒有直接入口。");
            Add("FindingDefender", "Microsoft Defender recorded {0} at {1}.", "Microsoft Defender 在 {1} 记录了 {0}。", "Microsoft Defender 在 {1} 記錄了 {0}。");
            Add("FindingChild", "IIS worker process started {0} at {1}. {2}", "IIS 工作进程在 {1} 启动了 {0}。{2}", "IIS 工作行程在 {1} 啟動了 {0}。{2}");
            Add("FindingCompiler", "IIS worker process started the compiler {0} at {1}. Normal page compilation can do this.", "IIS 工作进程在 {1} 启动了编译器 {0}。正常的页面编译也会这样做。", "IIS 工作行程在 {1} 啟動了編譯器 {0}。正常的頁面編譯也會這樣做。");
            Add("FindingUnexpected", "IIS worker process started an unexpected program {0} at {1}.", "IIS 工作进程在 {1} 启动了意外程序 {0}。", "IIS 工作行程在 {1} 啟動了未預期的程式 {0}。");
            Add("FindingCompiled", "A dynamically compiled ASP.NET file was written at {0}: {1}", "在 {0} 写入了 ASP.NET 动态编译文件：{1}", "在 {0} 寫入了 ASP.NET 動態編譯檔案：{1}");
            Add("FindingLog", "IIS log {0} contains an anomalous request path ({1}).", "IIS 日志 {0} 含有异常请求路径（{1}）。", "IIS 日誌 {0} 含有異常要求路徑（{1}）。");
            Add("FindingWebshell", "A file with a common web-shell name is present: {0}", "存在常见网页后门文件名：{0}", "存在常見網頁後門檔名：{0}");
            Add("ChildLive", "It is running now.", "该进程当前仍在运行。", "該處理程序目前仍在執行。");
            Add("ChildHistory", "Source: {0}.", "来源：{0}。", "來源：{0}。");
            Add("LimitEventLog", "The security log could not be read. Historical process creation may require an administrator.", "无法读取安全日志。查看历史进程创建记录可能需要管理员权限。", "無法讀取安全性日誌。查看歷史處理程序建立記錄可能需要系統管理員權限。");
            Add("LimitEventLogElevated", "The security log could not be read while running as administrator.", "已使用管理员权限，但仍无法读取安全日志。", "已使用系統管理員權限，但仍無法讀取安全性日誌。");
            Add("LimitNoParent", "Process-creation events on this Windows version do not include the parent process name.", "此 Windows 版本的进程创建事件不包含父进程名称。", "此 Windows 版本的處理程序建立事件不包含父處理程序名稱。");
            Add("LimitDefender", "The Microsoft Defender operational log could not be read.", "无法读取 Microsoft Defender 操作日志。", "無法讀取 Microsoft Defender 操作日誌。");
            Add("LimitProcess", "The running process list could not be read.", "无法读取正在运行的进程列表。", "無法讀取正在執行的處理程序清單。");
            Add("LimitIisLog", "IIS log files could not be read.", "无法读取 IIS 日志文件。", "無法讀取 IIS 日誌檔案。");
            Add("LimitFiles", "Temporary ASP.NET files could not be searched.", "无法搜索 ASP.NET 临时编译文件。", "無法搜尋 ASP.NET 暫存編譯檔案。");
            Add("MsgInstallTitle", "Install patch", "安装补丁", "安裝補丁");
            Add("MsgInstallBody", "This will start the selected package:\r\n{0}\r\n\r\nWindows will ask for confirmation and may require an administrator. Restart after it finishes, then check again.", "即将启动所选安装包：\r\n{0}\r\n\r\nWindows 会要求确认，并可能需要管理员权限。完成后请重启，再重新检查。", "即將啟動所選安裝套件：\r\n{0}\r\n\r\nWindows 會要求確認，並可能需要系統管理員權限。完成後請重新啟動，再重新檢查。");
            Add("MsgInstallFailed", "The installer could not be started.\r\n{0}", "无法启动安装程序。\r\n{0}", "無法啟動安裝程式。\r\n{0}");
            Add("MsgUpdateFailed", "Windows Update could not be opened.\r\n{0}", "无法打开 Windows 更新。\r\n{0}", "無法開啟 Windows Update。\r\n{0}");
            Add("MsgUrlFailed", "The browser could not be opened. Visit this address manually:\r\n{0}", "无法打开浏览器。请手动访问：\r\n{0}", "無法開啟瀏覽器。請手動開啟：\r\n{0}");
            Add("CheckFailedTitle", "Check failed", "检查失败", "檢查失敗");
            Add("UiLanguage", "Display language: {0}", "界面语言：{0}", "介面語言：{0}");
            Add("ReportHeading", "CVE-2026-142748 (NemesIIS) report", "CVE-2026-142748（NemesIIS）检查报告", "CVE-2026-142748（NemesIIS）檢查報告");
            Add("ReportTime", "Time: {0}", "检查时间：{0}", "檢查時間：{0}");
            Add("ReportOs", "Operating system", "操作系统", "作業系統");
            Add("ReportIis", "IIS", "IIS", "IIS");
            Add("ReportDotNet", ".NET", ".NET", ".NET");
            Add("ReportPatch", "Patch", "补丁", "補丁");
            Add("ReportFiles", "System.Web.dll", "System.Web.dll", "System.Web.dll");
            Add("ReportReboot", "Restart", "重启", "重新啟動");
            Add("ReportCompromise", "Local traces", "本机痕迹", "本機痕跡");
            Add("ReportLimits", "Checks that could not be completed", "未能完成的检查", "未能完成的檢查");
            Add("ReportNotes", "Notes", "说明", "說明");
            Add("ReportProductRaw", "Registry product name: {0}", "注册表产品名：{0}", "登錄檔產品名稱：{0}");
            Add("ReportBuild", "Build: {0}", "内部版本：{0}", "內部版本：{0}");
            Add("ReportArch", "Architecture: {0}", "架构：{0}", "架構：{0}");
            Add("ReportProfile", "Matching update line: {0}", "对应更新：{0}", "對應更新：{0}");
            Add("ReportProfileNone", "This Windows version is not in the December 8, 2026 .NET Framework security update table.", "此 Windows 版本不在 2026-12-08 的 .NET Framework 安全更新表中。", "此 Windows 版本不在 2026-12-08 的 .NET Framework 安全性更新表中。");
            Add("ReportFramework35", ".NET Framework 3.5: {0}", ".NET Framework 3.5：{0}", ".NET Framework 3.5：{0}");
            Add("ReportFramework4", ".NET Framework {0}: version {1}, Release {2}", ".NET Framework {0}：版本 {1}，Release {2}", ".NET Framework {0}：版本 {1}，Release {2}");
            Add("ReportNotInstalled", "not installed", "未安装", "未安裝");
            Add("ReportLine", "{0}: {1}, System.Web.dll >= {2}, lowest found {3} ({4} file(s)), update record: {5}, result: {6}", "{0}：{1}，System.Web.dll 应不低于 {2}，本机最低 {3}（{4} 个文件），更新记录：{5}，结论：{6}", "{0}：{1}，System.Web.dll 應不低於 {2}，本機最低 {3}（{4} 個檔案），更新記錄：{5}，結論：{6}");
            Add("ResultPass", "fixed", "已修复", "已修復");
            Add("ResultFail", "not fixed", "未修复", "未修復");
            Add("ReportRotateKeys", "If a suspicious trace is present, Microsoft recommends replacing the ASP.NET machine keys after patching and then restarting. This program does not read or display those keys.", "如果存在可疑痕迹，微软建议在安装补丁后更换 ASP.NET 计算机密钥并重启。本程序不读取、也不显示这些密钥。", "如果存在可疑痕跡，Microsoft 建議在安裝補丁後更換 ASP.NET 電腦金鑰並重新啟動。本程式不讀取、也不顯示這些金鑰。");
            Add("ReportSources", "Update mapping: December 8, 2026 .NET Framework cumulative update. Trace checks follow Microsoft's December 11, 2026 defender guidance: worker-process children, Defender detection names, recent App_Web files, and anomalous IIS request paths. An App_Web file or a compiler process alone is not proof of compromise.", "更新对应关系来自 2026-12-08 的 .NET Framework 累积更新。痕迹检查遵循微软 2026-12-11 的排查说明：工作进程的子进程、Defender 检测名称、近期 App_Web 文件，以及 IIS 日志中的异常请求路径。仅有 App_Web 文件或编译器进程不能证明已被入侵。", "更新對應關係來自 2026-12-08 的 .NET Framework 累積更新。痕跡檢查遵循 Microsoft 2026-12-11 的調查說明：工作行程的子處理程序、Defender 偵測名稱、近期 App_Web 檔案，以及 IIS 日誌中的異常要求路徑。僅有 App_Web 檔案或編譯器處理程序不能證明已被入侵。");
            Add("Family.Net35", ".NET Framework 3.5", ".NET Framework 3.5", ".NET Framework 3.5");
            Add("Family.Net462", ".NET Framework 4.6.2–4.7.2", ".NET Framework 4.6.2–4.7.2", ".NET Framework 4.6.2–4.7.2");
            Add("Family.Net48", ".NET Framework 4.8", ".NET Framework 4.8", ".NET Framework 4.8");
            Add("Family.Net481", ".NET Framework 4.8.1", ".NET Framework 4.8.1", ".NET Framework 4.8.1");
            Add("Edition.Professional", "Pro", "专业版", "專業版");
            Add("Edition.ProfessionalEducation", "Pro Education", "专业教育版", "專業教育版");
            Add("Edition.ProfessionalWorkstation", "Pro for Workstations", "专业工作站版", "專業工作站版");
            Add("Edition.Enterprise", "Enterprise", "企业版", "企業版");
            Add("Edition.Education", "Education", "教育版", "教育版");
            Add("Edition.Core", "Home", "家庭版", "家用版");
            Add("Edition.CoreSingleLanguage", "Home Single Language", "家庭单语言版", "家用單語言版");
            Add("Edition.CoreCountrySpecific", "Home Country Specific", "家庭国家/地区版", "家用國家/地區版");
            Add("Edition.IoTEnterprise", "IoT Enterprise", "IoT 企业版", "IoT 企業版");
            Add("Edition.ServerStandard", "Standard", "标准版", "標準版");
            Add("Edition.ServerDatacenter", "Datacenter", "数据中心版", "資料中心版");
            Add("LinkCatalog", "Catalog: {0}", "下载目录：{0}", "下載目錄：{0}");
            Add("LinkGuide", "Microsoft guidance: {0}", "微软说明：{0}", "Microsoft 說明：{0}");
            Add("LimitsShort", "{0} check(s) could not be completed. See the details.", "{0} 项检查未能完成，详见下方。", "{0} 項檢查未能完成，詳見下方。");
            Add("NoFiles", "none", "无", "無");
            Add("Unknown", "unknown", "未知", "未知");
        }

        public static string Lang
        {
            get { return Resolve(CultureInfo.CurrentUICulture); }
        }

        public static bool IsChinese
        {
            get { return Lang != "en"; }
        }

        public static bool IsHant
        {
            get { return Lang == "zh-Hant"; }
        }

        public static string Resolve(CultureInfo culture)
        {
            if (culture == null)
                return "en";
            var name = culture.Name ?? "";
            if (name.Equals("zh-TW") || name.Equals("zh-HK") || name.Equals("zh-MO") || name.StartsWith("zh-Hant"))
                return "zh-Hant";
            if (culture.TwoLetterISOLanguageName == "zh")
                return "zh-Hans";
            return "en";
        }

        public static string Get(string key)
        {
            var table = TableFor(Lang);
            string value;
            if (table.TryGetValue(key, out value))
                return value;
            if (English.TryGetValue(key, out value))
                return value;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, Get(key), args);
        }

        public static string Edition(string editionId)
        {
            if (string.IsNullOrEmpty(editionId))
                return "";
            var key = "Edition." + editionId;
            var value = Get(key);
            return value == key ? editionId : value;
        }

        public static string Family(FrameworkFamily family)
        {
            return Get("Family." + family);
        }

        public static ICollection<string> Keys
        {
            get { return English.Keys; }
        }

        public static bool HasTranslation(string language, string key)
        {
            var table = TableFor(language);
            return table.ContainsKey(key);
        }

        private static Dictionary<string, string> TableFor(string language)
        {
            if (language == "zh-Hans")
                return Hans;
            if (language == "zh-Hant")
                return Hant;
            return English;
        }

        private static void Add(string key, string english, string hans, string hant)
        {
            English.Add(key, english);
            Hans.Add(key, hans);
            Hant.Add(key, hant);
        }
    }
}
