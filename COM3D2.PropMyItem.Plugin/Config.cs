using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Serialization;

namespace COM3D2.PropMyItem.Plugin;

// 名字不能叫 Config：PropMyItem 继承的 BaseUnityPlugin 有一个 ConfigFile Config 属性，
// 在 PropMyItem 内部写 Config.Instance 会绑定到那个属性而不是本类型，编译不过。
// Keep TargetBGList in XML while menu metadata lives in BepInEx/cache.
[XmlRoot("Config")]
public class PluginConfig
{
    // AutoShoesHide and the loader can request the first read on different threads.
    private static class Singleton
    {
        internal static readonly PluginConfig Value = ReadConfig();
    }

    internal static int ReadThread;
    internal static string ReadTime = "none";

    public List<string> TargetBGList { get; set; } = new();

    [XmlIgnore]
    public List<SMenuInfo> MenuItems { get; set; } = new();

    /// <summary>
    ///     菜单缓存的版本号。解析/图标逻辑一变就要 +1，否则旧缓存里的空 IconName
    ///     会被一直继承下去，界面就永久缺图标（而且查不出原因）。
    /// </summary>
    [XmlIgnore]
    public int MenuCacheVersion { get; set; }

    public static PluginConfig Instance => Singleton.Value;

    private static PluginConfig ReadConfig()
    {
        ReadThread = Thread.CurrentThread.ManagedThreadId;
        var path = ConfigPath.Resolve("PropMyItem.xml");
        var config = new PluginConfig();
        config.SetDefault();
        if (File.Exists(path))
        {
            var compactLegacyConfig = MenuCache.Exists;
            var containsLegacyMenuCache = false;
            config.Load(path, !compactLegacyConfig, out containsLegacyMenuCache);
            if (compactLegacyConfig && containsLegacyMenuCache) config.Save();
        }
        else config.Save();
        return config;
    }

    public void Load(string filePath)
    {
        Load(filePath, true, out _);
    }

    private void Load(string filePath, bool loadLegacyMenuCache, out bool containsLegacyMenuCache)
    {
        containsLegacyMenuCache = false;
        try
        {
            if (loadLegacyMenuCache)
            {
                var xmlSerializer = new XmlSerializer(typeof(LegacyConfig));
                using var streamReader = new StreamReader(filePath, new UTF8Encoding(false));
                var start = Stopwatch.GetTimestamp();
                var config = (LegacyConfig)xmlSerializer.Deserialize(streamReader);
                if (ReadTime == "none") ReadTime = MenuLoadStats.Ms(Stopwatch.GetTimestamp() - start);
                SetTargetBGList(config.TargetBGList);
                MenuItems = config.MenuItems ?? new List<SMenuInfo>();
                MenuCacheVersion = config.MenuCacheVersion;
            }
            else
            {
                var start = Stopwatch.GetTimestamp();
                var targetBGList = ReadTargetBGList(filePath, out containsLegacyMenuCache);
                if (ReadTime == "none") ReadTime = MenuLoadStats.Ms(Stopwatch.GetTimestamp() - start);
                if (targetBGList != null) SetTargetBGList(targetBGList);
                MenuItems = new List<SMenuInfo>();
                MenuCacheVersion = 0;
            }
        }
        catch (Exception)
        {
            SetDefault();
            MenuItems = new List<SMenuInfo>();
            MenuCacheVersion = 0;
        }
    }

    internal bool TryLoadMenuCache(out List<SMenuInfo> items, out string source)
    {
        if (MenuCache.TryLoad(out items))
        {
            source = "binary";
            return true;
        }

        if (!MenuCache.Exists && MenuCacheVersion == MenuCache.ContentVersion && MenuItems != null)
        {
            items = MenuItems;
            source = "xml-migration";
            return true;
        }

        items = null;
        source = MenuCache.Exists ? "invalid" : "miss";
        return false;
    }

    internal void ClearMenuCacheMigration()
    {
        MenuItems = new List<SMenuInfo>();
        MenuCacheVersion = 0;
    }

    public void SetDefault()
    {
        TargetBGList.Clear();
        try
        {
            string[] collection =
            {
                "MyRoom",
                "MyRoom_Night",
                "Shukuhakubeya_BedRoom",
                "Shukuhakubeya_BedRoom_Night",
                "Soap",
                "SMClub",
                "HeroineRoom_A1",
                "HeroineRoom_A1_night",
                "HeroineRoom_B1",
                "HeroineRoom_B1_night",
                "HeroineRoom_C1",
                "HeroineRoom_C1_night",
                "HeroineRoom_A",
                "HeroineRoom_A_night",
                "HeroineRoom_B",
                "HeroineRoom_B_night",
                "HeroineRoom_C",
                "HeroineRoom_C_night"
            };
            TargetBGList.AddRange(collection);
        }
        catch (Exception)
        {
        }
    }

    public void Save()
    {
        var filePath = ConfigPath.Resolve("PropMyItem.xml");
        Save(filePath);
    }

    public void Save(string filePath)
    {
        var temporaryPath = filePath + ".tmp";
        try
        {
            var xmlSerializer = new XmlSerializer(typeof(PluginConfig));
            using var streamWriter = new StreamWriter(temporaryPath, false, new UTF8Encoding(false));
            xmlSerializer.Serialize(streamWriter, this);
            streamWriter.Flush();
            streamWriter.Close();
            if (File.Exists(filePath)) File.Replace(temporaryPath, filePath, null);
            else File.Move(temporaryPath, filePath);
        }
        catch (Exception value)
        {
            try
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch
            {
            }

            if (PropMyItem.Log != null) PropMyItem.Log.LogMessage(value);
        }
    }

    private void SetTargetBGList(List<string> values)
    {
        TargetBGList.Clear();
        if (values != null) TargetBGList.AddRange(values);
    }

    private static List<string> ReadTargetBGList(string filePath, out bool containsLegacyMenuCache)
    {
        containsLegacyMenuCache = false;
        using var reader = XmlReader.Create(filePath);
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "TargetBGList") continue;
            var values = new List<string>();
            if (reader.IsEmptyElement)
            {
                containsLegacyMenuCache = HasLegacyMenuCache(reader);
                return values;
            }
            reader.ReadStartElement();
            while (reader.MoveToContent() == XmlNodeType.Element)
            {
                if (reader.LocalName == "string")
                    values.Add(reader.ReadElementContentAsString());
                else reader.Skip();
            }
            containsLegacyMenuCache = HasLegacyMenuCache(reader);
            return values;
        }
        return null;
    }

    private static bool HasLegacyMenuCache(XmlReader reader)
    {
        while (reader.Read())
            if (reader.NodeType == XmlNodeType.Element)
                return reader.LocalName == "MenuItems" || reader.LocalName == "MenuCacheVersion";
        return false;
    }

    [XmlRoot("Config")]
    public class LegacyConfig
    {
        public List<string> TargetBGList { get; set; } = new();
        public List<SMenuInfo> MenuItems { get; set; } = new();
        public int MenuCacheVersion { get; set; }
    }
}
