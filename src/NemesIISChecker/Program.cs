using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace NemesIISChecker
{
    internal static class Program
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        private static int Main(string[] args)
        {
            ApplyLanguageOverride(args);
            if (Has(args, "--self-test")) return SelfTest.Run();
            if (Has(args, "--check")) return RunCheck();
            if (Has(args, "--preview")) return RunPreview();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, L.Get("CheckFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunPreview()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var form = new MainForm();
            form.PreviewMode = true;
            form.PreviewPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview.png");
            Application.Run(form);
            return File.Exists(form.PreviewPath) ? 0 : 1;
        }

        private static int RunCheck()
        {
            var result = SystemInspector.Inspect();
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "check-report.txt");
            File.WriteAllText(path, result.ReportText ?? "", new UTF8Encoding(true));
            try
            {
                AttachConsole(-1);
                Console.OutputEncoding = Encoding.UTF8;
                Console.WriteLine(result.ReportText);
            }
            catch
            {
                // A windowed program has no console unless a parent attached one.
            }
            return 0;
        }

        private static void ApplyLanguageOverride(string[] args)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], "--lang", StringComparison.OrdinalIgnoreCase)) continue;
                var culture = CultureInfo.GetCultureInfo(args[i + 1]);
                Thread.CurrentThread.CurrentUICulture = culture;
                Thread.CurrentThread.CurrentCulture = culture;
            }
        }

        private static bool Has(string[] args, string name)
        {
            foreach (var arg in args)
            {
                if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
