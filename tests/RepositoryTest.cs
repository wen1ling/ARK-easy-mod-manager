using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ArkModOrder;

internal static class RepositoryTest
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 1)
            {
                throw new ArgumentException("Pass the test config path.");
            }
            ArkRepository repository = new ArkRepository();
            repository.SetConfigPath(args[0]);
            LoadResult result = repository.Load(false);
            Console.WriteLine("config=" + result.ConfigPath);
            Console.WriteLine("workshop=" + result.WorkshopRoot);
            Console.WriteLine("active=" + result.ActiveIds.Count);
            Console.WriteLine("mods=" + result.Mods.Count);
            Console.WriteLine(
                "local=" +
                result.Mods.FindAll(mod => mod.LocalInstalled).Count);
            Console.WriteLine(
                "workshop=" +
                result.Mods.FindAll(mod => mod.WorkshopInstalled).Count);
            Console.WriteLine("warning=" + result.Warning);

            string unchangedBackup = repository.WriteActiveMods(
                new List<string>(result.ActiveIds));
            Console.WriteLine("unchanged_backup=" + unchangedBackup);

            List<string> changed = new List<string>(result.ActiveIds);
            if (changed.Count < 2)
            {
                throw new InvalidOperationException("Need at least two active mods.");
            }
            string first = changed[0];
            changed[0] = changed[1];
            changed[1] = first;
            string backup = repository.WriteActiveMods(changed);
            Console.WriteLine("backup=" + backup);

            byte[] bytes = File.ReadAllBytes(result.ConfigPath);
            Console.WriteLine(
                "encoding=" +
                (bytes.Length >= 2 && bytes[0] == 0xFF
                    ? "utf16"
                    : "other"));
            string text = Encoding.Unicode.GetString(bytes);
            foreach (string line in text.Split(
                new string[] { "\r\n", "\n" },
                StringSplitOptions.None))
            {
                if (line.StartsWith("ActiveMods="))
                {
                    Console.WriteLine(line);
                    break;
                }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
