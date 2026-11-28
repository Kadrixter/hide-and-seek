using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using HideAndSeek.Game.Net;
using Debug = UnityEngine.Debug;

namespace HideAndSeek.Game
{
    /// <summary>What yt-dlp says about one link (filled by a worker thread): title, length, the picture heights it really offers.</summary>
    public sealed class TvMeta
    {
        public volatile string Title;
        public volatile float Duration;
        /// <summary>Offered heights up to <see cref="TvInfo.MaxHeight"/>, ascending (H.264 ones; any codec when the video has no H.264 at all).</summary>
        public volatile int[] Heights = Array.Empty<int>();
        /// <summary>The question is answered (also when it failed: then <see cref="Heights"/> is empty).</summary>
        public volatile bool Done;
    }

    /// <summary>
    /// Lobby TV: facts about a YouTube link for the queue list and the quality choice (one yt-dlp --print per link, in the
    /// background), and the player's own picture quality (<see cref="Quality"/>, saved in the settings file). The quality
    /// is per player: every copy downloads its own file, so a weak PC / slow link can stay low while others watch 1080p.
    /// </summary>
    public static class TvInfo
    {
        public const int MaxHeight = 1080;
        private const string QualityKey = "hns.tv.quality";
        private static readonly Dictionary<string, TvMeta> All = new();
        private static readonly Regex FormatRx = new(@"\{[^{}]*\}"), HeightRx = new("\"height\":\\s*(\\d+)"), CodecRx = new("\"vcodec\":\\s*\"([^\"]*)\"");
        private static int _quality = -1;

        /// <summary>The player's wish: 0 = automatic (small and fast, at most 480p), else a height (144 .. 1080).</summary>
        public static int Quality
        {
            get
            {
                if (_quality < 0) _quality = Math.Max(0, Math.Min(MaxHeight, Prefs.GetInt(QualityKey, 0)));
                return _quality;
            }
            set
            {
                _quality = Math.Max(0, Math.Min(MaxHeight, value));
                Prefs.SetInt(QualityKey, _quality);
            }
        }

        /// <summary>
        /// The height to download <paramref name="url"/> in: 0 = automatic; the wish when the video offers it, else the
        /// nearest offered one below it (above, when there is none below); -1 while yt-dlp is still being asked.
        /// </summary>
        public static int HeightFor(string url)
        {
            int want = Quality;
            if (want == 0) return 0;
            var m = Get(url);
            if (m == null) return want;
            if (!m.Done) return -1;
            var hs = m.Heights;
            if (hs.Length == 0) return want; // unknown: yt-dlp takes the best one up to the wish
            int best = hs[0];
            foreach (int h in hs) if (h <= want) best = h;
            return best;
        }

        public static TvMeta Get(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            lock (All)
            {
                if (All.TryGetValue(url, out var m)) return m;
                m = new TvMeta();
                All[url] = m;
                new Thread(() => Run(url, m)) { IsBackground = true, Name = "TvInfo" }.Start();
                return m;
            }
        }

        private static void Run(string url, TvMeta m)
        {
            try
            {
                string ytdlp = RadioTools.YtDlp;
                if (ytdlp == null) return;
                var psi = RadioTools.Psi(ytdlp, "--no-warnings", "--no-playlist", "--skip-download", "--encoding", "utf-8",
                    "--print", "HNSD %(duration)s", "--print", "HNST %(title)s", "--print", "HNSF %(formats.:.{height,vcodec})j", "--", url);
                psi.StandardOutputEncoding = System.Text.Encoding.UTF8;
                using var p = Process.Start(psi);
                p.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Debug.Log("[Tv] info: " + e.Data); };
                p.BeginErrorReadLine();
                RadioTools.ReadLinesUntilExit(p, l =>
                {
                    string line = l.Trim();
                    if (line.StartsWith("HNSD ") && float.TryParse(line.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out float d)) m.Duration = d;
                    else if (line.StartsWith("HNST ")) m.Title = line.Substring(5).Trim();
                    else if (line.StartsWith("HNSF ")) m.Heights = ParseHeights(line);
                }, 40000);
                Debug.Log($"[Tv] info {url}: '{m.Title}' {m.Duration:0}s, offers {string.Join("/", m.Heights)}");
            }
            catch (Exception e) { Debug.Log("[Tv] info failed: " + e.Message); }
            finally { m.Done = true; }
        }

        /// <summary>The "[{height, vcodec}, ...]" list of yt-dlp -> heights with a picture, H.264 ones when there are any.</summary>
        public static int[] ParseHeights(string json)
        {
            var avc = new SortedSet<int>();
            var any = new SortedSet<int>();
            foreach (Match f in FormatRx.Matches(json ?? ""))
            {
                var h = HeightRx.Match(f.Value);
                var c = CodecRx.Match(f.Value);
                if (!h.Success || !c.Success || c.Groups[1].Value == "none") continue;
                int height = int.Parse(h.Groups[1].Value, CultureInfo.InvariantCulture);
                if (height < 100 || height > MaxHeight) continue;
                any.Add(height);
                if (c.Groups[1].Value.StartsWith("avc1", StringComparison.Ordinal)) avc.Add(height);
            }
            // Without H.264 the picture is re-encoded on this PC: only the small ones are worth offering.
            if (avc.Count == 0) any.RemoveWhere(x => x > 480);
            var set = avc.Count > 0 ? avc : any;
            var arr = new int[set.Count];
            set.CopyTo(arr);
            return arr;
        }
    }
}
