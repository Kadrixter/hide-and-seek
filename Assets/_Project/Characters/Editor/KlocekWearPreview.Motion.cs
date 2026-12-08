using System.IO;
using System.Text;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// -kwpmotion: a film strip instead of the still views, to judge the hanging cloth of a wearable
    /// (<see cref="KlocekWearFlapSim"/>) without starting the game: the body runs for 1.6 s and stops, the cloth is
    /// stepped 60 times a second, five frames are taken during the run and three after the stop.
    /// </summary>
    public static partial class KlocekWearPreview
    {
        static readonly float[] MotionShots = { 1.0f, 1.1f, 1.2f, 1.3f, 1.4f, 1.7f, 1.9f, 2.8f };

        static void RenderMotion(Camera cam, string dir, string name, byte[] look, Color32? color, int size, StringBuilder stats)
        {
            var rig = BuildRig(look, color, out int tris, out int renderers, out Material wearMat, out Texture2D atlas);
            Pose(rig, WearSlot.Torso, false);
            const float Dt = 1f / 60f, RunFor = 1.6f;
            int cols = 4, rows = 2;
            var board = new Texture2D(size * cols, size * rows, TextureFormat.RGB24, false);
            if (floorObject != null)
            {
                floorObject.SetActive(true);
                floorObject.transform.localScale = new Vector3(40f, 0.1f, 40f);
            }
            float radius = focus.HasValue ? focus.Value.extents.magnitude : 0.8f;
            Vector3 aim = focus.HasValue ? focus.Value.center : new Vector3(0f, 0.6f, 0f);
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float ya = -50f * Mathf.Deg2Rad, pa = 8f * Mathf.Deg2Rad;
            Vector3 dirTo = new Vector3(Mathf.Sin(ya) * Mathf.Cos(pa), Mathf.Sin(pa), Mathf.Cos(ya) * Mathf.Cos(pa));

            float time = 0f;
            Vector3 pos = Vector3.zero;
            for (int shot = 0; shot < MotionShots.Length;)
            {
                time += Dt;
                float swing = time < RunFor ? 1f : Mathf.Max(0f, 1f - (time - RunFor) / 0.15f);
                float ph = time * Mathf.PI * 2f * 1.7f;
                pos.z += (time < RunFor ? 3.2f : 0f) * Dt;
                rig.Root.transform.position = pos;
                rig.HipR.localRotation = Quaternion.Euler(-38f * Mathf.Sin(ph) * swing, 0f, 0f);
                rig.HipL.localRotation = Quaternion.Euler(38f * Mathf.Sin(ph) * swing, 0f, 0f);
                rig.KneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, 55f * Mathf.Sin(ph + 1.2f)) * swing, 0f, 0f);
                rig.KneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, 55f * Mathf.Sin(ph + 1.2f + Mathf.PI)) * swing, 0f, 0f);
                foreach (var (sim, t) in rig.Flaps) sim.Simulate(t, rig.HipR, rig.KneeR, rig.HipL, rig.KneeL, Dt, false, true, true, 0f);
                if (time < MotionShots[shot]) continue;
                cam.transform.position = pos + aim + dirTo * dist;
                cam.transform.rotation = Quaternion.LookRotation(-dirTo, Vector3.up);
                var tex = Render(cam, size, size);
                board.SetPixels((shot % cols) * size, (rows - 1 - shot / cols) * size, size, size, tex.GetPixels());
                Object.DestroyImmediate(tex);
                shot++;
            }
            board.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + "_motion.png"), board.EncodeToPNG());
            Object.DestroyImmediate(board);
            stats.AppendLine($"{name}: motion strip, {tris} tris, {renderers} renderers");
            if (floorObject != null) floorObject.transform.localScale = new Vector3(8f, 0.1f, 8f);
            foreach (var (sim, _) in rig.Flaps) Object.DestroyImmediate(sim.Mesh);
            Object.DestroyImmediate(rig.Root);
            Object.DestroyImmediate(wearMat);
            Object.DestroyImmediate(atlas);
        }
    }
}
