using System;
using System.IO;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The local player's Klocek 2.0 look on disk: Documents\HideAndSeek\klocek_wyglad.bin (the same bytes that go
    /// over the network). Tests point <see cref="PathOverride"/> into their own folder so the player's file is never touched.
    /// </summary>
    public static class KlocekLookStore
    {
        public const string FileName = "klocek_wyglad.bin";

        /// <summary>Tests: another file instead of the player's.</summary>
        public static string PathOverride;

        public static string FilePath => !string.IsNullOrEmpty(PathOverride) ? PathOverride : Path.Combine(UserFiles.Root, FileName);

        public static KlocekLook Load()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) return null;
                var look = KlocekLook.Deserialize(File.ReadAllBytes(path));
                if (look == null) Debug.LogWarning($"[Wardrobe] {path}: unreadable look, ignored");
                return look;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Wardrobe] cannot read the look: " + e.Message);
                return null;
            }
        }

        public static bool Save(KlocekLook look)
        {
            if (look == null) return false;
            try
            {
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(path, look.Serialize());
                Debug.Log($"[Wardrobe] look saved to {path}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Wardrobe] cannot save the look: " + e.Message);
                return false;
            }
        }
    }
}
