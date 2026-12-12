using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace NemesIISChecker
{
    internal sealed class MainForm : Form
    {
        private readonly Font _titleFont;
        private readonly Font _riskFont;
        private readonly Font _sectionFont;
        private readonly Panel _header;
        private readonly Label _headerTitle;
        private readonly Label _headerSubtitle;
        private readonly Panel _appUpdateHost;
        private readonly Button _appUpdate;
        private readonly Panel _bottom;
        private readonly FlowLayoutPanel _buttons;
        private readonly Label _detailTitle;
        private readonly Panel _riskPanel;
        private readonly Panel _riskText;
        private readonly Panel _riskBar;
        private readonly Label _riskTitle;
        private readonly Label _riskSummary;
        private readonly Panel _tracePanel;
        private readonly Panel _traceText;
        private readonly Panel _traceBar;
        private readonly Label _traceTitle;
        private readonly Label _traceSummary;
        private readonly TableLayoutPanel _cards;
        private readonly Label _osBody;
        private readonly Label _iisBody;
        private readonly Label _dotNetBody;
        private readonly Label _patchBody;
        private readonly FlowLayoutPanel _patchList;
        private readonly TextBox _details;
        private readonly Label _status;
        private readonly Button _recheckButton;
        private readonly Button _downloadButton;
        private readonly Button _installButton;
        private readonly Button _updateButton;
        private readonly Button _elevateButton;
        private readonly FlowLayoutPanel _elevateHost;
        private InspectionResult _last;
        private bool _busy;
        private bool _fitting;
        private bool _layoutReady;
        private ReleaseInfo _release;
        private bool _releaseChecking;
        private bool _releaseBusy;
        private ReleaseClick _releaseClick;

        internal bool PreviewMode;
        internal string PreviewPath;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            var fontName = ChooseFont();
            Font = new Font(fontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            _titleFont = new Font(fontName, 18F, FontStyle.Bold, GraphicsUnit.Point);
            _riskFont = new Font(fontName, 22F, FontStyle.Bold, GraphicsUnit.Point);
            _sectionFont = new Font(fontName, 9F, FontStyle.Bold, GraphicsUnit.Point);

            Text = L.Get("AppTitle");
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1040, 780);
            MinimumSize = new Size(960, 700);
            BackColor = Color.FromArgb(243, 246, 249);
            KeyPreview = true;
            Icon = SystemIcons.Shield;

            _header = new Panel { Dock = DockStyle.Top, BackColor = Color.FromArgb(27, 36, 48) };
            _headerTitle = new Label
            {
                Text = L.Get("HeaderTitle"),
                Font = _titleFont,
                ForeColor = Color.White,
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(24, 12, 16, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _headerSubtitle = new Label
            {
                Text = L.Get("HeaderSubtitle"),
                ForeColor = Color.FromArgb(208, 215, 226),
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(26, 0, 16, 8),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _appUpdateHost = new Panel
            {
                Dock = DockStyle.Right,
                BackColor = Color.FromArgb(27, 36, 48),
                Padding = new Padding(8, 12, 18, 12),
                Width = 180
            };
            _appUpdate = new Button
            {
                Dock = DockStyle.Fill,
                Text = L.Get("AppUpdateChecking"),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Default,
                UseVisualStyleBackColor = false,
                BackColor = Color.FromArgb(27, 36, 48),
                ForeColor = Color.FromArgb(186, 198, 214),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _appUpdate.FlatAppearance.BorderSize = 1;
            _appUpdate.FlatAppearance.BorderColor = Color.FromArgb(70, 84, 102);
            _appUpdate.Click += delegate { OnAppUpdate(); };
            _appUpdateHost.Controls.Add(_appUpdate);
            _header.Controls.Add(_headerSubtitle);
            _header.Controls.Add(_headerTitle);
            _header.Controls.Add(_appUpdateHost);
            _header.Height = _headerTitle.Height + _headerSubtitle.Height;

            _riskPanel = new Panel { Dock = DockStyle.Top, Height = 92 };
            _riskBar = new Panel { Dock = DockStyle.Left, Width = 8 };
            _riskText = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 12, 16, 10) };
            _riskTitle = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 48, Font = _riskFont, TextAlign = ContentAlignment.TopLeft, UseMnemonic = false };
            _riskSummary = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22, TextAlign = ContentAlignment.TopLeft };
            _riskText.Controls.Add(_riskSummary);
            _riskText.Controls.Add(_riskTitle);
            _riskPanel.Controls.Add(_riskText);
            _riskPanel.Controls.Add(_riskBar);

            _tracePanel = new Panel { Dock = DockStyle.Top, Height = 78 };
            _traceBar = new Panel { Dock = DockStyle.Left, Width = 8 };
            _traceText = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 10, 16, 8) };
            _traceTitle = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 24, Font = _sectionFont, TextAlign = ContentAlignment.MiddleLeft };
            _traceSummary = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22, TextAlign = ContentAlignment.TopLeft };
            _traceText.Controls.Add(_traceSummary);
            _traceText.Controls.Add(_traceTitle);
            _tracePanel.Controls.Add(_traceText);
            _tracePanel.Controls.Add(_traceBar);

            var bottomPad = 12;
            _bottom = new Panel { Dock = DockStyle.Bottom, Height = 40 + bottomPad * 2, BackColor = Color.White, Padding = new Padding(bottomPad, bottomPad, bottomPad, bottomPad) };
            _status = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(80, 90, 104) };
            _buttons = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            _elevateButton = MakeButton(L.Get("BtnElevate"));
            _updateButton = MakeButton(L.Get("BtnUpdate"));
            _installButton = MakeButton(L.Get("BtnInstall"));
            _downloadButton = MakeButton(L.Get("BtnDownload"));
            _recheckButton = MakeButton(L.Get("BtnRecheck"));
            _elevateButton.Visible = false;
            _elevateButton.Margin = new Padding(0, 0, 8, 0);
            _elevateButton.Click += delegate { Elevate(); };
            _elevateHost = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Visible = false };
            _elevateHost.Controls.Add(_elevateButton);
            _updateButton.Click += delegate { OpenUpdate(); };
            _installButton.Click += delegate { InstallPackage(); };
            _downloadButton.Click += delegate { Download(); };
            _recheckButton.Click += delegate { BeginCheck(); };
            _buttons.Controls.Add(_updateButton);
            _buttons.Controls.Add(_installButton);
            _buttons.Controls.Add(_downloadButton);
            _buttons.Controls.Add(_recheckButton);
            _bottom.Controls.Add(_status);
            _bottom.Controls.Add(_elevateHost);
            _bottom.Controls.Add(_buttons);

            _cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(12, 8, 12, 8), BackColor = Color.FromArgb(243, 246, 249) };
            _cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _cards.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            _cards.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            _cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _cards.Controls.Add(MakeCard(L.Get("CardOs"), out _osBody), 0, 0);
            _cards.Controls.Add(MakeCard(L.Get("CardIis"), out _iisBody), 1, 0);
            _cards.Controls.Add(MakeCard(L.Get("CardDotNet"), out _dotNetBody), 0, 1);
            _cards.Controls.Add(MakeCard(L.Get("CardPatch"), out _patchBody), 1, 1);
            _patchBody.Dock = DockStyle.Top;
            _patchList = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = false,
                Visible = false,
                Margin = new Padding(0, 6, 0, 0),
                Padding = new Padding(0)
            };
            _patchBody.Parent.Controls.Add(_patchList);
            _patchBody.Parent.Controls.SetChildIndex(_patchList, 0);
            var detail = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(12) };
            _detailTitle = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 24, Font = _sectionFont, Text = L.Get("DetailTitle"), ForeColor = Color.FromArgb(90, 102, 118) };
            _details = new TextBox { Dock = DockStyle.Fill, Multiline = true, WordWrap = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Color.White, Font = Font };
            detail.Controls.Add(_details);
            detail.Controls.Add(_detailTitle);
            _cards.Controls.Add(detail, 0, 2);
            _cards.SetColumnSpan(detail, 2);

            Controls.Add(_cards);
            Controls.Add(_bottom);
            Controls.Add(_tracePanel);
            Controls.Add(_riskPanel);
            Controls.Add(_header);

            ShowChecking();
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.F5) { e.Handled = true; BeginCheck(); }
            };
            Shown += delegate { _layoutReady = true; FitToMonitor(); RefreshLayout(); BeginReleaseCheck(); };
            Resize += delegate { if (_layoutReady && !_fitting) RefreshLayout(); };
            Load += delegate { BeginCheck(); };
            ApplyOsScale();
        }

        private void ApplyOsScale()
        {
            var dpi = ReadSystemDpi();
            if (dpi == 96) return;
            var factor = dpi / 96F;
            Scale(new SizeF(factor, factor));
        }

        private static int ReadSystemDpi()
        {
            var dc = GetDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return 96;
            try
            {
                var dpi = GetDeviceCaps(dc, 88);
                return dpi < 96 ? 96 : dpi;
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, dc);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDc);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int index);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_appUpdate != null && _appUpdate.Font != null && _appUpdate.Font != Font) _appUpdate.Font.Dispose();
                _titleFont.Dispose();
                _riskFont.Dispose();
                _sectionFont.Dispose();
            }
            base.Dispose(disposing);
        }

        private void BeginCheck()
        {
            if (_busy) return;
            _busy = true;
            SetBusy(true);
            ShowChecking();
            var worker = new System.Threading.Tasks.Task(delegate
            {
                var report = SystemInspector.Inspect();
                BeginInvoke(new Action(delegate
                {
                    if (IsDisposed) return;
                    try { Apply(report); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, L.Get("CheckFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    _busy = false;
                    SetBusy(false);
                }));
            });
            worker.ContinueWith(delegate(System.Threading.Tasks.Task task)
            {
                if (task.Exception == null) return;
                BeginInvoke(new Action(delegate
                {
                    if (!IsDisposed)
                        MessageBox.Show(this, task.Exception.GetBaseException().Message, L.Get("CheckFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _busy = false;
                    SetBusy(false);
                }));
            });
            worker.Start();
        }

        private void Apply(InspectionResult result)
        {
            _last = result;
            var assessment = result.Assessment;
            PaintRisk(assessment.Level, assessment.Title, assessment.Summary);
            var compromise = result.Compromise ?? new CompromiseResult();
            var traceSummary = compromise.Summary ?? "";
            if (compromise.Limits != null && compromise.Limits.Count > 0)
                traceSummary = traceSummary + " " + L.Format("LimitsShort", compromise.Limits.Count);
            PaintTrace(compromise.Level, compromise.Title, traceSummary);
            _osBody.Text = (result.OsDisplayName ?? L.Get("Unknown")) + "\r\n" + "10.0." + result.Build + "." + result.Ubr + " · " + result.Architecture + " · " + (result.IsServer ? L.Get("OsServer") : L.Get("OsClient"));
            _iisBody.Text = IisCard(result);
            _dotNetBody.Text = DotNetCard(result);
            _patchBody.Text = PatchCard(result);
            FillPatchOffers(assessment);
            _details.Text = result.ReportText ?? "";
            _status.Text = L.Format("StatusReady", DateTime.Now.ToString("HH:mm:ss"));
            _downloadButton.Enabled = assessment.DownloadKbs.Count > 0;
            var showElevate = !CompromiseScanner.IsElevated() && compromise.Limits != null && compromise.Limits.Count > 0;
            _elevateButton.Visible = showElevate;
            _elevateHost.Visible = showElevate;
            SetAccent(assessment);
            RefreshLayout();
            if (PreviewMode && !string.IsNullOrEmpty(PreviewPath))
            {
                var waited = 0;
                while (_releaseChecking && waited < 8000)
                {
                    Application.DoEvents();
                    Thread.Sleep(50);
                    waited += 50;
                }
                RefreshLayout();
                Refresh();
                using (var bitmap = new Bitmap(Width, Height))
                {
                    DrawToBitmap(bitmap, new Rectangle(0, 0, Width, Height));
                    bitmap.Save(PreviewPath, ImageFormat.Png);
                }
                Close();
            }
        }

        private void ShowChecking()
        {
            PaintRisk(null, L.Get("CheckingTitle"), L.Get("CheckingSummary"));
            PaintTrace(TraceLevel.None, L.Get("CheckingTitle"), L.Get("CheckingSummary"));
            _status.Text = L.Get("StatusChecking");
            RefreshLayout();
        }

        private void PaintRisk(RiskLevel? level, string title, string summary)
        {
            Color back;
            Color bar;
            Color titleColor;
            Color summaryColor;
            if (level == RiskLevel.Safe) { back = Color.FromArgb(231, 246, 238); bar = Color.FromArgb(31, 138, 76); titleColor = Color.FromArgb(20, 108, 58); summaryColor = Color.FromArgb(20, 92, 50); }
            else if (level == RiskLevel.Warning) { back = Color.FromArgb(255, 244, 214); bar = Color.FromArgb(224, 161, 0); titleColor = Color.FromArgb(138, 90, 0); summaryColor = Color.FromArgb(122, 84, 0); }
            else if (level == RiskLevel.Critical) { back = Color.FromArgb(253, 232, 230); bar = Color.FromArgb(214, 69, 61); titleColor = Color.FromArgb(163, 32, 21); summaryColor = Color.FromArgb(142, 34, 24); }
            else { back = Color.FromArgb(232, 237, 242); bar = Color.FromArgb(138, 160, 184); titleColor = Color.FromArgb(31, 42, 55); summaryColor = Color.FromArgb(70, 82, 98); }
            _riskPanel.BackColor = back;
            _riskBar.BackColor = bar;
            _riskTitle.ForeColor = titleColor;
            _riskSummary.ForeColor = summaryColor;
            _riskTitle.Text = title;
            _riskSummary.Text = summary;
        }

        private void PaintTrace(TraceLevel level, string title, string summary)
        {
            Color back;
            Color bar;
            Color titleColor;
            if (level == TraceLevel.Suspicious) { back = Color.FromArgb(253, 232, 230); bar = Color.FromArgb(214, 69, 61); titleColor = Color.FromArgb(163, 32, 21); }
            else if (level == TraceLevel.Lead || level == TraceLevel.Unknown) { back = Color.FromArgb(255, 244, 214); bar = Color.FromArgb(224, 161, 0); titleColor = Color.FromArgb(138, 90, 0); }
            else { back = Color.FromArgb(235, 242, 250); bar = Color.FromArgb(47, 111, 178); titleColor = Color.FromArgb(28, 74, 122); }
            _tracePanel.BackColor = back;
            _traceBar.BackColor = bar;
            _traceTitle.ForeColor = titleColor;
            _traceSummary.ForeColor = titleColor;
            _traceTitle.Text = title;
            _traceSummary.Text = summary;
        }

        private static string IisCard(InspectionResult result)
        {
            string installed;
            if (result.IisInstalled == true) installed = L.Format("IisYes", string.IsNullOrEmpty(result.IisVersion) ? "IIS" : result.IisVersion);
            else if (result.IisInstalled == false) installed = L.Get("IisNone");
            else installed = L.Get("Unknown");
            string service = result.IisService == "running" ? L.Get("IisRunning") : result.IisService == "stopped" ? L.Get("IisStopped") : result.IisService == "missing" ? L.Get("IisServiceMissing") : L.Get("IisServiceUnknown");
            string asp = result.AspNetEnabled == true ? L.Get("AspNetYes") : result.AspNetEnabled == false ? L.Get("AspNetNo") : L.Get("AspNetUnknown");
            return installed + "\r\n" + service + "\r\n" + asp;
        }

        private static string DotNetCard(InspectionResult result)
        {
            var separator = L.IsChinese ? "、" : ", ";
            var framework = result.Net35Installed || result.Net4Installed
                ? ((result.Net35Installed ? "3.5" : "") + (result.Net35Installed && result.Net4Installed ? separator : "") + (result.Net4Installed ? (result.Net4Product ?? "4.x") : ""))
                : L.Get("DotNetNone");
            var modern = result.ModernDotNet.Count == 0 ? L.Get("DotNetModernNone") : L.Format("DotNetModernSome", JoinVersions(result));
            return framework + "\r\n" + modern;
        }

        private static string JoinVersions(InspectionResult result)
        {
            if (result.ModernDotNet.Count <= 4) return string.Join(", ", result.ModernDotNet.ToArray());
            return result.ModernDotNet[0] + " – " + result.ModernDotNet[result.ModernDotNet.Count - 1];
        }

        private static string PatchCard(InspectionResult result)
        {
            var assessment = result.Assessment;
            if (assessment == null) return "";
            if (!assessment.Applies) return L.Get("PatchNoneNeeded");
            if (assessment.FullyPatched)
            {
                var installed = JoinedLineKbs(result);
                return string.IsNullOrEmpty(installed) ? L.Get("FileOk") : L.Format("PatchOk", installed) + "\r\n" + L.Get("FileOk");
            }
            if (assessment.DownloadKbs.Count == 0) return L.Get("PatchUncovered");
            return L.Format("PatchMissing", string.Join(", ", assessment.DownloadKbs.ToArray())) + "\r\n" + L.Get("FileLow");
        }

        private static string JoinedLineKbs(InspectionResult result)
        {
            var names = new List<string>();
            if (result.Lines == null) return "";
            foreach (var line in result.Lines)
            {
                if (string.IsNullOrEmpty(line.Kb) || names.Contains(line.Kb)) continue;
                names.Add(line.Kb);
            }
            return string.Join(", ", names.ToArray());
        }

        private void SetAccent(Assessment assessment)
        {
            Button accent = null;
            if (assessment.Level != RiskLevel.Safe && assessment.DownloadKbs.Count > 0) accent = _downloadButton;
            else if (assessment.Level != RiskLevel.Safe && _last != null && _last.Profile == null) accent = _updateButton;
            StyleButton(_recheckButton, false);
            StyleButton(_downloadButton, accent == _downloadButton);
            StyleButton(_installButton, false);
            StyleButton(_updateButton, accent == _updateButton);
            StyleButton(_elevateButton, false);
        }

        private void FillPatchOffers(Assessment assessment)
        {
            while (_patchList.Controls.Count > 0)
            {
                var row = _patchList.Controls[0];
                _patchList.Controls.RemoveAt(0);
                row.Dispose();
            }
            var offers = assessment == null ? null : assessment.Offers;
            var show = offers != null && offers.Count > 0 && !assessment.FullyPatched;
            _patchList.Visible = show;
            if (!show) return;
            var buttonHeight = Math.Max(28, _recheckButton.Height);
            foreach (var offer in offers)
            {
                var button = new Button
                {
                    Text = L.Get("BtnDownloadOne"),
                    Tag = offer.Kb,
                    Height = buttonHeight,
                    Dock = DockStyle.Right,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false,
                    Margin = new Padding(8, 0, 0, 0)
                };
                button.Width = TextRenderer.MeasureText(button.Text, Font).Width + Math.Max(16, buttonHeight / 2);
                button.FlatAppearance.BorderSize = 1;
                StyleButton(button, true);
                button.Click += DownloadOne;
                var caption = new Label
                {
                    AutoSize = false,
                    Dock = DockStyle.Fill,
                    Text = offer.Kb + "   " + PatchCatalog.OfferText(offer),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true,
                    ForeColor = Color.FromArgb(31, 42, 55)
                };
                var row = new Panel { Height = buttonHeight, Margin = new Padding(0, 4, 0, 0) };
                row.Controls.Add(caption);
                row.Controls.Add(button);
                _patchList.Controls.Add(row);
            }
        }

        private void Download()
        {
            if (_last == null || _last.Assessment == null || _last.Assessment.DownloadKbs.Count == 0) return;
            try
            {
                foreach (var kb in _last.Assessment.DownloadKbs)
                    UpdateLauncher.OpenUrl(PatchCatalog.CatalogUrl(kb));
                _status.Text = L.Format("StatusDownload", string.Join(", ", _last.Assessment.DownloadKbs.ToArray()), _last.Architecture);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.Format("MsgUrlFailed", ex.Message), L.Get("BtnDownload"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void DownloadOne(object sender, EventArgs e)
        {
            var button = sender as Button;
            var kb = button == null ? null : button.Tag as string;
            if (string.IsNullOrEmpty(kb) || _last == null) return;
            try
            {
                UpdateLauncher.OpenUrl(PatchCatalog.CatalogUrl(kb));
                _status.Text = L.Format("StatusDownload", kb, _last.Architecture);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.Format("MsgUrlFailed", ex.Message), L.Get("BtnDownload"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void InstallPackage()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = L.Get("MsgInstallTitle");
                dialog.Filter = "Windows (*.msu;*.exe)|*.msu;*.exe|All (*.*)|*.*";
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (MessageBox.Show(this, L.Format("MsgInstallBody", dialog.FileName), L.Get("MsgInstallTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                    return;
                try
                {
                    Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
                    _status.Text = L.Get("StatusInstall");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, L.Format("MsgInstallFailed", ex.Message), L.Get("MsgInstallTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void OpenUpdate()
        {
            try
            {
                UpdateLauncher.OpenWindowsUpdate(_last == null ? 0 : _last.Build);
                _status.Text = L.Get("StatusUpdate");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.Format("MsgUpdateFailed", ex.Message), L.Get("BtnUpdate"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Elevate()
        {
            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" });
                Close();
            }
            catch (Exception)
            {
                _status.Text = L.Get("StatusElevateFailed");
            }
        }

        private void SetBusy(bool busy)
        {
            _recheckButton.Enabled = !busy;
            _downloadButton.Enabled = !busy && _last != null && _last.Assessment != null && _last.Assessment.DownloadKbs.Count > 0;
            _installButton.Enabled = !busy;
            _updateButton.Enabled = !busy;
            _elevateButton.Enabled = !busy;
            foreach (Control row in _patchList.Controls)
            {
                foreach (Control child in row.Controls)
                    child.Enabled = !busy;
            }
            UseWaitCursor = busy;
        }

        private Panel MakeCard(string title, out Label body)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(14, 10, 14, 8) };
            var heading = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 22, Font = _sectionFont, Text = title, ForeColor = Color.FromArgb(90, 102, 118), Tag = "h" };
            body = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.TopLeft, ForeColor = Color.FromArgb(31, 42, 55) };
            card.Controls.Add(body);
            card.Controls.Add(heading);
            return card;
        }

        private Button MakeButton(string text)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = false,
                Height = 36,
                Margin = new Padding(8, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            button.Width = 96;
            button.FlatAppearance.BorderSize = 1;
            StyleButton(button, false);
            return button;
        }

        private static void StyleButton(Button button, bool accent)
        {
            button.BackColor = accent ? Color.FromArgb(31, 111, 235) : Color.White;
            button.ForeColor = accent ? Color.White : Color.FromArgb(31, 42, 55);
            button.FlatAppearance.BorderColor = accent ? Color.FromArgb(31, 111, 235) : Color.FromArgb(208, 215, 222);
        }

        private int HeadingHeight()
        {
            var line = LineSpacing(_sectionFont);
            return line + Math.Max(4, line / 4);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x007E || !IsHandleCreated || _fitting) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (!IsDisposed) FitToMonitor();
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void FitToMonitor()
        {
            if (!IsHandleCreated || WindowState != FormWindowState.Normal) return;
            var area = Screen.FromControl(this).WorkingArea;
            var minW = Math.Max(1, Math.Min(MinimumSize.Width, area.Width));
            var minH = Math.Max(1, Math.Min(MinimumSize.Height, area.Height));
            if (MinimumSize.Width != minW || MinimumSize.Height != minH)
                MinimumSize = new Size(minW, minH);
            var width = Math.Min(Width, area.Width);
            var height = Math.Min(Height, area.Height);
            var x = Left < area.Left ? area.Left : Left;
            var y = Top < area.Top ? area.Top : Top;
            if (x + width > area.Right) x = area.Right - width;
            if (y + height > area.Bottom) y = area.Bottom - height;
            var next = new Rectangle(x, y, width, height);
            if (next != Bounds) Bounds = next;
        }

        private void RefreshLayout()
        {
            if (!_layoutReady || _fitting || _riskText == null || _cards == null) return;
            _fitting = true;
            try
            {
                FitChrome();
                PerformLayout();
                FitBanner(_riskPanel, _riskText, _riskTitle, _riskSummary);
                FitBanner(_tracePanel, _traceText, _traceTitle, _traceSummary);
                FitCards();
                FitBottom();
                PerformLayout();
            }
            finally
            {
                _fitting = false;
            }
        }

        private void BeginReleaseCheck()
        {
            if (_releaseChecking || _releaseBusy) return;
            _releaseChecking = true;
            ShowRelease(L.Get("AppUpdateChecking"), false, ReleaseClick.None);
            var thread = new Thread(new ThreadStart(delegate
            {
                ReleaseInfo info = null;
                Exception error = null;
                try { info = ReleaseCheck.Fetch(); }
                catch (Exception ex) { error = ex; }
                DeliverRelease(delegate
                {
                    _releaseChecking = false;
                    if (IsDisposed) return;
                    if (error != null || info == null || info.Version == null || string.IsNullOrEmpty(info.DownloadUrl))
                    {
                        ShowRelease(L.Get("AppUpdateFailed"), false, ReleaseClick.Retry);
                        return;
                    }
                    _release = info;
                    if (ReleaseCheck.IsNewer(info.Version, ReleaseCheck.Current))
                        ShowRelease(L.Format("AppUpdateReady", info.Tag), true, ReleaseClick.Download);
                    else
                        ShowRelease(L.Get("AppUpdateCurrent"), false, ReleaseClick.None);
                });
            }));
            thread.IsBackground = true;
            thread.Start();
        }

        private void OnAppUpdate()
        {
            if (_releaseBusy) return;
            if (_releaseClick == ReleaseClick.Retry)
            {
                BeginReleaseCheck();
                return;
            }
            if (_releaseClick != ReleaseClick.Download || _release == null || string.IsNullOrEmpty(_release.DownloadUrl)) return;
            using (var dialog = new SaveFileDialog())
            {
                dialog.Title = L.Get("AppUpdateSaveTitle");
                dialog.FileName = string.IsNullOrEmpty(_release.FileName) ? "NemesIISChecker.zip" : _release.FileName;
                dialog.Filter = "Zip (*.zip)|*.zip|All (*.*)|*.*";
                dialog.OverwritePrompt = true;
                var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                if (Directory.Exists(downloads)) dialog.InitialDirectory = downloads;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                StartReleaseDownload(dialog.FileName);
            }
        }

        private void StartReleaseDownload(string path)
        {
            _releaseBusy = true;
            var url = _release.DownloadUrl;
            var name = _release.FileName;
            var tag = _release.Tag;
            ShowRelease(L.Get("AppUpdateDownloading"), true, ReleaseClick.None);
            _status.Text = L.Format("AppUpdateDownloadingStatus", name);
            var thread = new Thread(new ThreadStart(delegate
            {
                Exception error = null;
                var part = path + ".part";
                try
                {
                    ReleaseCheck.Download(url, part);
                    if (File.Exists(path)) File.Replace(part, path, null);
                    else File.Move(part, path);
                }
                catch (Exception ex)
                {
                    error = ex;
                    try { if (File.Exists(part)) File.Delete(part); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                DeliverRelease(delegate
                {
                    _releaseBusy = false;
                    if (IsDisposed) return;
                    ShowRelease(L.Format("AppUpdateReady", tag), true, ReleaseClick.Download);
                    if (error != null)
                    {
                        MessageBox.Show(this, L.Format("AppUpdateDownloadFailed", error.Message), L.Get("AppUpdateSaveTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    _status.Text = L.Format("AppUpdateSaved", path);
                });
            }));
            thread.IsBackground = true;
            thread.Start();
        }

        private void DeliverRelease(Action action)
        {
            try
            {
                if (!IsHandleCreated || IsDisposed) return;
                BeginInvoke(action);
            }
            catch (InvalidOperationException) { }
        }

        private void ShowRelease(string text, bool prominent, ReleaseClick click)
        {
            _releaseClick = click;
            var previous = _appUpdate.Font;
            var next = new Font(Font, prominent ? FontStyle.Bold : FontStyle.Regular);
            _appUpdate.Font = next;
            if (previous != null && previous != Font) previous.Dispose();
            _appUpdate.Text = text;
            _appUpdate.BackColor = prominent ? Color.FromArgb(255, 176, 0) : Color.FromArgb(27, 36, 48);
            _appUpdate.ForeColor = prominent ? Color.FromArgb(27, 36, 48) : Color.FromArgb(186, 198, 214);
            _appUpdate.FlatAppearance.BorderSize = prominent ? 0 : 1;
            _appUpdate.FlatAppearance.BorderColor = prominent ? Color.FromArgb(255, 176, 0) : Color.FromArgb(70, 84, 102);
            _appUpdate.FlatAppearance.MouseOverBackColor = prominent ? Color.FromArgb(255, 196, 40) : Color.FromArgb(37, 48, 64);
            _appUpdate.FlatAppearance.MouseDownBackColor = prominent ? Color.FromArgb(230, 150, 0) : Color.FromArgb(27, 36, 48);
            _appUpdate.Cursor = click == ReleaseClick.None ? Cursors.Default : Cursors.Hand;
            FitAppUpdate();
            _header.PerformLayout();
        }

        private void FitAppUpdate()
        {
            var text = string.IsNullOrEmpty(_appUpdate.Text) ? " " : _appUpdate.Text;
            var measured = TextRenderer.MeasureText(text, _appUpdate.Font);
            var extra = Math.Max(28, measured.Height);
            _appUpdateHost.Width = measured.Width + extra + _appUpdateHost.Padding.Horizontal;
        }

        private enum ReleaseClick
        {
            None,
            Download,
            Retry
        }

        private void FitChrome()
        {
            _headerTitle.Height = LineSpacing(_titleFont) + Math.Max(8, _headerTitle.Padding.Vertical);
            _headerSubtitle.Height = LineSpacing(Font) + Math.Max(6, _headerSubtitle.Padding.Vertical);
            _header.Height = _headerTitle.Height + _headerSubtitle.Height;
            FitAppUpdate();
            _detailTitle.Height = HeadingHeight();
            var heading = HeadingHeight();
            foreach (Control card in _cards.Controls)
            {
                if (card.Controls.Contains(_details)) continue;
                foreach (Control child in card.Controls)
                    if ((child.Tag as string) == "h") child.Height = heading;
            }
        }

        private void FitBanner(Panel banner, Panel host, Label title, Label summary)
        {
            var padding = host.Padding;
            var width = host.ClientSize.Width - padding.Horizontal;
            if (width < 80) width = Math.Max(80, banner.ClientSize.Width - _riskBar.Width - padding.Horizontal);
            title.Height = LineSpacing(title.Font) + Math.Max(8, padding.Top);
            summary.Height = TextHeight(summary, width);
            var height = host.Padding.Vertical + title.Height + summary.Height;
            if (banner.Height != height) banner.Height = height;
        }

        private void FitBottom()
        {
            var buttonHeight = Math.Max(1, _recheckButton.Height);
            var extra = Math.Max(16, buttonHeight / 2);
            foreach (var button in new[] { _recheckButton, _downloadButton, _installButton, _updateButton, _elevateButton })
            {
                var measured = TextRenderer.MeasureText(button.Text, button.Font);
                button.Width = measured.Width + extra;
                button.Height = buttonHeight;
            }
            var reserve = buttonHeight * 2;
            if (_elevateHost.Visible)
                reserve += Math.Max(_elevateHost.Width, _elevateButton.Width + _elevateButton.Margin.Horizontal);
            var available = ClientSize.Width - _bottom.Padding.Horizontal - reserve;
            var single = 0;
            foreach (Control control in _buttons.Controls)
                single += control.Width + control.Margin.Horizontal;
            var wrap = single > available && available > buttonHeight * 4;
            _buttons.WrapContents = wrap;
            _buttons.MaximumSize = wrap ? new Size(Math.Max(1, available), 0) : new Size(0, 0);
            var contentHeight = buttonHeight;
            if (wrap)
            {
                var rows = (int)Math.Ceiling(single / (double)Math.Max(1, available));
                contentHeight = rows * (buttonHeight + Math.Max(4, buttonHeight / 6));
            }
            var height = contentHeight + _bottom.Padding.Vertical;
            if (_bottom.Height != height) _bottom.Height = height;
        }

        private void FitCards()
        {
            var width = _osBody.ClientSize.Width;
            if (width < 40) width = Math.Max(40, (_cards.ClientSize.Width - _cards.Padding.Horizontal) / 2 - 40);
            if (width < 40) return;
            _patchBody.Height = TextHeight(_patchBody, width);
            FitPatchList(width);
            _cards.RowStyles[0].Height = CardHeight(_osBody, _iisBody, width);
            _cards.RowStyles[1].Height = CardHeight(_dotNetBody, _patchBody, width);
        }

        private int CardHeight(Label left, Label right, int width)
        {
            var heading = HeadingHeight();
            return Math.Max(CardBodyHeight(left, width, heading), CardBodyHeight(right, width, heading));
        }

        private int CardBodyHeight(Label body, int width, int heading)
        {
            var card = body.Parent;
            var chrome = card == null ? 38 : card.Margin.Vertical + card.Padding.Vertical + Math.Max(4, card.Padding.Bottom);
            var extra = 0;
            if (body == _patchBody && _patchList.Visible)
                extra = _patchList.Height + _patchList.Margin.Vertical;
            return heading + TextHeight(body, width) + extra + chrome;
        }

        private void FitPatchList(int width)
        {
            if (!_patchList.Visible) return;
            var height = 0;
            foreach (Control row in _patchList.Controls)
            {
                row.Width = Math.Max(40, width);
                height += row.Height + row.Margin.Vertical;
            }
            _patchList.Width = Math.Max(40, width);
            _patchList.Height = height;
        }

        private static int LineSpacing(Font font)
        {
            return Math.Max(1, (int)Math.Ceiling(font.GetHeight()));
        }

        private int TextHeight(Label label, int width)
        {
            var line = Math.Max(1, LineSpacing(label.Font));
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
            var text = string.IsNullOrEmpty(label.Text) ? " " : label.Text;
            var size = TextRenderer.MeasureText(text, label.Font, new Size(Math.Max(40, width), int.MaxValue), flags);
            var lines = Math.Max(1, (int)Math.Ceiling(size.Height / (double)line));
            return Math.Max(size.Height, lines * line) + Math.Max(4, line / 4);
        }

        private string ChooseFont()
        {
            var wanted = L.IsHant ? "Microsoft JhengHei UI" : L.IsChinese ? "Microsoft YaHei UI" : "Segoe UI";
            try
            {
                using (var probe = new Font(wanted, 9F))
                {
                    if (string.Equals(probe.FontFamily.Name, wanted, StringComparison.OrdinalIgnoreCase)) return wanted;
                }
            }
            catch
            {
                return SystemFonts.MessageBoxFont.FontFamily.Name;
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }
    }
}
