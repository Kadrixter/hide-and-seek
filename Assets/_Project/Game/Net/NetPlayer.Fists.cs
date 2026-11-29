using System.Collections.Generic;
using HideAndSeek.Core;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// A hider after a beating with bare hands (<c>MatchManager.Fists.cs</c>): <see cref="Beaten"/> (blood on the face
    /// and the chest for everybody, the next bare-hands attack strangles) and <see cref="BoostUntil"/> (runs faster;
    /// the owner's screen is slightly blurred with blood in the corners, <see cref="BeatenVision"/>).
    /// </summary>
    public partial class NetPlayer
    {
        /// <summary>Server time until which the hider runs faster after being beaten up.</summary>
        public readonly NetworkVariable<double> BoostUntil = new();
        /// <summary>Beaten up with bare hands this round (until healed / the round ends).</summary>
        public readonly NetworkVariable<bool> Beaten = new();

        private readonly List<GameObject> _beatMarks = new();
        private BeatenVision _beatFx;
        private float _beatShown;
        private static Material _bloodMarkMat;

        /// <summary>Seconds of the adrenaline boost left (0 = none).</summary>
        public float BoostLeft
        {
            get
            {
                var mm = MatchManager.Instance;
                return mm == null || Life.Value != LifeState.Alive ? 0f : Mathf.Max(0f, (float)(BoostUntil.Value - mm.Now));
            }
        }

        public float BoostSpeedScale => BoostLeft > 0f ? FistTuning.BoostSpeed : 1f;

        /// <summary>Every frame on every copy: the blood marks; on the owner's copy the screen effect.</summary>
        private void UpdateBeaten()
        {
            bool marks = Beaten.Value && IsHider;
            if (marks && _beatMarks.Count == 0) BuildBeatMarks();
            if (_beatMarks.Count > 0 && _beatMarks[0] != null && _beatMarks[0].activeSelf != marks)
                foreach (var m in _beatMarks) if (m != null) m.SetActive(marks);

            if (!IsOwner || Camera == null) return;
            float left = BoostLeft;
            // In at once, out over the last second and a half.
            float want = left > 0f ? Mathf.Clamp01(left / 1.5f) : 0f;
            _beatShown = Mathf.MoveTowards(_beatShown, want, Time.unscaledDeltaTime * 3f);
            if (_beatShown <= 0.001f && _beatFx == null) return;
            if (_beatFx == null)
            {
                _beatFx = Camera.GetComponent<BeatenVision>();
                if (_beatFx == null) _beatFx = Camera.gameObject.AddComponent<BeatenVision>();
            }
            _beatFx.Amount = _beatShown;
            _beatFx.enabled = _beatShown > 0.001f;
        }

        /// <summary>Flat dark-red patches on the face (nose, mouth, brow, cheek) and down the chest.</summary>
        private void BuildBeatMarks()
        {
            var c = Character;
            if (c == null || !c.IsBuilt) return;
            if (_bloodMarkMat == null)
            {
                _bloodMarkMat = new Material(Shader.Find("Standard")) { color = new Color(0.33f, 0.02f, 0.02f) };
                _bloodMarkMat.SetFloat("_Glossiness", 0.55f);
            }
            const float px = Characters.BlockyCharacter.PixelSize;
            float face = 4f * px + 0.002f, chest = 2f * px + 0.002f;
            // Head-local (origin at the neck, the face looks along +Z): x, y, width, height in pixels.
            Mark(c.Head, new Vector3(0.2f * px, 2.9f * px, face), 1.4f, 1.9f);   // nose down to the lip
            Mark(c.Head, new Vector3(-0.9f * px, 1.5f * px, face), 2.2f, 0.9f);  // mouth corner
            Mark(c.Head, new Vector3(-0.4f * px, 0.6f * px, face), 0.8f, 1.2f);  // chin drip
            Mark(c.Head, new Vector3(2.4f * px, 5.3f * px, face), 1.8f, 0.8f);   // split brow
            Mark(c.Head, new Vector3(-2.6f * px, 3.6f * px, face), 1.3f, 1.5f);  // cheek
            // Torso-local (origin at the hips): drips on the collar and the chest.
            Mark(c.Torso, new Vector3(-0.5f * px, 10.6f * px, chest), 2.4f, 1.2f);
            Mark(c.Torso, new Vector3(0.9f * px, 8.8f * px, chest), 1f, 2.2f);
            Mark(c.Torso, new Vector3(-1.8f * px, 7.4f * px, chest), 0.9f, 1.4f);
        }

        private void Mark(Transform bone, Vector3 local, float wPx, float hPx)
        {
            if (bone == null) return;
            const float px = Characters.BlockyCharacter.PixelSize;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "BeatMark";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(bone, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // a quad faces -Z: turned to look out of the face
            go.transform.localScale = new Vector3(wPx * px, hPx * px, 1f);
            go.layer = bone.gameObject.layer; // hidden with the own body in first person
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = _bloodMarkMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beatMarks.Add(go);
        }
    }
}
