using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The Klocek 2.0 look of a <see cref="BlockyCharacter"/> (<see cref="KlocekShape"/>): rigid bevelled-box parts
    /// hung on the blocky joints, so every procedural animation, emote, kill, ragdoll and held prop keeps working
    /// unchanged. Like <see cref="LowPolyHumanSkin"/> the blocky boxes stay in place but are not drawn
    /// (forceRenderingOff); every part copies the box renderer of its own joint each frame: enabled (severed limbs,
    /// cinematics hiding players), shadow mode (first person = shadows only, hidden head) and layer. The arms are
    /// narrower-set than the rig's shoulders: their parts are moved in to the torso each frame, by the same amount in
    /// torso space however the joints are turned (<see cref="KlocekShape.ArmShift"/>), and the hand socket follows
    /// (<see cref="BlockyCharacter.ArmShift"/>). Colours, the face and the hair on the sides of the head come from the
    /// player's skin (<see cref="KlocekPalette"/>); a face photo, when the character has one, covers the front of the head.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(2000)] // after the animator and the action layer
    public class KlocekSkin : MonoBehaviour
    {
        BlockyCharacter character;
        MeshRenderer[] parts;
        Transform[] holders;
        Renderer[] sources;
        int[] arms; // per part: -1 = not an arm, 0 = right arm, 1 = left arm
        Renderer[] blockyRenderers;
        MeshRenderer photo;
        Material material;
        Texture2D shownCustom;
        int shownSkin = int.MinValue;
        bool on;

        public bool On => on;

        /// <summary>A drawn face (<see cref="KlocekDresser"/>) covers the front of the head: the face photo stays off.</summary>
        public bool PhotoSuppressed { get; set; }

        /// <summary>The palette material in use (null while the look is off).</summary>
        public Material Material => on ? material : null;

        /// <summary>True when <paramref name="c"/> currently shows the Klocek 2.0 look.</summary>
        public static bool IsOn(BlockyCharacter c)
        {
            if (c == null) return false;
            var skin = c.GetComponent<KlocekSkin>();
            return skin != null && skin.on;
        }

        /// <summary>Turns the look of <paramref name="c"/> on / off.</summary>
        public static void Apply(BlockyCharacter c, bool on)
        {
            if (c == null) return;
            var skin = c.GetComponent<KlocekSkin>();
            if (!on && skin == null) return;
            if (skin == null) skin = c.gameObject.AddComponent<KlocekSkin>();
            skin.Set(on);
        }

        public void Set(bool value)
        {
            if (character == null) character = GetComponent<BlockyCharacter>();
            if (character == null || !character.IsBuilt) return;
            if (value == on && (!value || parts != null)) return;
            on = value;
            if (on && parts == null) Build();
            if (parts == null) return;
            foreach (var p in parts)
                if (p != null) p.gameObject.SetActive(on);
            if (!on && photo != null) photo.gameObject.SetActive(false);
            SetBlockyHidden(on);
            // The arms are drawn closer to the body than the joint line: held items follow the visible fist.
            character.ArmShift = on ? KlocekShape.ArmShift : Vector3.zero;
            if (on) Sync();
        }

        void Build()
        {
            var p = new List<MeshRenderer>();
            var h = new List<Transform>();
            var s = new List<Renderer>();
            var a = new List<int>();

            void Add(KlocekMeshes.Part part, Transform holder, Transform source, int arm = -1)
            {
                if (holder == null) return;
                var go = new GameObject("Klocek_" + part + (arm < 0 ? "" : arm == 0 ? "R" : "L"));
                go.layer = holder.gameObject.layer;
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = KlocekMeshes.Get(part);
                var r = go.AddComponent<MeshRenderer>();
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                p.Add(r);
                h.Add(holder);
                s.Add(source != null ? source.GetComponent<Renderer>() : null);
                a.Add(arm);
            }

            Add(KlocekMeshes.Part.Torso, character.BodyMesh, character.BodyMesh);
            Add(KlocekMeshes.Part.Pelvis, character.Pelvis, character.BodyMesh);
            Add(KlocekMeshes.Part.Head, character.Head, character.Head);
            Add(KlocekMeshes.Part.UpperArm, character.ShoulderRight, character.ShoulderRight, 0);
            Add(KlocekMeshes.Part.LowerArm, character.ElbowRight, character.ElbowRight, 0);
            Add(KlocekMeshes.Part.UpperArm, character.ShoulderLeft, character.ShoulderLeft, 1);
            Add(KlocekMeshes.Part.LowerArm, character.ElbowLeft, character.ElbowLeft, 1);
            Add(KlocekMeshes.Part.UpperLegR, character.HipRight, character.HipRight);
            Add(KlocekMeshes.Part.LowerLegR, character.KneeRight, character.KneeRight);
            Add(KlocekMeshes.Part.UpperLegL, character.HipLeft, character.HipLeft);
            Add(KlocekMeshes.Part.LowerLegL, character.KneeLeft, character.KneeLeft);
            parts = p.ToArray();
            holders = h.ToArray();
            sources = s.ToArray();
            arms = a.ToArray();

            // Face photo: a shell over the whole front of the head (flat face and bevels), its top under the hair slab's fringe.
            if (character.Head != null)
            {
                var go = new GameObject("Klocek_Photo");
                go.layer = character.Head.gameObject.layer;
                go.transform.SetParent(character.Head, false);
                go.AddComponent<MeshFilter>().sharedMesh = KlocekMeshes.Get(KlocekMeshes.Part.FaceShell);
                photo = go.AddComponent<MeshRenderer>();
                photo.receiveShadows = true;
                photo.lightProbeUsage = LightProbeUsage.BlendProbes;
                photo.reflectionProbeUsage = ReflectionProbeUsage.Off;
                go.SetActive(false);
            }

            // Every box renderer of the rig (+ the blocky photo face), hidden while the look is on.
            var list = new List<Renderer>();
            foreach (var t in new[] { character.BodyMesh, character.Head, character.ShoulderRight, character.ElbowRight, character.ShoulderLeft,
                                      character.ElbowLeft, character.HipRight, character.KneeRight, character.HipLeft, character.KneeLeft })
                if (t != null && t.TryGetComponent<MeshRenderer>(out var r)) list.Add(r);
            var face = character.Head != null ? character.Head.Find("PhotoFace") : null;
            if (face != null && face.TryGetComponent<MeshRenderer>(out var fr)) list.Add(fr);
            blockyRenderers = list.ToArray();
        }

        void SetBlockyHidden(bool hidden)
        {
            if (blockyRenderers == null) return;
            foreach (var r in blockyRenderers)
                if (r != null) r.forceRenderingOff = hidden;
        }

        void LateUpdate()
        {
            if (on && parts != null) Sync();
        }

        /// <summary>
        /// Copies the state of the box renderers onto the Klocek parts right now (the planar mirror flips the own body
        /// out of first person for one render, in the middle of a frame, long after this component's LateUpdate).
        /// </summary>
        public void SyncNow()
        {
            if (on && parts != null) Sync();
        }

        void Sync()
        {
            // Skin changed (skin index, downloaded Minecraft skin): new palette.
            if (material == null || shownSkin != character.SkinIndex || shownCustom != character.CustomSkin)
            {
                shownSkin = character.SkinIndex;
                shownCustom = character.CustomSkin;
                material = KlocekPalette.MaterialFor(shownCustom, shownSkin);
                foreach (var p in parts)
                    if (p != null) p.sharedMaterial = material;
            }

            Renderer headSource = null;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var s = sources[i];
                if (p == null) continue;
                // An arm part sits on its joint, moved by the arm shift as that joint is turned in this frame.
                if (arms[i] >= 0)
                {
                    Vector3 shift = character.ArmShiftLocal(holders[i], arms[i]);
                    if (p.transform.localPosition != shift) p.transform.localPosition = shift;
                }
                if (s == null) continue;
                if (holders[i] == character.Head) headSource = s;
                if (p.enabled != s.enabled) p.enabled = s.enabled;
                if (p.shadowCastingMode != s.shadowCastingMode) p.shadowCastingMode = s.shadowCastingMode;
                if (p.gameObject.layer != s.gameObject.layer) p.gameObject.layer = s.gameObject.layer;
            }

            if (photo != null)
            {
                bool show = !PhotoSuppressed && character.HasPhotoFace && headSource != null && headSource.enabled;
                Material pm = show ? BlockyCharacter.GetPhotoMaterial() : null;
                show &= pm != null;
                if (photo.gameObject.activeSelf != show) photo.gameObject.SetActive(show);
                if (show)
                {
                    if (photo.sharedMaterial != pm) photo.sharedMaterial = pm;
                    if (photo.shadowCastingMode != headSource.shadowCastingMode) photo.shadowCastingMode = headSource.shadowCastingMode;
                    if (photo.gameObject.layer != headSource.gameObject.layer) photo.gameObject.layer = headSource.gameObject.layer;
                }
            }

            // Something may have rebuilt / re-enabled the boxes (e.g. a skin change): keep them off.
            foreach (var r in blockyRenderers)
                if (r != null && !r.forceRenderingOff) r.forceRenderingOff = true;
        }

        void OnDestroy()
        {
            SetBlockyHidden(false);
            if (character != null) character.ArmShift = Vector3.zero;
        }

        // ------------------------------------------------------------------ loose parts (cut-off limbs)

        /// <summary>
        /// Cut-off limb in this look: copies of the parts hanging on <paramref name="joint"/> (and the face photo with
        /// the head) are put under <paramref name="gibRoot"/> on that joint (an arm without its shift, so it lies in the
        /// middle of the flying part's collider). False when the look is off.
        /// </summary>
        public static bool AddGibPart(BlockyCharacter c, Transform gibRoot, Transform joint)
        {
            var skin = c != null ? c.GetComponent<KlocekSkin>() : null;
            if (skin == null || !skin.on || skin.parts == null || joint == null) return false;
            for (int i = 0; i < skin.parts.Length; i++)
                if (skin.holders[i] == joint && skin.parts[i] != null) Copy(skin.parts[i], gibRoot, joint);
            if (joint == c.Head && skin.photo != null && skin.photo.gameObject.activeSelf) Copy(skin.photo, gibRoot, joint);
            return true;
        }

        static void Copy(MeshRenderer src, Transform parent, Transform joint)
        {
            var go = new GameObject(src.name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(joint.position, joint.rotation);
            go.transform.localScale = src.transform.localScale;
            go.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = src.sharedMaterial;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }

        /// <summary>
        /// Gives a leg built by <see cref="SeveredLegModel"/> the shape and colours of <paramref name="owner"/>'s
        /// Klocek 2.0 leg (nothing happens when the owner does not wear the look).
        /// </summary>
        public static void DressSeveredLeg(GameObject leg, BlockyCharacter owner, bool left)
        {
            var skin = owner != null ? owner.GetComponent<KlocekSkin>() : null;
            if (leg == null || skin == null || !skin.on) return;
            if (skin.material == null) skin.Sync();
            SeveredLegModel.SetShape(leg,
                KlocekMeshes.Get(left ? KlocekMeshes.Part.UpperLegL : KlocekMeshes.Part.UpperLegR),
                KlocekMeshes.Get(left ? KlocekMeshes.Part.LowerLegL : KlocekMeshes.Part.LowerLegR),
                skin.material, KlocekShape.UpperLeg.Size.x / (4f * BlockyCharacter.PixelSize));
        }
    }
}
