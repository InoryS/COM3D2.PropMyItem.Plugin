using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace COM3D2.PropMyItem.Plugin;

internal static class MenuCache
{
    private static readonly byte[] Signature = Encoding.ASCII.GetBytes("PMIC");
    private const int FileFormatVersion = 1;
    internal const int ContentVersion = 2;
    private const int MaxEntries = 1000000;

    internal static string FilePath => ConfigPath.ResolveCache("PropMyItem.menu-cache.bin");

    internal static bool Exists => File.Exists(FilePath);

    internal static bool TryLoad(out List<SMenuInfo> items)
    {
        items = null;
        var path = FilePath;
        if (!File.Exists(path)) return false;

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536,
                FileOptions.SequentialScan);
            using var reader = new BinaryReader(stream);
            var signature = reader.ReadBytes(Signature.Length);
            if (signature.Length != Signature.Length) return false;
            for (var i = 0; i < Signature.Length; i++)
                if (signature[i] != Signature[i]) return false;
            if (reader.ReadInt32() != FileFormatVersion || reader.ReadInt32() != ContentVersion) return false;

            var count = reader.ReadInt32();
            if (count < 0 || count > MaxEntries) return false;

            var loaded = new List<SMenuInfo>(count);
            for (var i = 0; i < count; i++)
            {
                var mpnValue = reader.ReadInt32();
                var itemName = reader.ReadString();
                var fileName = reader.ReadString();
                var iconName = reader.ReadString();
                var priority = reader.ReadSingle();
                var colorSetMpnValue = reader.ReadInt32();
                var colorSetMenuName = reader.ReadString();
                if (!Enum.IsDefined(typeof(MPN), mpnValue) || !Enum.IsDefined(typeof(MPN), colorSetMpnValue))
                    return false;

                loaded.Add(new SMenuInfo
                {
                    MPN = (MPN)mpnValue,
                    ItemName = itemName,
                    FileName = fileName,
                    IconName = iconName,
                    Priority = priority,
                    ColorSetMPN = (MPN)colorSetMpnValue,
                    ColorSetMenuName = colorSetMenuName
                });
            }

            if (stream.Position != stream.Length) return false;
            items = loaded;
            return true;
        }
        catch (Exception error)
        {
            if (PropMyItem.Log != null) PropMyItem.Log.LogWarning($"[PropMyItem] Menu cache read failed: {error.Message}");
            return false;
        }
    }

    internal static bool TrySave(List<SMenuInfo> items)
    {
        var path = FilePath;
        var temporaryPath = path + ".tmp";
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536,
                       FileOptions.SequentialScan))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Signature);
                writer.Write(FileFormatVersion);
                writer.Write(ContentVersion);
                writer.Write(items.Count);
                foreach (var item in items)
                {
                    writer.Write((int)item.MPN);
                    writer.Write(item.ItemName ?? string.Empty);
                    writer.Write(item.FileName ?? string.Empty);
                    writer.Write(item.IconName ?? string.Empty);
                    writer.Write(item.Priority);
                    writer.Write((int)item.ColorSetMPN);
                    writer.Write(item.ColorSetMenuName ?? string.Empty);
                }
                writer.Flush();
                stream.Flush();
            }

            if (File.Exists(path)) File.Replace(temporaryPath, path, null);
            else File.Move(temporaryPath, path);
            return true;
        }
        catch (Exception error)
        {
            try
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch
            {
            }

            if (PropMyItem.Log != null) PropMyItem.Log.LogError($"[PropMyItem] Menu cache write failed: {error}");
            return false;
        }
    }
}
