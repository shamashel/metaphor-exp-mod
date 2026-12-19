using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Scans METAPHOR.exe for every match of a CE-style pattern.
/// SharedScans only reports the first hit, which can be the wrong site on Denuvo builds.
/// </summary>
internal static class ModuleScanner
{
    private const uint MemCommit = 0x1000;
    private const uint PageNoAccess = 0x01;
    private const uint PageGuard = 0x100;

    public static List<nint> FindAll(string pattern)
    {
        var module = Process.GetCurrentProcess().MainModule
            ?? throw new InvalidOperationException("Main module missing.");

        var parsed = Parse(pattern);
        var hits = new List<nint>();
        var start = module.BaseAddress;
        var end = start + module.ModuleMemorySize;
        var cursor = start;

        while (cursor < end)
        {
            if (VirtualQuery(cursor, out var info, (nuint)Marshal.SizeOf<MemoryBasicInformation>()) == 0)
                break;

            var regionStart = info.BaseAddress;
            var regionEnd = regionStart + (nint)info.RegionSize;
            if (regionEnd <= cursor)
                break;

            var readable = info.State == MemCommit
                && (info.Protect & PageNoAccess) == 0
                && (info.Protect & PageGuard) == 0;

            if (readable)
            {
                var scanStart = cursor > regionStart ? cursor : regionStart;
                var scanEnd = regionEnd < end ? regionEnd : end;
                ScanRegion(scanStart, scanEnd, parsed, hits);
            }

            cursor = regionEnd;
        }

        return hits;
    }

    private static void ScanRegion(nint start, nint end, PatternByte[] pattern, List<nint> hits)
    {
        var length = (int)(end - start);
        if (length < pattern.Length)
            return;

        var buffer = new byte[length];
        try
        {
            Marshal.Copy(start, buffer, 0, length);
        }
        catch
        {
            return;
        }

        var last = length - pattern.Length;
        for (var i = 0; i <= last; i++)
        {
            var matched = true;
            for (var j = 0; j < pattern.Length; j++)
            {
                if (!pattern[j].Wildcard && buffer[i + j] != pattern[j].Value)
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
                hits.Add(start + i);
        }
    }

    private static PatternByte[] Parse(string pattern)
    {
        var parts = pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var parsed = new PatternByte[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i] is "??" or "?" or "*")
                parsed[i] = new PatternByte(0, true);
            else
                parsed[i] = new PatternByte(Convert.ToByte(parts[i], 16), false);
        }

        return parsed;
    }

    [DllImport("kernel32.dll")]
    private static extern nuint VirtualQuery(
        nint lpAddress,
        out MemoryBasicInformation lpBuffer,
        nuint dwLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryBasicInformation
    {
        public nint BaseAddress;
        public nint AllocationBase;
        public uint AllocationProtect;
        public nuint RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    private readonly record struct PatternByte(byte Value, bool Wildcard);
}
