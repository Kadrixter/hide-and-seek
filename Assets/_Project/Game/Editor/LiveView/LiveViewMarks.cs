using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>
    /// Marks left by the user in the live view: LiveView/marks/marks.jsonl, one JSON object per line
    /// (id, time, target, object path, point, camera pose, comment, status, reply) + a screenshot id.jpg with a red ring.
    /// Claude reads and edits the same file (status "zrobione", reply); the page polls it.
    /// </summary>
    static class LiveViewMarks
    {
        public static string Dir => Path.Combine(LiveViewServer.Root, "marks");
        static string File_ => Path.Combine(Dir, "marks.jsonl");

        [Serializable]
        public class Mark
        {
            public string id, time, target, scene, path, material, comment, status, reply;
            public float[] point, normal;
            public float px, py, pz, yaw, pitch, fov, sx, sy;
        }

        static Mark[] Load()
        {
            if (!File.Exists(File_)) return new Mark[0];
            var list = new System.Collections.Generic.List<Mark>();
            foreach (var line in File.ReadAllLines(File_, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try { list.Add(JsonUtility.FromJson<Mark>(line)); } catch { }
            }
            return list.ToArray();
        }

        static void Save(Mark[] marks)
        {
            Directory.CreateDirectory(Dir);
            var sb = new StringBuilder();
            foreach (var m in marks) sb.Append(JsonUtility.ToJson(m)).Append('\n');
            File.WriteAllText(File_, sb.ToString(), new UTF8Encoding(false));
        }

        public static string ReadJson()
        {
            var sb = new StringBuilder("[");
            var all = Load();
            for (int i = 0; i < all.Length; i++) sb.Append(i > 0 ? "," : "").Append(JsonUtility.ToJson(all[i]));
            return sb.Append(']').ToString();
        }

        public static string Add(CamPose pose, float x, float y, float aspect, string chosenPath, string comment)
        {
            var hit = LiveViewPick.Pick(LiveViewRender.Ray(pose, x, y, aspect));
            var target = hit == null ? null : (!string.IsNullOrEmpty(chosenPath) ? LiveViewPick.Find(chosenPath) ?? hit.Go : hit.Go);
            var m = new Mark
            {
                id = DateTime.Now.ToString("MMdd-HHmmss"),
                time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                target = LiveViewTargets.Current,
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                path = target != null ? LiveViewPick.PathOf(target) : null,
                material = hit?.Material,
                comment = comment ?? "",
                status = "nowe",
                reply = "",
                point = hit != null ? new[] { hit.Point.x, hit.Point.y, hit.Point.z } : null,
                normal = hit != null ? new[] { hit.Normal.x, hit.Normal.y, hit.Normal.z } : null,
                px = pose.Pos.x, py = pose.Pos.y, pz = pose.Pos.z, yaw = pose.Yaw, pitch = pose.Pitch, fov = pose.Fov, sx = x, sy = y,
            };
            Directory.CreateDirectory(Dir);
            int w = 1280, h = Mathf.RoundToInt(w / Mathf.Max(aspect, 0.3f));
            var tex = LiveViewRender.Render(pose, w, h);
            Ring(tex, Mathf.RoundToInt(x * w), Mathf.RoundToInt((1f - y) * h));
            File.WriteAllBytes(Path.Combine(Dir, m.id + ".jpg"), tex.EncodeToJPG(85));
            var all = Load();
            Array.Resize(ref all, all.Length + 1);
            all[all.Length - 1] = m;
            Save(all);
            return JsonUtility.ToJson(m);
        }

        static void Ring(Texture2D t, int cx, int cy)
        {
            for (int r = 14; r <= 18; r++)
                for (int a = 0; a < 360; a++)
                {
                    int x = cx + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * r), y = cy + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * r);
                    if (x >= 0 && y >= 0 && x < t.width && y < t.height) t.SetPixel(x, y, r == 14 || r == 18 ? Color.black : Color.red);
                }
            t.Apply(false);
        }

        public static void Delete(string id)
        {
            var all = Array.FindAll(Load(), m => m.id != id);
            Save(all);
            var jpg = Path.Combine(Dir, id + ".jpg");
            if (File.Exists(jpg)) File.Delete(jpg);
        }

        public static void Edit(string id, string status, string comment)
        {
            var all = Load();
            foreach (var m in all)
            {
                if (m.id != id) continue;
                if (!string.IsNullOrEmpty(status)) m.status = status;
                if (comment != null) m.comment = comment;
            }
            Save(all);
        }
    }
}
