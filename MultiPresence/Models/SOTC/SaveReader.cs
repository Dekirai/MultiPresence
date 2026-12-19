using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MultiPresence.Models.SOTC;

internal static partial class SaveReader
{
    private const int TitleOffset = 0x000;
    private const int TitleMaxLength = 0x80;
    private const int SubTitleOffset = 0x080;
    private const int SubTitleMaxLength = 0x80;
    private const int DetailOffset = 0x100;
    private const int DetailMaxLength = 0x400;

    private static readonly char[] BidiControlChars =
    [
        '\u200E', '\u200F', '\u202A', '\u202B', '\u202C', '\u202D', '\u202E',
        '\u2066', '\u2067', '\u2068', '\u2069', '\uFEFF'
    ];

    private static string? cachedRootDir;
    private static string? cachedParamPath;
    private static DateTime cachedWriteTimeUtc;
    private static GameSnapshot? cachedSnapshot;

    public static void Reset()
    {
        cachedRootDir = null;
        cachedParamPath = null;
        cachedWriteTimeUtc = DateTime.MinValue;
        cachedSnapshot = null;
    }

    public static bool IsShadowOfTheColossusProcess(Process process, bool hasLauncherRunning)
    {
        var path = TryGetProcessPath(process);
        if (!string.IsNullOrWhiteSpace(path))
        {
            if (path.Contains("SotC", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("Colossus", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var rootDir = ResolveRootDirectoryFromExecutable(path);
            if (rootDir is not null &&
                (File.Exists(Path.Combine(rootDir, "SotC.exe")) ||
                 File.Exists(Path.Combine(rootDir, "out", "sotc-cpu.bin"))))
            {
                return true;
            }
        }

        return hasLauncherRunning;
    }

    public static GameSnapshot ReadSnapshot()
    {
        var rootDir = cachedRootDir;
        if (string.IsNullOrWhiteSpace(rootDir) || !Directory.Exists(rootDir))
        {
            rootDir = FindRootDirectory();
            cachedRootDir = rootDir;
        }

        if (string.IsNullOrWhiteSpace(rootDir))
        {
            return EmptySnapshot();
        }

        var saveDataDir = Path.Combine(rootDir, "user", "savedata");
        var paramPath = FindLatestProgressParam(saveDataDir);
        if (string.IsNullOrWhiteSpace(paramPath))
        {
            return EmptySnapshot();
        }

        var writeTimeUtc = File.GetLastWriteTimeUtc(paramPath);
        if (cachedSnapshot is not null &&
            string.Equals(cachedParamPath, paramPath, StringComparison.OrdinalIgnoreCase) &&
            cachedWriteTimeUtc == writeTimeUtc)
        {
            return cachedSnapshot;
        }

        var snapshot = ParseParamFile(paramPath);
        cachedParamPath = paramPath;
        cachedWriteTimeUtc = writeTimeUtc;
        cachedSnapshot = snapshot;
        return snapshot;
    }

    private static GameSnapshot ParseParamFile(string paramPath)
    {
        byte[] bytes;
        using (var stream = new FileStream(paramPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            bytes = new byte[stream.Length];
            var totalRead = 0;
            while (totalRead < bytes.Length)
            {
                var read = stream.Read(bytes, totalRead, bytes.Length - totalRead);
                if (read == 0)
                {
                    break;
                }

                totalRead += read;
            }
        }

        var rawTitle = ReadUtf8Field(bytes, TitleOffset, TitleMaxLength);
        var rawSubTitle = ReadUtf8Field(bytes, SubTitleOffset, SubTitleMaxLength);
        var rawDetail = ReadUtf8Field(bytes, DetailOffset, DetailMaxLength);

        if (string.IsNullOrWhiteSpace(rawTitle) && string.IsNullOrWhiteSpace(rawSubTitle) && string.IsNullOrWhiteSpace(rawDetail))
        {
            return EmptySnapshot();
        }

        var location = "Forbidden Lands";
        var progress = "";
        var difficulty = "";
        int? colossi = null;
        var isCompleted = false;

        if (!string.IsNullOrWhiteSpace(rawSubTitle))
        {
            var parts = rawSubTitle.Split(" - ", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 1 && LocalizationMap.CompletedPrefixes.Contains(parts[0]))
            {
                isCompleted = true;
                location = "All Colossi Defeated";
                colossi = 16;
                progress = "All Colossi Defeated";
                if (parts.Length >= 2)
                {
                    difficulty = TranslateDifficulty(parts[1]);
                }
            }
            else
            {
                if (parts.Length >= 1)
                {
                    location = TranslateLocation(parts[0]);
                }

                if (parts.Length >= 2)
                {
                    var normalizedPart = NormalizeDigits(parts[1]);
                    var match = DigitsRegex().Match(normalizedPart);
                    if (match.Success && int.TryParse(match.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count))
                    {
                        colossi = count;
                        progress = $"{count} Defeated";
                    }
                }

                if (parts.Length >= 3)
                {
                    difficulty = TranslateDifficulty(parts[2]);
                }
            }
        }

        var playTime = ExtractPlayTime(rawDetail);
        var isCompletedDetail = isCompleted || IsCompletedDescription(rawDetail);
        var englishDetail = playTime.Length > 0
            ? (isCompletedDetail ? $"Completed in {playTime}" : $"Played for {playTime}")
            : "";

        var subtitleParts = isCompleted
            ? new[] { location, difficulty }.Where(value => value.Length > 0)
            : new[] { location, progress, difficulty }.Where(value => value.Length > 0);
        var englishSubTitle = string.Join(" - ", subtitleParts);
        var titleId = ExtractTitleId(paramPath);

        return new GameSnapshot(
            State: "Ingame",
            Location: location,
            Colossi: colossi,
            Progress: progress,
            Difficulty: difficulty,
            PlayTime: playTime,
            SubTitle: englishSubTitle,
            Detail: englishDetail,
            TitleId: titleId);
    }

    private static string TranslateLocation(string raw)
    {
        var cleaned = raw.Trim();
        if (cleaned.Length == 0)
        {
            return "Forbidden Lands";
        }

        if (LocalizationMap.Locations.TryGetValue(cleaned, out var english))
        {
            return english;
        }

        if (LocalizationMap.CompletedPrefixes.Contains(cleaned))
        {
            return "All Colossi Defeated";
        }

        return IsAsciiText(cleaned) ? cleaned : "Forbidden Lands";
    }

    private static string TranslateDifficulty(string raw)
    {
        var cleaned = NormalizeDigits(raw.Trim());
        if (cleaned.Length == 0)
        {
            return "";
        }

        var playCountSuffix = "";
        var playCountMatch = TrailingPlayCountRegex().Match(cleaned);
        if (playCountMatch.Success)
        {
            playCountSuffix = $" ({playCountMatch.Groups[1].Value})";
            cleaned = cleaned[..playCountMatch.Index].Trim();
        }

        cleaned = cleaned
            .Replace("で倒した", "", StringComparison.Ordinal)
            .Replace("擊敗", "", StringComparison.Ordinal)
            .Replace("击败", "", StringComparison.Ordinal)
            .Replace("於", "", StringComparison.Ordinal)
            .Replace("于", "", StringComparison.Ordinal)
            .Trim();

        if (LocalizationMap.Difficulties.TryGetValue(cleaned, out var english))
        {
            return english + playCountSuffix;
        }

        foreach (var entry in LocalizationMap.Difficulties.OrderByDescending(pair => pair.Key.Length))
        {
            if (entry.Key.Length >= 3 && cleaned.Contains(entry.Key, StringComparison.OrdinalIgnoreCase))
            {
                return entry.Value + playCountSuffix;
            }
        }

        return IsAsciiText(cleaned) ? cleaned + playCountSuffix : "";
    }

    private static bool IsCompletedDescription(string rawDetail)
    {
        if (string.IsNullOrWhiteSpace(rawDetail))
        {
            return false;
        }

        foreach (var token in LocalizationMap.CompletedDescTokens)
        {
            if (token.Length > 0 && rawDetail.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string ExtractPlayTime(string detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return "";
        }

        var normalized = NormalizeDigits(detail);
        var hms = HmsPlayTimeRegex().Match(normalized);
        if (hms.Success)
        {
            return $"{hms.Groups[1].Value}h {hms.Groups[2].Value}m {hms.Groups[3].Value}s";
        }

        var colon = ColonPlayTimeRegex().Match(normalized);
        if (colon.Success)
        {
            return colon.Value.Trim();
        }

        return "";
    }

    private static string NormalizeDigits(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return "";
        }

        var builder = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            var digit = CharUnicodeInfo.GetDecimalDigitValue(ch);
            builder.Append(digit >= 0 ? (char)('0' + digit) : ch);
        }

        return builder.ToString();
    }

    private static bool IsAsciiText(string value)
    {
        foreach (var ch in value)
        {
            if (ch > 0x7E)
            {
                return false;
            }
        }

        return true;
    }

    private static string ExtractTitleId(string paramPath)
    {
        var dir = Path.GetDirectoryName(paramPath);
        while (!string.IsNullOrWhiteSpace(dir))
        {
            var name = Path.GetFileName(dir);
            if (name.StartsWith("CUSA", StringComparison.OrdinalIgnoreCase))
            {
                return name.ToUpperInvariant();
            }

            dir = Path.GetDirectoryName(dir);
        }

        return "";
    }

    private static string ReadUtf8Field(byte[] bytes, int offset, int maxLength)
    {
        if (offset >= bytes.Length)
        {
            return "";
        }

        var limit = Math.Min(bytes.Length, offset + maxLength);
        var end = offset;
        while (end < limit && bytes[end] != 0)
        {
            end++;
        }

        if (end <= offset)
        {
            return "";
        }

        var raw = Encoding.UTF8.GetString(bytes, offset, end - offset);
        return raw.Trim().Trim(BidiControlChars).Trim();
    }

    private static string? FindLatestProgressParam(string saveDataDir)
    {
        if (!Directory.Exists(saveDataDir))
        {
            return null;
        }

        string? bestPath = null;
        var bestWriteTime = DateTime.MinValue;

        try
        {
            foreach (var file in Directory.EnumerateFiles(saveDataDir, "param.bin", SearchOption.AllDirectories))
            {
                var parentDir = Path.GetFileName(Path.GetDirectoryName(file) ?? "");
                if (!parentDir.Contains("ShadowProgress", StringComparison.OrdinalIgnoreCase) ||
                    !parentDir.EndsWith(".sce_sys", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var writeTime = File.GetLastWriteTimeUtc(file);
                if (bestPath is null || writeTime > bestWriteTime)
                {
                    bestPath = file;
                    bestWriteTime = writeTime;
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return bestPath;
    }

    private static string? FindRootDirectory()
    {
        var fromProbe = FindRootDirectoryFromProcessName("bb-probe", isBinaryInBinFolder: true);
        if (!string.IsNullOrWhiteSpace(fromProbe))
        {
            return fromProbe;
        }

        return FindRootDirectoryFromProcessName("SotC", isBinaryInBinFolder: false);
    }

    private static string? FindRootDirectoryFromProcessName(string processName, bool isBinaryInBinFolder)
    {
        Process[] processes = [];
        try
        {
            processes = Process.GetProcessesByName(processName);
            foreach (var process in processes)
            {
                var path = TryGetProcessPath(process);
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                var rootDir = isBinaryInBinFolder
                    ? ResolveRootDirectoryFromExecutable(path)
                    : Path.GetDirectoryName(path);

                if (!string.IsNullOrWhiteSpace(rootDir) && Directory.Exists(Path.Combine(rootDir, "user")))
                {
                    return rootDir;
                }
            }
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }

        return null;
    }

    private static string? ResolveRootDirectoryFromExecutable(string executablePath)
    {
        var dir = Path.GetDirectoryName(executablePath);
        if (string.IsNullOrWhiteSpace(dir))
        {
            return null;
        }

        if (string.Equals(Path.GetFileName(dir), "bin", StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetDirectoryName(dir);
        }

        return dir;
    }

    private static string? TryGetProcessPath(Process process)
    {
        try
        {
            return process.HasExited ? null : process.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    private static GameSnapshot EmptySnapshot() =>
        new("Default", "", null, "", "", "", "", "", "");

    [GeneratedRegex(@"\d+", RegexOptions.CultureInvariant)]
    private static partial Regex DigitsRegex();

    [GeneratedRegex(@"(\d+)\s*h\s*(\d+)\s*m\s*(\d+)\s*s", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HmsPlayTimeRegex();

    [GeneratedRegex(@"\d+:\d{2}(?::\d{2})?", RegexOptions.CultureInvariant)]
    private static partial Regex ColonPlayTimeRegex();

    [GeneratedRegex(@"\(\s*(\d+)\s*\)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex TrailingPlayCountRegex();
}
