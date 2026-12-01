using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>HTTP routes of the live view (see LiveView/README.md for the list).</summary>
    static class LiveViewRoutes
    {
        public static void Handle(HttpListenerContext ctx)
        {
            var q = ctx.Request.QueryString;
            string path = ctx.Request.Url.AbsolutePath.TrimEnd('/');
            switch (path)
            {
                case "":
                    StaticFile(ctx, "index.html");
                    return;
                case "/frame.jpg":
                    LiveViewServer.Send(ctx, 200, "image/jpeg", LiveViewRender.Jpeg(Pose(q), Int(q, "w", 960), Int(q, "h", 540), Int(q, "q", 70)));
                    return;
                case "/targets":
                    LiveViewServer.Json(ctx, LiveViewTargets.ListJson());
                    return;
                case "/status":
                    LiveViewServer.Json(ctx, LiveViewTargets.StatusJson());
                    return;
                case "/open":
                    LiveViewTargets.Open(q["id"]);
                    LiveViewServer.Json(ctx, LiveViewTargets.StatusJson());
                    return;
                case "/reload":
                    LiveViewTargets.Reload();
                    LiveViewServer.Json(ctx, LiveViewTargets.StatusJson());
                    return;
                case "/pick":
                {
                    var hit = LiveViewPick.Pick(LiveViewRender.Ray(Pose(q), Float(q, "x", 0.5f), Float(q, "y", 0.5f), Float(q, "aspect", 16f / 9f)));
                    LiveViewServer.Json(ctx, hit == null ? "{\"hit\":false}" : hit.ToJson(q["path"]));
                    return;
                }
                case "/marks":
                    LiveViewServer.Json(ctx, LiveViewMarks.ReadJson());
                    return;
                case "/mark":
                    LiveViewServer.Json(ctx, LiveViewMarks.Add(Pose(q), Float(q, "x", 0.5f), Float(q, "y", 0.5f), Float(q, "aspect", 16f / 9f), q["path"], LiveViewServer.Body(ctx)));
                    return;
                case "/mark/delete":
                    LiveViewMarks.Delete(q["id"]);
                    LiveViewServer.Json(ctx, LiveViewMarks.ReadJson());
                    return;
                case "/mark/edit":
                    LiveViewMarks.Edit(q["id"], q["status"], ctx.Request.HttpMethod == "POST" ? LiveViewServer.Body(ctx) : null);
                    LiveViewServer.Json(ctx, LiveViewMarks.ReadJson());
                    return;
            }
            if (path.StartsWith("/marks/") && path.EndsWith(".jpg"))
            {
                string f = Path.Combine(LiveViewMarks.Dir, Path.GetFileName(path));
                if (File.Exists(f)) { LiveViewServer.Send(ctx, 200, "image/jpeg", File.ReadAllBytes(f)); return; }
            }
            if (path.StartsWith("/web/")) { StaticFile(ctx, path.Substring(5)); return; }
            LiveViewServer.Send(ctx, 404, "text/plain", Encoding.UTF8.GetBytes("404"));
        }

        static void StaticFile(HttpListenerContext ctx, string name)
        {
            string web = Path.Combine(LiveViewServer.Root, "web");
            string f = Path.GetFullPath(Path.Combine(web, name));
            if (!f.StartsWith(web) || !File.Exists(f)) { LiveViewServer.Send(ctx, 404, "text/plain", Encoding.UTF8.GetBytes("404")); return; }
            string ext = Path.GetExtension(f).ToLowerInvariant();
            string type = ext == ".html" ? "text/html; charset=utf-8" : ext == ".js" ? "text/javascript; charset=utf-8"
                : ext == ".css" ? "text/css; charset=utf-8" : ext == ".png" ? "image/png" : "application/octet-stream";
            LiveViewServer.Send(ctx, 200, type, File.ReadAllBytes(f));
        }

        public static CamPose Pose(System.Collections.Specialized.NameValueCollection q) => new CamPose
        {
            Pos = new Vector3(Float(q, "px", 0f), Float(q, "py", 2f), Float(q, "pz", -6f)),
            Yaw = Float(q, "yaw", 0f),
            Pitch = Float(q, "pitch", 10f),
            Fov = Float(q, "fov", 60f),
            Light = (int)Float(q, "light", 1f),
        };

        public static float Float(System.Collections.Specialized.NameValueCollection q, string k, float d) =>
            float.TryParse(q[k], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && !float.IsNaN(v) ? v : d;

        static int Int(System.Collections.Specialized.NameValueCollection q, string k, int d) =>
            int.TryParse(q[k], out int v) ? v : d;
    }

    public struct CamPose
    {
        public Vector3 Pos;
        public float Yaw, Pitch, Fov;
        /// <summary>0 = as in the game, 1 = a flashlight on the camera, 2 = bright (flat ambient, no fog).</summary>
        public int Light;
        public Quaternion Rot => Quaternion.Euler(Pitch, Yaw, 0f);
        public string ToJson() => string.Format(CultureInfo.InvariantCulture,
            "{{\"px\":{0:0.###},\"py\":{1:0.###},\"pz\":{2:0.###},\"yaw\":{3:0.##},\"pitch\":{4:0.##},\"fov\":{5:0.#}}}",
            Pos.x, Pos.y, Pos.z, Yaw, Pitch, Fov);
    }

    static class J
    {
        public static string S(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') { }
                else if (c == '\t') sb.Append("\\t");
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        public static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "[{0:0.###},{1:0.###},{2:0.###}]", v.x, v.y, v.z);
    }
}
