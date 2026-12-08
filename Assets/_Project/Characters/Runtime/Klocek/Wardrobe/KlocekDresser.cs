using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shows a <see cref="KlocekLook"/> on a character wearing Klocek 2.0 (<see cref="KlocekSkin"/>): the wearables
    /// as extra meshes on the rig joints (one shared material with a per-character colour atlas) and the face as a
    /// 16x16 picture on a shell over the front of the head, which blinks (every 2-6 s for 0.12 s) and moves its
    /// mouth while <see cref="Talk"/> is up. Every renderer copies the box renderer of its joint each frame like the
    /// Klocek parts do (enabled for severed limbs / hidden players, shadow mode for first person, layer). With any
    /// other model everything is hidden. Added on demand (<see cref="For"/>); with no look set the character still
    /// blinks and talks with the face from his skin.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(2010)] // after KlocekSkin
    public partial class KlocekDresser : MonoBehaviour
    {
        /// <summary>Front shell of the head a little in front of the face photo shell.</summary>
        const float FaceProud = 0.007f; // 7 mm: well apart from the head and from the photo shell (2 mm), no z-fighting in the mirror
        public const float BlinkTime = 0.12f;

        BlockyCharacter character;
        KlocekLook look;
        int lookVersion, builtVersion = -1;

        readonly List<MeshRenderer> wear = new List<MeshRenderer>();
        readonly List<Renderer> wearSources = new List<Renderer>();
        readonly List<int> wearArms = new List<int>();
        Material wearMaterial;
        Texture2D wearAtlas;
        readonly Color32[] atlasPx = new Color32[KlocekWear.AtlasWidth * KlocekWear.AtlasHeight];
        Color32 atlasSkin;
        string atlasKey;

        MeshRenderer face;
        Material faceMaterial;
        Texture2D faceTexture;
        readonly Color32[] facePx = new Color32[KlocekLook.FacePixels];
        readonly Color32[] faceScratch = new Color32[KlocekLook.FacePixels];
        int shownEyes = -1, shownMouth = -1, shownFaceVersion = -1;
        Texture2D shownSkinTex;
        int shownSkinIndex = int.MinValue;
        int faceVersion;

        float nextBlink, blinkUntil, mouthFlip, talkHold;
        bool mouthOpen;

        /// <summary>Voice level 0..1 this frame (set by the voice code; decays by itself).</summary>
        public float Talk { get; set; }
        /// <summary>-1 = automatic, 0 = open, 1 = closed (the wardrobe preview / tests).</summary>
        public int ForceEyes { get; set; } = -1;
        /// <summary>-1 = automatic, 0 = closed, 1 = open.</summary>
        public int ForceMouth { get; set; } = -1;

        /// <summary>The eyes are closed right now (tests).</summary>
        public bool EyesClosed { get; private set; }
        /// <summary>The mouth is open right now (tests).</summary>
        public bool MouthOpen { get; private set; }
        /// <summary>Blinks so far (tests).</summary>
        public int Blinks { get; private set; }
        /// <summary>Mouth openings so far (tests).</summary>
        public int MouthOpenings { get; private set; }
        /// <summary>The face shell is drawn this frame.</summary>
        public bool FaceShown => face != null && face.gameObject.activeSelf;
        /// <summary>Wearable renderers built.</summary>
        public int WearRendererCount => wear.Count;

        public KlocekLook Look => look;

        public static KlocekDresser For(BlockyCharacter c, bool create = true)
        {
            if (c == null) return null;
            var d = c.GetComponent<KlocekDresser>();
            if (d == null && create) d = c.gameObject.AddComponent<KlocekDresser>();
            return d;
        }

        /// <summary>Puts on a look (null = nothing worn, the skin's face). The look is copied.</summary>
        public void SetLook(KlocekLook value)
        {
            look = value != null ? value.Clone() : null;
            lookVersion++;
            faceVersion++;
        }

        /// <summary>The face frames changed in place (the wardrobe's live drawing): redraw the face.</summary>
        public void FaceChanged() => faceVersion++;

        /// <summary>Live preview of a look being edited (no copy: the editor keeps changing it, call <see cref="FaceChanged"/> / this again).</summary>
        public void Preview(KlocekLook editing)
        {
            look = editing;
            lookVersion++;
            faceVersion++;
        }

        void Awake()
        {
            character = GetComponent<BlockyCharacter>();
            nextBlink = Time.time + Random.Range(1f, 4f);
        }

        void LateUpdate()
        {
            if (character == null || !character.IsBuilt) return;
            bool on = KlocekSkin.IsOn(character);
            var skin = on ? character.GetComponent<KlocekSkin>() : null;
            if (!on)
            {
                SetAllActive(false);
                return;
            }
            if (builtVersion != lookVersion) BuildWear();
            UpdateAtlas();
            SyncWear();
            StepFlaps();
            UpdateFace(skin);
        }

        /// <summary>
        /// Copies the render state of the joints onto the wearables and the face now (see <see cref="KlocekSkin.SyncNow"/>:
        /// the mirror renders the own body between two LateUpdates).
        /// </summary>
        public void SyncNow()
        {
            if (character == null || !character.IsBuilt || !KlocekSkin.IsOn(character)) return;
            SyncWear();
            var head = character.Head;
            var src = head != null ? head.GetComponent<Renderer>() : null;
            if (face != null && src != null && face.gameObject.activeSelf)
            {
                if (face.shadowCastingMode != src.shadowCastingMode) face.shadowCastingMode = src.shadowCastingMode;
                if (face.gameObject.layer != src.gameObject.layer) face.gameObject.layer = src.gameObject.layer;
            }
        }

        void SetAllActive(bool value)
        {
            foreach (var r in wear) if (r != null && r.gameObject.activeSelf != value) r.gameObject.SetActive(value);
            if (face != null && face.gameObject.activeSelf != value) face.gameObject.SetActive(value);
        }

        // ------------------------------------------------------------------ wearables

        Transform Holder(WearJoint j) => j switch
        {
            WearJoint.Body => character.BodyMesh,
            WearJoint.Pelvis or WearJoint.Flap => character.Pelvis,
            WearJoint.Head => character.Head,
            WearJoint.UpperArmR => character.ShoulderRight,
            WearJoint.LowerArmR => character.ElbowRight,
            WearJoint.UpperArmL => character.ShoulderLeft,
            WearJoint.LowerArmL => character.ElbowLeft,
            WearJoint.UpperLegR => character.HipRight,
            WearJoint.LowerLegR => character.KneeRight,
            WearJoint.UpperLegL => character.HipLeft,
            _ => character.KneeLeft,
        };

        /// <summary>0 = right arm, 1 = left arm, -1 = not an arm joint.</summary>
        static int ArmOf(WearJoint j) => j switch
        {
            WearJoint.UpperArmR or WearJoint.LowerArmR => 0,
            WearJoint.UpperArmL or WearJoint.LowerArmL => 1,
            _ => -1,
        };

        /// <summary>Renderer whose state a part on joint <paramref name="j"/> copies (the hips follow the body).</summary>
        Renderer Source(WearJoint j)
        {
            var t = j == WearJoint.Pelvis || j == WearJoint.Flap ? character.BodyMesh : Holder(j);
            return t != null ? t.GetComponent<Renderer>() : null;
        }

        void BuildWear()
        {
            builtVersion = lookVersion;
            foreach (var r in wear) if (r != null) Destroy(r.gameObject);
            wear.Clear();
            ClearFlaps();
            wearSources.Clear();
            wearArms.Clear();
            if (look == null) return;
            EnsureWearMaterial();
            for (int s = 0; s < KlocekWear.SlotCount; s++)
            {
                var meshes = KlocekWearCatalog.Meshes((WearSlot)s, look.Items[s]);
                if (meshes == null) continue;
                for (int j = 0; j < meshes.Length; j++)
                {
                    if (meshes[j] == null) continue;
                    var holder = Holder((WearJoint)j);
                    if (holder == null) continue;
                    var go = new GameObject("KlocekWear_" + (WearSlot)s + "_" + (WearJoint)j);
                    go.layer = holder.gameObject.layer;
                    go.transform.SetParent(holder, false);
                    // Bibs and braces of trousers lie on whatever top is worn.
                    if (s == (int)WearSlot.Legs && j == (int)WearJoint.Body) go.transform.localScale = KlocekWearCatalog.BodyFit(look.Items[(int)WearSlot.Torso]);
                    var filter = go.AddComponent<MeshFilter>();
                    filter.sharedMesh = meshes[j];
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = wearMaterial;
                    r.receiveShadows = true;
                    r.lightProbeUsage = LightProbeUsage.BlendProbes;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    wear.Add(r);
                    if (j == (int)WearJoint.Flap) AddFlap(filter, r, (WearSlot)s, look.Items[s]);
                    wearSources.Add(Source((WearJoint)j));
                    wearArms.Add(ArmOf((WearJoint)j));
                }
            }
            atlasKey = null;
        }

        void EnsureWearMaterial()
        {
            if (wearMaterial != null) return;
            wearAtlas = new Texture2D(KlocekWear.AtlasWidth, KlocekWear.AtlasHeight, TextureFormat.RGBA32, false)
            {
                name = "KlocekWearAtlas",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
            };
            wearMaterial = KlocekWear.NewMaterial(wearAtlas, "KlocekWear");
        }

        void UpdateAtlas()
        {
            if (look == null || wearMaterial == null) return;
            Color32 skinTone = KlocekFace.SkinTone(character.CustomSkin, character.SkinIndex);
            string key = ColorUtility.ToHtmlStringRGB(look.Colors[0]) + ColorUtility.ToHtmlStringRGB(look.Colors[1]) +
                         ColorUtility.ToHtmlStringRGB(look.Colors[2]) + ColorUtility.ToHtmlStringRGB(look.Colors[3]) + ColorUtility.ToHtmlStringRGB(skinTone);
            if (key == atlasKey) return;
            atlasKey = key;
            atlasSkin = skinTone;
            KlocekWear.FillAtlas(atlasPx, look.Colors, atlasSkin);
            wearAtlas.SetPixels32(atlasPx);
            wearAtlas.Apply(false, false);
        }

        void SyncWear()
        {
            for (int i = 0; i < wear.Count; i++)
            {
                var r = wear[i];
                var s = wearSources[i];
                if (r == null) continue;
                if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
                // Sleeves follow the arm shift exactly like the Klocek arm boxes (KlocekSkin.Sync).
                if (wearArms[i] >= 0)
                {
                    Vector3 shift = character.ArmShiftLocal(r.transform.parent, wearArms[i]);
                    if (r.transform.localPosition != shift) r.transform.localPosition = shift;
                }
                if (s == null) continue;
                if (r.enabled != s.enabled) r.enabled = s.enabled;
                if (r.shadowCastingMode != s.shadowCastingMode) r.shadowCastingMode = s.shadowCastingMode;
                if (r.gameObject.layer != s.gameObject.layer) r.gameObject.layer = s.gameObject.layer;
            }
        }

        // ------------------------------------------------------------------ face

        static Mesh faceMesh;

        static Mesh FaceMesh()
        {
            if (faceMesh != null) return faceMesh;
            var b = new KlocekMeshBuilder();
            Vector3 neck = BlockyCharacter.PelvisRest + BlockyCharacter.NeckRest;
            // Same box as the head (0.44 x 0.44 x 0.40 at y 1.57), only its front, a few millimetres proud.
            b.Box(new Vector3(0f, 1.57f, FaceProud) - neck, new Vector3(0.44f, 0.44f, 0.40f), 0.06f, Vector2.zero,
                new KlocekMeshBuilder.SidePictures { Front = new Rect(0f, 0f, 1f, 1f) }, true);
            faceMesh = b.ToMesh("Klocek_DrawnFace");
            return faceMesh;
        }

        void UpdateFace(KlocekSkin skin)
        {
            var head = character.Head;
            var src = head != null ? head.GetComponent<Renderer>() : null;
            bool drawn = look != null && look.HasFace;
            bool show = src != null && src.enabled && (drawn || !character.HasPhotoFace);
            if (skin != null) skin.PhotoSuppressed = drawn;
            if (face == null)
            {
                if (!show) return;
                var go = new GameObject("Klocek_Face");
                go.layer = head.gameObject.layer;
                go.transform.SetParent(head, false);
                go.AddComponent<MeshFilter>().sharedMesh = FaceMesh();
                face = go.AddComponent<MeshRenderer>();
                face.receiveShadows = true;
                face.lightProbeUsage = LightProbeUsage.BlendProbes;
                face.reflectionProbeUsage = ReflectionProbeUsage.Off;
                faceTexture = KlocekFace.NewTexture("KlocekFace");
                faceMaterial = new Material(KlocekPalette.MaterialFor(null, 0)) { name = "KlocekFace", hideFlags = HideFlags.DontSave, mainTexture = faceTexture };
                face.sharedMaterial = faceMaterial;
            }
            if (face.gameObject.activeSelf != show) face.gameObject.SetActive(show);
            if (!show) return;
            if (face.shadowCastingMode != src.shadowCastingMode) face.shadowCastingMode = src.shadowCastingMode;
            if (face.gameObject.layer != src.gameObject.layer) face.gameObject.layer = src.gameObject.layer;

            Animate();
            int eyes = EyesClosed ? 1 : 0, mouth = MouthOpen ? 1 : 0;
            if (eyes == shownEyes && mouth == shownMouth && faceVersion == shownFaceVersion &&
                shownSkinTex == character.CustomSkin && shownSkinIndex == character.SkinIndex) return;
            shownEyes = eyes;
            shownMouth = mouth;
            shownFaceVersion = faceVersion;
            shownSkinTex = character.CustomSkin;
            shownSkinIndex = character.SkinIndex;
            var frames = drawn ? look.Face : KlocekFace.AutoFrames(character.CustomSkin, character.SkinIndex);
            Color32 tone = KlocekFace.SkinTone(character.CustomSkin, character.SkinIndex);
            KlocekFace.Compose(frames[(int)FaceFrame.EyesOpen + eyes], frames[(int)FaceFrame.MouthClosed + mouth], tone, facePx);
            KlocekFace.Upload(faceTexture, facePx, faceScratch);
        }

        void Animate()
        {
            float now = Time.time;
            // Blink: closed for BlinkTime every 2-6 s (now and then a double blink).
            if (now >= nextBlink)
            {
                blinkUntil = now + BlinkTime;
                nextBlink = now + (Random.value < 0.15f ? 0.25f : Random.Range(2f, 6f));
                Blinks++;
            }
            bool closed = now < blinkUntil;
            if (ForceEyes >= 0) closed = ForceEyes == 1;
            EyesClosed = closed;

            // Talking: the mouth flaps at syllable pace while the level stays up, wider levels keep it open longer.
            float level = Talk;
            if (level > 0.05f) talkHold = 0.15f;
            else talkHold -= Time.deltaTime;
            bool talking = talkHold > 0f;
            if (!talking) mouthOpen = false;
            else if (now >= mouthFlip)
            {
                bool next = !mouthOpen && (level > 0.05f || Random.value < 0.3f);
                if (next && !mouthOpen) MouthOpenings++;
                mouthOpen = next;
                mouthFlip = now + (mouthOpen ? Random.Range(0.07f, 0.12f) + 0.1f * Mathf.Clamp01(level) : Random.Range(0.05f, 0.12f));
            }
            bool open = mouthOpen;
            if (ForceMouth >= 0) open = ForceMouth == 1;
            MouthOpen = open;
            Talk = Mathf.MoveTowards(Talk, 0f, Time.deltaTime * 4f);
        }

        void OnDestroy()
        {
            foreach (var r in wear) if (r != null) Destroy(r.gameObject);
            ClearFlaps();
            if (face != null) Destroy(face.gameObject);
            if (wearMaterial != null) Destroy(wearMaterial);
            if (wearAtlas != null) Destroy(wearAtlas);
            if (faceMaterial != null) Destroy(faceMaterial);
            if (faceTexture != null) Destroy(faceTexture);
            var skin = character != null ? character.GetComponent<KlocekSkin>() : null;
            if (skin != null) skin.PhotoSuppressed = false;
        }
    }
}
