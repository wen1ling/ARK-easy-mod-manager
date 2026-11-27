using System;
using System.Collections.Generic;

namespace ArkModOrder
{
    public sealed class ModInfo
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string PreviewUrl { get; set; }
        public string PreviewPath { get; set; }
        public string InternalName { get; set; }
        public int Subscriptions { get; set; }
        public bool Installed { get; set; }
        public bool LocalInstalled { get; set; }
        public bool WorkshopInstalled { get; set; }
    }

    public sealed class ModCacheEntry
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string PreviewUrl { get; set; }
        public int Subscriptions { get; set; }
        public long TimeUpdated { get; set; }
        public DateTime FetchedAt { get; set; }
    }

    public sealed class LoadResult
    {
        public string ConfigPath { get; set; }
        public string WorkshopRoot { get; set; }
        public string ContentModsRoot { get; set; }
        public List<string> ActiveIds { get; set; }
        public List<ModInfo> Mods { get; set; }
        public string Warning { get; set; }
    }

    public sealed class BackupInfo
    {
        public string FileName { get; set; }
        public DateTime BackupTime { get; set; }
        public long FileSize { get; set; }
    }

    internal sealed class ConfigDocument
    {
        public string Path { get; set; }
        public byte[] Bytes { get; set; }
        public string Text { get; set; }
        public List<string> ActiveIds { get; set; }
        public bool IsUtf16 { get; set; }
        public bool HasBom { get; set; }
    }
}
