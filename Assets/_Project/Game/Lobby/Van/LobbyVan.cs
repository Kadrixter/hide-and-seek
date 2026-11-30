using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The round-start minibus parked in the paddock behind the lobby (30.11, replaces the big start lever): the room
    /// owner walks up to its driver's door and presses E when everyone is ready (took a flashlight) - then the
    /// cinematic of everybody sitting in it, the owner getting in, slamming the door and coaxing the old engine
    /// to life (<see cref="Cinematics.VanLobbyDirector"/>), and the round loads. Built at runtime in the lobby
    /// scene (<see cref="Ensure"/>): the van (<see cref="VanModel"/>), a box collider round the body, its parking box
    /// paint. Car space -&gt; world: <see cref="ToWorld"/>.
    /// </summary>
    public sealed class LobbyVan : MonoBehaviour
    {
        public static LobbyVan Instance { get; private set; }

        public VanModel.Parts Parts { get; private set; }
        public VanRig Rig { get; private set; }

        /// <summary>Where the E prompt sits: the driver's door handle.</summary>
        public Vector3 AimPoint => Rig != null ? Rig.DoorHandle(true) + Vector3.up * 0.1f : transform.position + Vector3.up;

        /// <summary>The paint / glass textures bake on a worker thread from the start of the game.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => VanModel.Prewarm();

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("LobbyVan");
            go.transform.SetPositionAndRotation(DriftTrackLayout.VanSpot, Quaternion.Euler(0f, DriftTrackLayout.VanYaw, 0f));
            Instance = go.AddComponent<LobbyVan>();
            Instance.Build();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            Parts = VanModel.Create(transform, gameObject.layer);
            Rig = Parts.Root.GetComponent<VanRig>();
            var col = new GameObject("VanCollider");
            col.transform.SetParent(transform, false);
            var box = col.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.1f, 0f);
            box.size = new Vector3(2.02f, 1.85f, 5.15f);
            // a white parking box painted round it
            var paint = new Material(Shader.Find("Standard")) { name = "VanBoxPaint", color = new Color(0.86f, 0.86f, 0.84f) };
            paint.SetFloat("_Glossiness", 0.25f);
            void Line(Vector3 c, Vector3 size)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(q.GetComponent<Collider>());
                q.name = "VanBoxLine";
                q.transform.SetParent(transform, false);
                q.transform.localPosition = c;
                q.transform.localScale = size;
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = paint;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Line(new Vector3(-1.55f, 0.005f, 0.1f), new Vector3(0.1f, 0.002f, 5.9f));
            Line(new Vector3(1.55f, 0.005f, 0.1f), new Vector3(0.1f, 0.002f, 5.9f));
            Line(new Vector3(0f, 0.005f, -2.85f), new Vector3(3.2f, 0.002f, 0.1f));
            Debug.Log($"[Van] lobby van parked at {transform.position}");
        }

        public Vector3 ToWorld(Vector3 carPoint) => transform.TransformPoint(carPoint);
        public Vector3 ToWorldDir(Vector3 carDir) => transform.TransformDirection(carDir);
        public float Yaw => transform.eulerAngles.y;
    }
}
