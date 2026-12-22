using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DynIsland;

internal sealed class TimedLyrics
{
    private readonly List<(long Time, string Text)> lines = [];

    public TimedLyrics(string lrc)
    {
        foreach (string line in lrc.Split('\n'))
        {
            var stamps = Regex.Matches(line, @"\[(\d{1,3}):([0-5]\d)(?:[.:](\d{1,3}))?\]");
            if (stamps.Count == 0) continue;
            string text = line[(stamps[^1].Index + stamps[^1].Length)..].Trim();
            foreach (Match stamp in stamps)
            {
                long ms = int.Parse(stamp.Groups[1].Value) * 60000 + int.Parse(stamp.Groups[2].Value) * 1000
                    + int.Parse(stamp.Groups[3].Value.PadRight(3, '0'));
                lines.Add((ms, text));
            }
        }
        lines.Sort((a, b) => a.Time.CompareTo(b.Time));
    }

    public bool Available => lines.Count > 0;

    public string At(TimeSpan position)
    {
        int low = 0, high = lines.Count;
        while (low < high)
        {
            int mid = (low + high) / 2;
            if (lines[mid].Time <= position.TotalMilliseconds) low = mid + 1;
            else high = mid;
        }
        return low == 0 ? "" : lines[low - 1].Text;
    }
}

internal static class OnlineServices
{
    public const string Releases = "https://github.com/SyncronyGit/tagdynamic/releases";
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(10),
        MaxResponseContentBufferSize = 1024 * 1024,
        DefaultRequestHeaders = { { "User-Agent", "DynIsland/1.1 (+https://github.com/SyncronyGit/tagdynamic)" } }
    };

    public static async Task<TimedLyrics?> LyricsAsync(string artist, string title, TimeSpan duration, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(title)) return null;
        string url = $"https://lrclib.net/api/search?artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}";
        using var data = JsonDocument.Parse(await Client.GetStringAsync(url, token));
        TimedLyrics? best = null;
        double distance = double.MaxValue;
        foreach (var song in data.RootElement.EnumerateArray())
        {
            if (!song.TryGetProperty("syncedLyrics", out var value) || value.GetString() is not string lrc) continue;
            double delta = duration > TimeSpan.Zero ? Math.Abs(song.GetProperty("duration").GetDouble() - duration.TotalSeconds) : 0;
            if (delta >= distance || delta > 6) continue;
            var lyrics = new TimedLyrics(lrc);
            if (!lyrics.Available) continue;
            best = lyrics;
            distance = delta;
        }
        return best;
    }

    public static bool IsNewer(string? tag, Version current)
    {
        if (!Version.TryParse(tag?.TrimStart('v', 'V'), out var version)) return false;
        static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));
        return Normalize(version) > Normalize(current);
    }

    public static async Task<(string message, bool newer)> CheckAsync(CancellationToken token)
    {
        try
        {
            using var res = await Client.GetAsync("https://api.github.com/repos/SyncronyGit/tagdynamic/releases/latest", token);
            if (res.StatusCode == HttpStatusCode.NotFound) return ("No published release found.", false);
            res.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
            string? tag = doc.RootElement.GetProperty("tag_name").GetString();
            var version = typeof(OnlineServices).Assembly.GetName().Version!;
            return IsNewer(tag, version) ? ($"Version {tag} available", true) : ($"Latest release · {tag}", false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return ("Could not check GitHub. Try again later.", false); }
    }
}
