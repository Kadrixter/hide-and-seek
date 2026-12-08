using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// What a player made of his Klocek 2.0 in the lobby wardrobe: one wearable + colour per <see cref="WearSlot"/>
    /// and, optionally, a hand-drawn face as four 16x16 frames (<see cref="FaceFrame"/>): the eye frames are the whole
    /// face (transparent = skin), the mouth frames are drawn over them (transparent = nothing). Without a drawn face
    /// the frames come from the skin (<see cref="KlocekFace.AutoFrames"/>). Sent over the network as
    /// <see cref="Serialize"/> (deflated, a few hundred bytes).
    /// </summary>
    public sealed class KlocekLook
    {
        public const int FaceSize = 16, FacePixels = FaceSize * FaceSize, FrameCount = 4;
        /// <summary>Largest serialized look accepted from the network.</summary>
        public const int MaxBytes = 6000;
        const byte Version = 2; // 1 = before the new hats: its head item numbers mean other things and are dropped

        public readonly byte[] Items = new byte[KlocekWear.SlotCount];
        public readonly Color32[] Colors = new Color32[KlocekWear.SlotCount];
        /// <summary>Drawn face (4 frames x 256 pixels, rows from the TOP) or null = the skin's face.</summary>
        public Color32[][] Face;

        public KlocekLook()
        {
            for (int s = 0; s < Colors.Length; s++) Colors[s] = KlocekWear.Swatches[14];
        }

        public bool HasFace => Face != null;

        public KlocekLook Clone()
        {
            var c = new KlocekLook();
            Array.Copy(Items, c.Items, Items.Length);
            Array.Copy(Colors, c.Colors, Colors.Length);
            if (Face != null)
            {
                c.Face = new Color32[FrameCount][];
                for (int f = 0; f < FrameCount; f++) c.Face[f] = (Color32[])Face[f].Clone();
            }
            return c;
        }

        /// <summary>Sets an item and gives it its default colour.</summary>
        public void SetItem(WearSlot slot, int item)
        {
            int s = (int)slot;
            Items[s] = (byte)Mathf.Clamp(item, 0, KlocekWear.ItemCount(slot));
            if (item > 0) Colors[s] = KlocekWear.DefaultColor(slot, item);
        }

        public bool SameAs(KlocekLook o)
        {
            if (o == null) return false;
            byte[] a = Serialize(), b = o.Serialize();
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Short description for logs.</summary>
        public override string ToString()
        {
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < KlocekWear.SlotCount; s++)
            {
                if (s > 0) sb.Append(", ");
                sb.Append(KlocekWear.SlotNames[s]).Append(": ").Append(KlocekWear.ItemName((WearSlot)s, Items[s]));
                if (Items[s] > 0) sb.Append(" #").Append(ColorUtility.ToHtmlStringRGB(Colors[s]));
            }
            sb.Append(HasFace ? ", twarz rysowana" : ", twarz ze skina");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ bytes

        public byte[] Serialize()
        {
            using var raw = new MemoryStream();
            raw.WriteByte(Version);
            for (int s = 0; s < KlocekWear.SlotCount; s++)
            {
                raw.WriteByte(Items[s]);
                raw.WriteByte(Colors[s].r);
                raw.WriteByte(Colors[s].g);
                raw.WriteByte(Colors[s].b);
            }
            raw.WriteByte((byte)(HasFace ? 1 : 0));
            if (HasFace)
            {
                for (int f = 0; f < FrameCount; f++)
                {
                    var px = Face[f];
                    // Alpha mask first (one bit per pixel), then the RGB of the opaque pixels only.
                    var mask = new byte[FacePixels / 8];
                    for (int i = 0; i < FacePixels; i++) if (px[i].a >= 128) mask[i >> 3] |= (byte)(1 << (i & 7));
                    raw.Write(mask, 0, mask.Length);
                    for (int i = 0; i < FacePixels; i++)
                    {
                        if (px[i].a < 128) continue;
                        raw.WriteByte(px[i].r);
                        raw.WriteByte(px[i].g);
                        raw.WriteByte(px[i].b);
                    }
                }
            }
            byte[] plain = raw.ToArray();
            using var packed = new MemoryStream();
            packed.WriteByte((byte)'K');
            using (var z = new DeflateStream(packed, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(plain, 0, plain.Length);
            return packed.ToArray();
        }

        /// <summary>Reads <see cref="Serialize"/> output; null when the data is broken.</summary>
        public static KlocekLook Deserialize(byte[] data)
        {
            if (data == null || data.Length < 2 || data.Length > MaxBytes || data[0] != (byte)'K') return null;
            try
            {
                byte[] plain;
                using (var src = new MemoryStream(data, 1, data.Length - 1))
                using (var z = new DeflateStream(src, CompressionMode.Decompress))
                using (var dst = new MemoryStream())
                {
                    var buf = new byte[1024];
                    int n;
                    while ((n = z.Read(buf, 0, buf.Length)) > 0)
                    {
                        dst.Write(buf, 0, n);
                        if (dst.Length > 64 * 1024) return null;
                    }
                    plain = dst.ToArray();
                }
                int p = 0;
                byte Next() => p < plain.Length ? plain[p++] : throw new EndOfStreamException();
                byte version = Next();
                if (version != Version && version != 1) return null;
                var look = new KlocekLook();
                for (int s = 0; s < KlocekWear.SlotCount; s++)
                {
                    look.Items[s] = (byte)Mathf.Min(Next(), KlocekWear.ItemCount((WearSlot)s));
                    look.Colors[s] = new Color32(Next(), Next(), Next(), 255);
                    if (version == 1 && s == (int)WearSlot.Head) look.Items[s] = 0;
                }
                if (Next() != 0)
                {
                    look.Face = new Color32[FrameCount][];
                    for (int f = 0; f < FrameCount; f++)
                    {
                        var mask = new byte[FacePixels / 8];
                        for (int i = 0; i < mask.Length; i++) mask[i] = Next();
                        var px = new Color32[FacePixels];
                        for (int i = 0; i < FacePixels; i++)
                            px[i] = (mask[i >> 3] & (1 << (i & 7))) != 0 ? new Color32(Next(), Next(), Next(), 255) : new Color32(0, 0, 0, 0);
                        look.Face[f] = px;
                    }
                }
                return look;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Wardrobe] broken look data: " + e.Message);
                return null;
            }
        }
    }

    /// <summary>The four face frames of a <see cref="KlocekLook"/>.</summary>
    public enum FaceFrame : byte { EyesOpen, EyesClosed, MouthClosed, MouthOpen }
}
