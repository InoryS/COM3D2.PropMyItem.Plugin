using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace COM3D2.PropMyItem.Plugin;

internal sealed class MenuLoadStats
{
    internal readonly Source Database = new();
    internal readonly Source ModMenus = new();
    internal readonly Source ModFiles = new();
    private readonly long _created = Stopwatch.GetTimestamp();
    internal long Queued;
    internal long Started;
    internal long Finished;
    internal long DatabaseWait;
    internal long DatabaseRead;
    internal bool Forced;
    internal int InvalidDatabaseMpn;
    internal int MissingIcons;
    internal int ParentIcons;
    internal int CacheEntries;
    internal string CacheSource;
    internal string Root;
    internal string PathSource;
    internal string Input;
    private readonly StringBuilder _stages = new();
    private long _stageStart;

    internal static string Ms(long ticks) => (ticks * 1000.0 / Stopwatch.Frequency).ToString("F1");

    internal void Begin() => Started = _stageStart = Stopwatch.GetTimestamp();

    internal void Mark(string name)
    {
        var now = Stopwatch.GetTimestamp();
        _stages.Append(' ').Append(name).Append('=').Append(Ms(now - _stageStart));
        _stageStart = now;
    }

    internal void MeasureInput(string[] names)
    {
        if (names == null)
        {
            Input = "null";
            return;
        }

        var ordinal = new HashSet<string>(StringComparer.Ordinal);
        var folded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Stable across Mono versions. Include the length to delimit adjacent UTF-16 names.
        ulong hash = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;
        foreach (var name in names)
        {
            ordinal.Add(name);
            folded.Add(name);
            hash = unchecked((hash ^ (uint)(name?.Length ?? -1)) * prime);
            if (name != null)
                foreach (var c in name) hash = unchecked((hash ^ c) * prime);
        }

        Input = $"{names.Length} ordinal={ordinal.Count} ignoreCase={folded.Count} ordered={hash:X16}";
    }

    internal string Summary(bool success, long start, long published)
    {
        var end = Finished == 0 ? published : Finished;
        var queued = Queued == 0 ? end : Queued;
        var started = Started == 0 ? end : Started;
        return $"[PropMyItem] LoadMenuFiles success={success} forced={Forced} root={Root} paths={PathSource} cache={CacheEntries} cacheSource={CacheSource}" +
               $" ms waitDB={Ms(DatabaseWait)} snapshot={Ms(queued - _created)} queue={Ms(started - queued)} worker={Ms(end - started)}" +
               $" mainDelay={Ms(published - end)} sinceStart={Ms(published - start)}" +
               $" xmlRead={PluginConfig.ReadTime} xmlThread={PluginConfig.ReadThread} dbRead={Ms(DatabaseRead)}" +
               $" dbInvalidMpn={InvalidDatabaseMpn} missingIcons={MissingIcons} parentIcons={ParentIcons}" +
               _stages + $" input={Input} db[{Database}] menu[{ModMenus}] mod[{ModFiles}]";
    }

    internal sealed class Source
    {
        internal int Raw;
        internal int Filtered;
        internal int Duplicates;
        internal int Hits;
        internal int Parsed;
        internal int Invalid;
        internal int Added;
        internal int OutsideMod;
        internal int Paths;
        internal int UniquePaths;
        private long _parseTicks;
        private int _errors;
        private readonly Dictionary<string, int> _types = new();
        private string _samples;

        internal MenuInfo Parse(string path, bool mod)
        {
            Parsed++;
            var start = Stopwatch.GetTimestamp();
            try
            {
                return mod ? MenuModParser.parseMod(path) : MenuModParser.ParseMenu(path);
            }
            finally
            {
                _parseTicks += Stopwatch.GetTimestamp() - start;
            }
        }

        internal void Error(string file, Exception ex)
        {
            var type = ex.GetType().Name;
            _types.TryGetValue(type, out var count);
            _types[type] = count + 1;
            if (++_errors <= 3) _samples += " " + file;
        }

        public override string ToString()
        {
            var errors = "";
            foreach (var pair in _types) errors += $" {pair.Key}={pair.Value}";
            var paths = Paths == 0 ? "" : $" paths={Paths} uniquePaths={UniquePaths} outsideMod={OutsideMod}";
            return $"raw={Raw} filtered={Filtered} dup={Duplicates} hits={Hits} parse={Parsed}" +
                   $" parseMs={Ms(_parseTicks)} invalid={Invalid} added={Added}{paths} errors={_errors}{errors}{_samples}";
        }
    }
}
