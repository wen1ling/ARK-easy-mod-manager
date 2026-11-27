using System;
using System.IO;
using System.Text;

namespace ArkModOrder
{
    internal static class AppLog
    {
        public static void Write(Exception exception)
        {
            if (exception == null)
            {
                return;
            }
            try
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "ARKModOrder");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, "error.log");
                StringBuilder text = new StringBuilder();
                text.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "]");
                text.AppendLine(exception.ToString());
                text.AppendLine();
                File.AppendAllText(path, text.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }
}
