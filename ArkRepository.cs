using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace ArkModOrder
{
    internal sealed class ArkRepository
    {
        private sealed class LocalModRecord
        {
            public string Id { get; set; }
            public string Title { get; set; }
            public string InternalName { get; set; }
            public string DirectoryPath { get; set; }
            public string PreviewPath { get; set; }
        }

        private const int MaxBackupCount = 10;
        private const string SteamApiUrl =
            "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";

        private readonly string dataRoot;
        private readonly string cacheRoot;
        private readonly string backupRoot;
        private readonly string settingsPath;
        private readonly string metaCachePath;
        private string configPath;
        private string workshopRoot;
        private string contentModsRoot;

        public ArkRepository()
        {
            dataRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ARKModOrder");
            cacheRoot = Path.Combine(dataRoot, "cache");
            backupRoot = Path.Combine(dataRoot, "backups");
            settingsPath = Path.Combine(dataRoot, "settings.txt");
            metaCachePath = Path.Combine(cacheRoot, "mod-meta.json");
            Directory.CreateDirectory(dataRoot);
            Directory.CreateDirectory(cacheRoot);
            Directory.CreateDirectory(backupRoot);
            ServicePointManager.SecurityProtocol =
                (SecurityProtocolType)3072 | (SecurityProtocolType)768;
        }

        public string ConfigPath
        {
            get { return configPath; }
        }

        public string WorkshopRoot
        {
            get { return workshopRoot; }
        }

        public string ContentModsRoot
        {
            get { return contentModsRoot; }
        }

        public List<BackupInfo> ListBackups()
        {
            if (!Directory.Exists(backupRoot))
            {
                return new List<BackupInfo>();
            }
            return new DirectoryInfo(backupRoot)
                .GetFiles("GameUserSettings-*.ini")
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .Select(file => new BackupInfo
                {
                    FileName = file.Name,
                    BackupTime = file.LastWriteTime,
                    FileSize = file.Length
                })
                .ToList();
        }

        public void DeleteBackup(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                !string.Equals(
                    Path.GetFileName(fileName),
                    fileName,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException("备份文件名无效。");
            }
            string path = Path.Combine(backupRoot, fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("备份文件不存在。", path);
            }
            File.Delete(path);
        }

        public void SetConfigPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                throw new FileNotFoundException("没有找到 GameUserSettings.ini。", path);
            }
            configPath = Path.GetFullPath(path);
            workshopRoot = FindWorkshopRoot(configPath);
            contentModsRoot = FindContentModsRoot(configPath);
            SaveLastConfigPath(configPath);
        }

        public LoadResult Load(bool forceMetadataRefresh)
        {
            if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
            {
                configPath = FindConfigPath();
            }
            if (string.IsNullOrWhiteSpace(configPath))
            {
                throw new FileNotFoundException(
                    "没有找到方舟的 GameUserSettings.ini。请手动选择配置文件。");
            }

            workshopRoot = FindWorkshopRoot(configPath);
            contentModsRoot = FindContentModsRoot(configPath);
            SaveLastConfigPath(configPath);
            ConfigDocument document = ReadConfigDocument(configPath);
            List<string> workshopIds = ListInstalledIds(workshopRoot);
            Dictionary<string, LocalModRecord> localMods =
                ScanLocalMods(contentModsRoot);
            List<string> localIds = localMods.Keys
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                .ToList();
            HashSet<string> workshopSet = new HashSet<string>(
                workshopIds,
                StringComparer.OrdinalIgnoreCase);
            HashSet<string> localSet = new HashSet<string>(
                localIds,
                StringComparer.OrdinalIgnoreCase);
            List<string> allIds = UniqueIds(
                document.ActiveIds.Concat(localIds).Concat(workshopIds));
            Dictionary<string, ModCacheEntry> cache = LoadMetaCache();
            string warning = string.Empty;

            List<string> refreshIds = workshopIds.Where(
                id => forceMetadataRefresh || NeedsRefresh(cache, id)).ToList();
            if (refreshIds.Count > 0)
            {
                try
                {
                    FetchSteamMetadata(refreshIds, cache);
                    SaveMetaCache(cache);
                }
                catch (Exception ex)
                {
                    warning = "Steam 元数据获取失败，当前使用本地缓存或内部名称：" +
                        ex.Message;
                }
            }

            List<ModInfo> mods = new List<ModInfo>();
            foreach (string id in allIds)
            {
                ModCacheEntry entry;
                cache.TryGetValue(id, out entry);
                LocalModRecord local;
                localMods.TryGetValue(id, out local);
                string internalName = local != null
                    ? local.InternalName
                    : ReadInternalTitle(workshopRoot, id);
                ModInfo mod = new ModInfo();
                mod.Id = id;
                if (local != null && !string.IsNullOrWhiteSpace(local.Title))
                {
                    mod.Title = local.Title;
                }
                else if (entry != null && !string.IsNullOrWhiteSpace(entry.Title))
                {
                    mod.Title = entry.Title;
                }
                else
                {
                    mod.Title = !string.IsNullOrWhiteSpace(internalName)
                        ? internalName
                        : "模组 " + id;
                }
                mod.Description = entry != null ? entry.Description : string.Empty;
                mod.PreviewUrl = entry != null ? entry.PreviewUrl : string.Empty;
                mod.Subscriptions = entry != null ? entry.Subscriptions : 0;
                mod.InternalName = internalName;
                mod.LocalInstalled = localSet.Contains(id);
                mod.WorkshopInstalled = workshopSet.Contains(id);
                mod.Installed = mod.LocalInstalled || mod.WorkshopInstalled;
                mod.PreviewPath = EnsurePreview(
                    workshopRoot,
                    contentModsRoot,
                    id,
                    mod.PreviewUrl);
                mods.Add(mod);
            }

            LoadResult result = new LoadResult();
            result.ConfigPath = configPath;
            result.WorkshopRoot = workshopRoot;
            result.ContentModsRoot = contentModsRoot;
            result.ActiveIds = document.ActiveIds;
            result.Mods = mods;
            result.Warning = warning;
            return result;
        }

        public string WriteActiveMods(List<string> activeIds)
        {
            ConfigDocument document = ReadConfigDocument(configPath);
            List<string> normalized = UniqueIds(activeIds);
            string currentWorkshopRoot = FindWorkshopRoot(document.Path);
            string currentContentModsRoot = FindContentModsRoot(document.Path);
            HashSet<string> installed = new HashSet<string>(
                ListInstalledIds(currentWorkshopRoot),
                StringComparer.OrdinalIgnoreCase);
            foreach (string localId in ScanLocalMods(currentContentModsRoot).Keys)
            {
                installed.Add(localId);
            }
            List<string> unknown = normalized.Where(id => !installed.Contains(id)).ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidOperationException(
                    "以下模组尚未安装，无法启用：" + string.Join(", ", unknown));
            }
            if (SameIds(normalized, document.ActiveIds))
            {
                return string.Empty;
            }

            string newLine = "ActiveMods=" + string.Join(",", normalized);
            string updated = new Regex(
                @"(?m)^ActiveMods=[^\r\n]*").Replace(
                    document.Text,
                    newLine,
                    1);
            if (updated == document.Text)
            {
                return string.Empty;
            }

            string backupPath = CreateBackup(document);
            Encoding encoding = document.IsUtf16
                ? Encoding.Unicode
                : Encoding.UTF8;
            byte[] bytes = encoding.GetBytes(updated);
            string tempPath = document.Path + ".ark-mod-order-" +
                Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(tempPath, bytes);
            try
            {
                try
                {
                    File.Replace(tempPath, document.Path, null, true);
                }
                catch
                {
                    File.Copy(tempPath, document.Path, true);
                    File.Delete(tempPath);
                }
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {
                    }
                }
            }
            PruneBackups();
            return backupPath;
        }

        private static bool SameIds(List<string> left, List<string> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }
            for (int index = 0; index < left.Count; index++)
            {
                if (!string.Equals(
                    left[index],
                    right[index],
                    StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool NeedsRefresh(
            Dictionary<string, ModCacheEntry> cache,
            string id)
        {
            ModCacheEntry entry;
            if (!cache.TryGetValue(id, out entry))
            {
                return true;
            }
            return entry.FetchedAt == DateTime.MinValue ||
                DateTime.UtcNow - entry.FetchedAt.ToUniversalTime() >
                TimeSpan.FromHours(24);
        }

        private string FindConfigPath()
        {
            string environmentPath = Environment.GetEnvironmentVariable(
                "ARK_MOD_ORDER_CONFIG");
            if (!string.IsNullOrWhiteSpace(environmentPath) &&
                File.Exists(environmentPath))
            {
                return Path.GetFullPath(environmentPath);
            }

            string lastPath = ReadLastConfigPath();
            if (!string.IsNullOrWhiteSpace(lastPath) && File.Exists(lastPath))
            {
                return lastPath;
            }

            List<string> steamRoots = FindSteamRoots();
            foreach (string root in steamRoots)
            {
                string candidate = Path.Combine(
                    root,
                    "steamapps",
                    "common",
                    "ARK",
                    "ShooterGame",
                    "Saved",
                    "Config",
                    "WindowsNoEditor",
                    "GameUserSettings.ini");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                {
                    continue;
                }
                string[] relativeCandidates = new string[]
                {
                    @"SteamLibrary\steamapps\common\ARK\ShooterGame\Saved\Config\WindowsNoEditor\GameUserSettings.ini",
                    @"Steam\steamapps\common\ARK\ShooterGame\Saved\Config\WindowsNoEditor\GameUserSettings.ini",
                    @"Program Files (x86)\Steam\steamapps\common\ARK\ShooterGame\Saved\Config\WindowsNoEditor\GameUserSettings.ini",
                    @"Program Files\Steam\steamapps\common\ARK\ShooterGame\Saved\Config\WindowsNoEditor\GameUserSettings.ini"
                };
                foreach (string relative in relativeCandidates)
                {
                    string candidate = Path.Combine(
                        drive.RootDirectory.FullName,
                        relative);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }

        private static List<string> FindSteamRoots()
        {
            List<string> roots = new List<string>();
            string steamPath = null;
            try
            {
                steamPath = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Valve\Steam",
                    "SteamPath",
                    null) as string;
            }
            catch
            {
            }
            if (!string.IsNullOrWhiteSpace(steamPath))
            {
                roots.Add(steamPath.Replace('/', '\\'));
            }

            roots.Add(@"C:\Program Files (x86)\Steam");
            roots.Add(@"C:\Program Files\Steam");
            List<string> result = new List<string>();
            foreach (string root in roots)
            {
                if (!string.IsNullOrWhiteSpace(root) &&
                    Directory.Exists(root) &&
                    !result.Contains(root, StringComparer.OrdinalIgnoreCase))
                {
                    result.Add(root);
                }

                string libraryFile = Path.Combine(
                    root,
                    "steamapps",
                    "libraryfolders.vdf");
                if (!File.Exists(libraryFile))
                {
                    continue;
                }
                string content = File.ReadAllText(libraryFile);
                MatchCollection pathMatches = Regex.Matches(
                    content,
                    "\"path\"\\s+\"([^\"]+)\"",
                    RegexOptions.IgnoreCase);
                foreach (Match match in pathMatches)
                {
                    AddLibraryRoot(result, match.Groups[1].Value);
                }
                if (pathMatches.Count == 0)
                {
                    MatchCollection legacyMatches = Regex.Matches(
                        content,
                        "\"\\d+\"\\s+\"([^\"]+)\"");
                    foreach (Match match in legacyMatches)
                    {
                        AddLibraryRoot(result, match.Groups[1].Value);
                    }
                }
            }
            return result;
        }

        private static void AddLibraryRoot(List<string> roots, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }
            string normalized = path.Replace("\\\\", "\\").Replace('/', '\\');
            if (Directory.Exists(normalized) &&
                !roots.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            {
                roots.Add(normalized);
            }
        }

        private static string FindWorkshopRoot(string gameConfigPath)
        {
            if (string.IsNullOrWhiteSpace(gameConfigPath))
            {
                return null;
            }
            int index = gameConfigPath.IndexOf(
                @"\steamapps\",
                StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return null;
            }
            string steamApps = gameConfigPath.Substring(
                0,
                index + @"\steamapps\".Length);
            string root = Path.Combine(
                steamApps,
                "workshop",
                "content",
                "346110");
            return Directory.Exists(root) ? root : null;
        }

        private static string FindContentModsRoot(string gameConfigPath)
        {
            if (string.IsNullOrWhiteSpace(gameConfigPath))
            {
                return null;
            }
            string normalized = gameConfigPath.Replace('/', '\\');
            string marker = @"\ShooterGame\";
            int index = normalized.IndexOf(
                marker,
                StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return null;
            }
            string shooterGameRoot = normalized.Substring(
                0,
                index + @"\ShooterGame".Length);
            string root = Path.Combine(shooterGameRoot, "Content", "Mods");
            return Directory.Exists(root) ? root : null;
        }

        private static ConfigDocument ReadConfigDocument(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            bool hasUtf16Bom = bytes.Length >= 2 &&
                bytes[0] == 0xFF &&
                bytes[1] == 0xFE;
            bool hasUtf8Bom = bytes.Length >= 3 &&
                bytes[0] == 0xEF &&
                bytes[1] == 0xBB &&
                bytes[2] == 0xBF;
            bool isUtf16 = hasUtf16Bom || LooksLikeUtf16(bytes);
            Encoding encoding = isUtf16 ? Encoding.Unicode : Encoding.UTF8;
            string text = encoding.GetString(bytes);
            Match match = Regex.Match(text, @"(?m)^ActiveMods=([^\r\n]*)");
            if (!match.Success)
            {
                throw new InvalidDataException(
                    "GameUserSettings.ini 中没有找到 ActiveMods 行。");
            }

            ConfigDocument document = new ConfigDocument();
            document.Path = path;
            document.Bytes = bytes;
            document.Text = text;
            document.ActiveIds = ParseIds(match.Groups[1].Value);
            document.IsUtf16 = isUtf16;
            document.HasBom = hasUtf16Bom || hasUtf8Bom;
            return document;
        }

        private static bool LooksLikeUtf16(byte[] bytes)
        {
            int sampleLength = Math.Min(bytes.Length, 4096);
            if (sampleLength < 8)
            {
                return false;
            }
            int zeros = 0;
            int sampled = 0;
            for (int index = 1; index < sampleLength; index += 2)
            {
                sampled++;
                if (bytes[index] == 0)
                {
                    zeros++;
                }
            }
            return sampled > 0 && zeros > sampled / 3;
        }

        private static List<string> ParseIds(string value)
        {
            return value.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(item => item.Trim())
                .Where(IsValidModId)
                .ToList();
        }

        private static List<string> UniqueIds(IEnumerable<string> values)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> result = new List<string>();
            foreach (string value in values)
            {
                string id = (value ?? string.Empty).Trim();
                if (IsValidModId(id) && seen.Add(id))
                {
                    result.Add(id);
                }
            }
            return result;
        }

        private static List<string> ListInstalledIds(string root)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                return new List<string>();
            }
            return Directory.GetDirectories(root)
                .Select(Path.GetFileName)
                .Where(IsValidModId)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        private static bool IsValidModId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                Regex.IsMatch(id, @"^[A-Za-z0-9_.-]+$");
        }

        private static Dictionary<string, LocalModRecord> ScanLocalMods(string root)
        {
            Dictionary<string, LocalModRecord> result =
                new Dictionary<string, LocalModRecord>(
                    StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                return result;
            }

            foreach (string modFile in Directory.GetFiles(root, "*.mod"))
            {
                string id = Path.GetFileNameWithoutExtension(modFile);
                if (!IsValidModId(id))
                {
                    continue;
                }
                string directory = Path.Combine(root, id);
                if (!Directory.Exists(directory))
                {
                    continue;
                }

                LocalModRecord record = new LocalModRecord();
                record.Id = id;
                record.DirectoryPath = directory;
                record.Title = ReadModFileTitle(modFile);
                record.InternalName = ReadInternalTitle(root, id);
                string preview = Path.Combine(directory, "preview.jpg");
                record.PreviewPath = File.Exists(preview) ? preview : null;
                result[id] = record;
            }
            return result;
        }

        private static string ReadModFileTitle(string modFilePath)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(modFilePath);
                if (bytes.Length < 12)
                {
                    return string.Empty;
                }
                int length = BitConverter.ToInt32(bytes, 8);
                if (length <= 0 || length > 4096 || 12 + length > bytes.Length)
                {
                    return string.Empty;
                }
                string title = Encoding.UTF8.GetString(bytes, 12, length)
                    .Trim('\0', ' ', '\r', '\n', '\t');
                if (string.IsNullOrWhiteSpace(title) ||
                    title.Any(char.IsControl))
                {
                    return string.Empty;
                }
                return title;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string ReadInternalTitle(string workshopRoot, string id)
        {
            if (string.IsNullOrWhiteSpace(workshopRoot))
            {
                return string.Empty;
            }
            string path = Path.Combine(workshopRoot, id, "mod.info");
            if (!File.Exists(path))
            {
                return string.Empty;
            }
            string raw = Encoding.ASCII.GetString(File.ReadAllBytes(path));
            MatchCollection matches = Regex.Matches(
                raw,
                @"[A-Za-z0-9_ .&+\-]{3,}");
            foreach (Match match in matches)
            {
                string value = match.Value.Trim();
                if (value != id &&
                    !Regex.IsMatch(
                        value,
                        "^(ModType|Version|GUID|PrimalGameData|GameModBaseAsset)$",
                        RegexOptions.IgnoreCase))
                {
                    return value;
                }
            }
            return string.Empty;
        }

        private Dictionary<string, ModCacheEntry> LoadMetaCache()
        {
            if (!File.Exists(metaCachePath))
            {
                return new Dictionary<string, ModCacheEntry>(
                    StringComparer.OrdinalIgnoreCase);
            }
            try
            {
                JavaScriptSerializer serializer = NewSerializer();
                Dictionary<string, ModCacheEntry> cache =
                    serializer.DeserializeObject(
                        File.ReadAllText(metaCachePath, Encoding.UTF8))
                    as Dictionary<string, ModCacheEntry>;
                if (cache == null)
                {
                    return new Dictionary<string, ModCacheEntry>(
                        StringComparer.OrdinalIgnoreCase);
                }
                return new Dictionary<string, ModCacheEntry>(
                    cache,
                    StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new Dictionary<string, ModCacheEntry>(
                    StringComparer.OrdinalIgnoreCase);
            }
        }

        private void SaveMetaCache(Dictionary<string, ModCacheEntry> cache)
        {
            JavaScriptSerializer serializer = NewSerializer();
            File.WriteAllText(
                metaCachePath,
                serializer.Serialize(cache),
                new UTF8Encoding(false));
        }

        private static void FetchSteamMetadata(
            List<string> ids,
            Dictionary<string, ModCacheEntry> cache)
        {
            StringBuilder body = new StringBuilder();
            body.Append("itemcount=");
            body.Append(Uri.EscapeDataString(ids.Count.ToString(
                CultureInfo.InvariantCulture)));
            for (int index = 0; index < ids.Count; index++)
            {
                body.Append("&publishedfileids[");
                body.Append(index);
                body.Append("]=");
                body.Append(Uri.EscapeDataString(ids[index]));
            }
            byte[] requestBytes = Encoding.UTF8.GetBytes(body.ToString());
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(SteamApiUrl);
            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";
            request.UserAgent = "ARK-Mod-Order-Native/1.1";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 20000;
            using (Stream stream = request.GetRequestStream())
            {
                stream.Write(requestBytes, 0, requestBytes.Length);
            }

            string json;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (StreamReader reader = new StreamReader(
                response.GetResponseStream(),
                Encoding.UTF8))
            {
                json = reader.ReadToEnd();
            }

            JavaScriptSerializer serializer = NewSerializer();
            Dictionary<string, object> root =
                serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null || !root.ContainsKey("response"))
            {
                throw new InvalidDataException("Steam API 返回格式异常。");
            }
            Dictionary<string, object> responseData =
                root["response"] as Dictionary<string, object>;
            object detailsObject = responseData != null &&
                responseData.ContainsKey("publishedfiledetails")
                ? responseData["publishedfiledetails"]
                : null;
            object[] details = detailsObject as object[];
            if (details == null)
            {
                return;
            }

            foreach (object itemObject in details)
            {
                Dictionary<string, object> item =
                    itemObject as Dictionary<string, object>;
                if (item == null ||
                    Convert.ToInt32(Value(item, "result"), CultureInfo.InvariantCulture) != 1)
                {
                    continue;
                }
                string id = StringValue(item, "publishedfileid");
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }
                ModCacheEntry entry = new ModCacheEntry();
                entry.Id = id;
                entry.Title = StringValue(item, "title");
                entry.Description = StringValue(item, "description");
                entry.PreviewUrl = StringValue(item, "preview_url");
                entry.Subscriptions = Convert.ToInt32(
                    Value(item, "subscriptions"),
                    CultureInfo.InvariantCulture);
                entry.TimeUpdated = Convert.ToInt64(
                    Value(item, "time_updated"),
                    CultureInfo.InvariantCulture);
                entry.FetchedAt = DateTime.UtcNow;
                cache[id] = entry;
            }
        }

        private static object Value(Dictionary<string, object> item, string key)
        {
            object value;
            return item.TryGetValue(key, out value) ? value : null;
        }

        private static string StringValue(
            Dictionary<string, object> item,
            string key)
        {
            object value = Value(item, key);
            return value == null
                ? string.Empty
                : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private string EnsurePreview(
            string workshopRoot,
            string localModsRoot,
            string id,
            string previewUrl)
        {
            if (!string.IsNullOrWhiteSpace(localModsRoot))
            {
                string localPreview = Path.Combine(
                    localModsRoot,
                    id,
                    "preview.jpg");
                if (File.Exists(localPreview))
                {
                    return localPreview;
                }
            }

            string cachedPath = Path.Combine(cacheRoot, id + ".jpg");
            FileInfo cached = new FileInfo(cachedPath);
            if (cached.Exists && cached.Length > 128)
            {
                return cachedPath;
            }

            if (!string.IsNullOrWhiteSpace(workshopRoot))
            {
                string workshopPreview = Path.Combine(
                    workshopRoot,
                    id,
                    "preview.jpg");
                if (File.Exists(workshopPreview))
                {
                    return workshopPreview;
                }
            }

            if (string.IsNullOrWhiteSpace(previewUrl))
            {
                return null;
            }
            try
            {
                byte[] bytes = DownloadBytes(previewUrl, 15000);
                if (bytes.Length > 128)
                {
                    File.WriteAllBytes(cachedPath, bytes);
                    return cachedPath;
                }
            }
            catch
            {
            }
            return null;
        }

        private static byte[] DownloadBytes(string url, int timeout)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "ARK-Mod-Order-Native/1.1";
            request.Timeout = timeout;
            request.ReadWriteTimeout = timeout + 5000;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (MemoryStream memory = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    memory.Write(buffer, 0, read);
                }
                return memory.ToArray();
            }
        }

        private static JavaScriptSerializer NewSerializer()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 16 * 1024 * 1024;
            return serializer;
        }

        private string CreateBackup(ConfigDocument document)
        {
            string fileName = "GameUserSettings-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) +
                ".ini";
            string path = Path.Combine(backupRoot, fileName);
            File.WriteAllBytes(path, document.Bytes);
            return path;
        }

        private void PruneBackups()
        {
            FileInfo[] files = new DirectoryInfo(backupRoot)
                .GetFiles("GameUserSettings-*.ini")
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .ToArray();
            for (int index = MaxBackupCount; index < files.Length; index++)
            {
                try
                {
                    files[index].Delete();
                }
                catch
                {
                }
            }
        }

        private string ReadLastConfigPath()
        {
            try
            {
                return File.Exists(settingsPath)
                    ? File.ReadAllText(settingsPath, Encoding.UTF8).Trim()
                    : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private void SaveLastConfigPath(string path)
        {
            try
            {
                File.WriteAllText(settingsPath, path, new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }
}
