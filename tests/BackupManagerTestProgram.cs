using System;
using System.Windows.Forms;
using ArkModOrder;

internal static class BackupManagerTestProgram
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new BackupManagerForm(new ArkRepository()));
    }
}
