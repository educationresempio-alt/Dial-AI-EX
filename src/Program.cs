using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Scopri Rallentamento EX")]
[assembly: AssemblyProduct("Scopri Rallentamento EX")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace ScopriEX
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            SensorResources.Register();
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("it-IT");
            try
            {
                var journal = new Journal(Journal.DefaultPath);
                if (args.Length != 0)
                {
                    int seconds;
                    if (args.Length == 2 && args[0] == "--scan" && int.TryParse(args[1],out seconds) && seconds >= 3 && seconds <= 120)
                        journal.Scan(seconds, CancellationToken.None, delegate { });
                    else if (args.Length == 2 && args[0] == "--note" && !string.IsNullOrWhiteSpace(args[1]) && args[1].Length <= 2000)
                        journal.Add("Intervento",args[1].Trim(),"");
                    else return 2;
                    return 0;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var window = new MainWindow(journal)) Application.Run(window);
                return 0;
            }
            catch (Exception e)
            {
                if (args.Length == 0) MessageBox.Show(e.Message,App.Name,MessageBoxButtons.OK,MessageBoxIcon.Error);
                return 1;
            }
            finally { ThermalFeed.Shutdown(); }
        }
    }
}
