using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The minibus on a map: driven in by the arrival film (<see cref="ArrivalDirector"/>) and parked where it
    /// stopped for the rest of the round - on the garage's driveway behind the east shutter (seen when the gate
    /// opens for the escape), next to the school gate, by the mall entrance. Built when the map's stage exists;
    /// a box collider round the body while it is parked.
    /// </summary>
    public sealed class MapVan : MonoBehaviour
    {
        public static MapVan Instance { get; private set; }
        public VanModel.Parts Parts { get; private set; }
        public VanRig Rig { get; private set; }
        public ArrivalStage Stage { get; private set; }
        BoxCollider _col;

        public static MapVan Ensure(string scene)
        {
            if (Instance != null) return Instance;
            var stage = ArrivalStage.ForScene(scene);
            if (stage == null) return null;
            var go = new GameObject("MapVan");
            Instance = go.AddComponent<MapVan>();
            Instance.Stage = stage;
            Instance.Build();
            return Instance;
        }

        void Build()
        {
            Parts = VanModel.Create(transform, gameObject.layer);
            Rig = Parts.Root.GetComponent<VanRig>();
            var c = new GameObject("VanCollider");
            c.transform.SetParent(transform, false);
            _col = c.AddComponent<BoxCollider>();
            _col.center = new Vector3(0f, 1.1f, 0f);
            _col.size = new Vector3(2.02f, 1.85f, 5.15f);
            Park();
            Debug.Log($"[Van] map van ({Stage.Map}) parked at {transform.position}");
        }

        /// <summary>Back in its parking spot: doors shut, engine off, lamps off.</summary>
        public void Park()
        {
            transform.SetPositionAndRotation(Stage.ParkPos, Quaternion.Euler(0f, Stage.ParkYaw, 0f));
            Rig.DoorL = Rig.DoorR = Rig.Slide = 0f;
            Rig.Rumble = Rig.Crank = Rig.Speed = 0f;
            Rig.Head = Rig.Tail = Rig.Brake = false;
            Rig.Dome = Rig.Dash = 0f;
            Rig.KeyTurn = 0f;
            Rig.Steer = 0f;
            _col.enabled = true;
        }

        public void SetCollider(bool on) => _col.enabled = on;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public Vector3 ToWorld(Vector3 carPoint) => transform.TransformPoint(carPoint);
        public Vector3 ToWorldDir(Vector3 carDir) => transform.TransformDirection(carDir);
    }
}
