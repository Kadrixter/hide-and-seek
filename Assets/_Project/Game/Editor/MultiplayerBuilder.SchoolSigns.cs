using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: what a label is written on - a board / plate / banner right behind a <see cref="Label3D"/> text
    /// (so nothing is written straight on the plaster), optionally with a thin frame and two screws.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>
        /// Puts a <paramref name="w"/> x <paramref name="h"/> board of <paramref name="face"/> behind the text (TextMesh reads
        /// along its forward, so the board goes a few millimetres further along it); <paramref name="frame"/> = border.
        /// </summary>
        private static void SchoolBack(TextMesh t, Material face, float w, float h, float depth = 0.02f, Material frame = null, bool screws = false)
        {
            var tr = t.transform;
            Vector3 c = tr.position + tr.forward * (0.004f + depth * 0.5f);
            Quaternion rot = tr.rotation;
            SBox(face, c, new Vector3(w, h, depth), rot);
            if (frame != null)
            {
                const float f = 0.03f;
                Vector3 front = -tr.forward * 0.004f;
                SBox(frame, c + front + tr.up * (h * 0.5f - f * 0.5f), new Vector3(w, f, depth + 0.01f), rot);
                SBox(frame, c + front - tr.up * (h * 0.5f - f * 0.5f), new Vector3(w, f, depth + 0.01f), rot);
                SBox(frame, c + front + tr.right * (w * 0.5f - f * 0.5f), new Vector3(f, h, depth + 0.01f), rot);
                SBox(frame, c + front - tr.right * (w * 0.5f - f * 0.5f), new Vector3(f, h, depth + 0.01f), rot);
            }
            if (screws)
                foreach (float s in new[] { -1f, 1f })
                    SBox(SM.Steel, c - tr.forward * (depth * 0.5f + 0.002f) + tr.right * s * (w * 0.5f - 0.05f), new Vector3(0.02f, 0.02f, 0.006f), rot);
        }
    }
}
