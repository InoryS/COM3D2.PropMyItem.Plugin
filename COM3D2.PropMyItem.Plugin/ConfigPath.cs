using System.IO;
using BepInEx;

namespace COM3D2.PropMyItem.Plugin;

/// <summary>
///     配置文件定位：统一放在 BepInEx 的配置目录下。
///     旧版本写在 Sybaris\UnityInjector\Config 里，但是都迁移了，你不把这个也迁移了是何意味
///     该目录不存在时写文件会抛 DirectoryNotFoundException（被 catch 吞掉），
///     结果是设置、收藏、颜色锁定全都无法持久化。
/// </summary>
internal static class ConfigPath
{
    public static string Resolve(string fileName)
    {
        var dir = Paths.ConfigPath;
        if (string.IsNullOrEmpty(dir)) dir = Directory.GetCurrentDirectory();

        try
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
        catch
        {
            // 建不出来就交给调用方的 try/catch 处理
        }

        return Path.Combine(dir, fileName);
    }

    public static string ResolveCache(string fileName)
    {
        var dir = Paths.CachePath;
        if (string.IsNullOrEmpty(dir))
            dir = Path.Combine(Path.Combine(Directory.GetCurrentDirectory(), "BepInEx"), "cache");

        try
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
        catch
        {
            // Leave path access errors to the cache reader or writer.
        }

        return Path.Combine(dir, fileName);
    }
}
