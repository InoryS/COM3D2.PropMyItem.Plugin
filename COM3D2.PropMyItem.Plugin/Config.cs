using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Xml.Serialization;

namespace COM3D2.PropMyItem.Plugin;

// 名字不能叫 Config：PropMyItem 继承的 BaseUnityPlugin 有一个 ConfigFile Config 属性，
// 在 PropMyItem 内部写 Config.Instance 会绑定到那个属性而不是本类型，编译不过。
// XmlRoot 保持根元素名不变，老的 PropMyItem.xml 仍然能读。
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

    public List<SMenuInfo> MenuItems { get; set; } = new();

    /// <summary>
    ///     菜单缓存的版本号。解析/图标逻辑一变就要 +1，否则旧缓存里的空 IconName
    ///     会被一直继承下去，界面就永久缺图标（而且查不出原因）。
    /// </summary>
    public int MenuCacheVersion { get; set; }

    public static PluginConfig Instance => Singleton.Value;

    private static PluginConfig ReadConfig()
    {
        ReadThread = Thread.CurrentThread.ManagedThreadId;
        var path = ConfigPath.Resolve("PropMyItem.xml");
        var config = new PluginConfig();
        config.SetDefault();
        if (File.Exists(path)) config.Load(path);
        else config.Save();
        return config;
    }

    public void Load(string filePath)
    {
        try
        {
            var xmlSerializer = new XmlSerializer(typeof(PluginConfig));
            using (var streamReader = new StreamReader(filePath, new UTF8Encoding(false)))
            {
                var start = Stopwatch.GetTimestamp();
                var config = (PluginConfig)xmlSerializer.Deserialize(streamReader);
                if (ReadTime == "none") ReadTime = MenuLoadStats.Ms(Stopwatch.GetTimestamp() - start);
                TargetBGList.Clear();
                TargetBGList.AddRange(config.TargetBGList.ToArray());
                MenuItems = config.MenuItems;
                MenuCacheVersion = config.MenuCacheVersion;
            }
        }
        catch (Exception)
        {
            SetDefault();
        }
    }

    public void SetDefault()
    {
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
        try
        {
            var xmlSerializer = new XmlSerializer(typeof(PluginConfig));
            using var streamWriter = new StreamWriter(filePath, false, new UTF8Encoding(false));
            xmlSerializer.Serialize(streamWriter, this);
        }
        catch (Exception value)
        {
            PropMyItem.Log.LogMessage(value);
        }
    }
}