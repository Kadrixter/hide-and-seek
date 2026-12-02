using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Optional look of a <see cref="BlockyCharacter"/>: the low poly human (<see cref="LowPolyHumanData"/>) skinned
    /// straight onto the blocky joints, so every procedural animation, emote, kill, ragdoll and held prop keeps working
    /// unchanged. The blocky boxes stay in place (other code reads and toggles them) but are not drawn
    /// (forceRenderingOff); each of the 6 skinned parts sits under the joint whose box it replaces and copies that box
    /// renderer every frame: enabled (severed limbs, cinematics hiding the players), shadow mode (first person = shadow
    /// only, hidden head) and layer. Variant 0 = the plain blocky character.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(2000)] // after the animator and the action layer
    public class LowPolyHumanSkin : MonoBehaviour
    {
        BlockyCharacter character;
        SkinnedMeshRenderer[] parts;
        Renderer[] sources;
        Renderer[] blockyRenderers;
        int variant;

        public int Variant => variant;

        /// <summary>Sets the look of <paramref name="c"/>: 0 = blocky, 1..3 = low poly human looks.</summary>
        public static void Apply(BlockyCharacter c, int variant)
        {
            if (c == null) return;
            var skin = c.GetComponent<LowPolyHumanSkin>();
            if (variant <= 0 && skin == null) return;
            if (skin == null) skin = c.gameObject.AddComponent<LowPolyHumanSkin>();
            skin.SetVariant(variant);
        }

        /// <summary>Current look of <paramref name="c"/> (0 = blocky).</summary>
        public static int VariantOf(BlockyCharacter c)
        {
            var skin = c != null ? c.GetComponent<LowPolyHumanSkin>() : null;
            return skin != null ? skin.variant : 0;
        }

        public void SetVariant(int v)
        {
            if (!LowPolyHumanData.Available) v = 0;
            v = v <= 0 ? 0 : Mathf.Clamp(v, 1, LowPolyHumanData.VariantCount);
            if (v == variant && (v == 0 || parts != null)) return;
            variant = v;
            if (character == null) character = GetComponent<BlockyCharacter>();
            if (character == null || !character.IsBuilt) return;
            if (v > 0 && parts == null) Build();
            if (parts != null)
            {
                var mat = v > 0 ? LowPolyHumanData.MaterialFor(v) : null;
                foreach (var p in parts)
                {
                    if (p == null) continue;
                    if (mat != null) p.sharedMaterial = mat;
                    p.gameObject.SetActive(v > 0);
                }
            }
            SetBlockyHidden(v > 0);
        }

        void Build()
        {
            var meshes = LowPolyHumanData.Meshes;
            var names = LowPolyHumanData.BoneNames;
            var bones = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++) bones[i] = Bone(names[i]);

            // part -> (parent joint, renderer it copies)
            Transform[] holders = { character.BodyMesh, character.Head, character.ShoulderRight, character.ShoulderLeft, character.HipRight, character.HipLeft };
            parts = new SkinnedMeshRenderer[meshes.Length];
            sources = new Renderer[meshes.Length];
            for (int i = 0; i < meshes.Length && i < holders.Length; i++)
            {
                var go = new GameObject("LowPolyHuman_" + (LowPolyHumanData.Part)i);
                go.layer = holders[i].gameObject.layer;
                go.transform.SetParent(holders[i], false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = meshes[i];
                smr.bones = bones;
                smr.rootBone = character.Pelvis;
                smr.quality = SkinQuality.Bone2;
                smr.updateWhenOffscreen = false;
                smr.localBounds = new Bounds(new Vector3(0f, 0.2f, 0f), new Vector3(3.2f, 3.2f, 3.2f));
                smr.receiveShadows = true;
                smr.lightProbeUsage = LightProbeUsage.BlendProbes;
                smr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                smr.skinnedMotionVectors = false;
                parts[i] = smr;
                sources[i] = holders[i].GetComponent<Renderer>();
            }

            // Every box renderer of the rig (+ the photo face), hidden while a look is on.
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var t in new[] { character.BodyMesh, character.Head, character.ShoulderRight, character.ElbowRight, character.ShoulderLeft,
                                      character.ElbowLeft, character.HipRight, character.KneeRight, character.HipLeft, character.KneeLeft })
                if (t != null && t.TryGetComponent<MeshRenderer>(out var r)) list.Add(r);
            var face = character.Head != null ? character.Head.Find("PhotoFace") : null;
            if (face != null && face.TryGetComponent<MeshRenderer>(out var fr)) list.Add(fr);
            blockyRenderers = list.ToArray();
        }

        Transform Bone(string n)
        {
            switch (n)
            {
                case "Head": return character.Head;
                case "ShoulderR": return character.ShoulderRight;
                case "ElbowR": return character.ElbowRight;
                case "ShoulderL": return character.ShoulderLeft;
                case "ElbowL": return character.ElbowLeft;
                case "HipR": return character.HipRight;
                case "KneeR": return character.KneeRight;
                case "HipL": return character.HipLeft;
                case "KneeL": return character.KneeLeft;
                default: return character.Torso;
            }
        }

        void SetBlockyHidden(bool hidden)
        {
            if (blockyRenderers == null) return;
            foreach (var r in blockyRenderers)
                if (r != null) r.forceRenderingOff = hidden;
        }

        void LateUpdate()
        {
            if (variant <= 0 || parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var s = sources[i];
                if (p == null || s == null) continue;
                if (p.enabled != s.enabled) p.enabled = s.enabled;
                if (p.shadowCastingMode != s.shadowCastingMode) p.shadowCastingMode = s.shadowCastingMode;
                if (p.gameObject.layer != s.gameObject.layer) p.gameObject.layer = s.gameObject.layer;
            }
            // Something may have rebuilt / re-enabled the boxes (e.g. a skin change): keep them off.
            foreach (var r in blockyRenderers)
                if (r != null && !r.forceRenderingOff) r.forceRenderingOff = true;
        }

        void OnDestroy() => SetBlockyHidden(false);
    }
}
