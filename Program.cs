using System;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("ARK简易模组管理工具-ARK easy mod manager")]
[assembly: AssemblyDescription("ARK: Survival Evolved 简易模组排序工具")]
[assembly: AssemblyProduct("ARK简易模组管理工具-ARK easy mod manager")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace ArkModOrder
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs args)
            {
                AppLog.Write(args.Exception);
                MessageBox.Show(
                    args.Exception.Message,
                    "ARK Mod Order",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(
                object sender,
                UnhandledExceptionEventArgs args)
            {
                AppLog.Write(args.ExceptionObject as Exception);
            };

            Application.Run(new MainForm());
        }
    }
}
