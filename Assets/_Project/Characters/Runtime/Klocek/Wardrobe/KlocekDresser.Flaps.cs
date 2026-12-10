using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The hanging cloth of the wearables (<see cref="WearJoint.Flap"/>): every such part gets its own bent mesh and a
    /// <see cref="KlocekWearFlapSim"/>, stepped after the pose of the frame is final and only while it is drawn.
    /// </summary>
    public partial class KlocekDresser
    {
        readonly List<(KlocekWearFlapSim sim, MeshRenderer renderer)> flaps = new List<(KlocekWearFlapSim, MeshRenderer)>();

        /// <summary>Hanging cloth parts being simulated (tests).</summary>
        public int FlapCount => flaps.Count;

        void AddFlap(MeshFilter filter, MeshRenderer renderer, WearSlot slot, int item)
        {
            var spec = KlocekWearCatalog.FlapOf(slot, item);
            if (!spec.HasValue || filter.sharedMesh == null) return;
            var sim = new KlocekWearFlapSim(spec.Value, filter.sharedMesh);
            filter.sharedMesh = sim.Mesh;
            flaps.Add((sim, renderer));
        }

        void ClearFlaps()
        {
            foreach (var f in flaps) if (f.sim.Mesh != null) Destroy(f.sim.Mesh);
            flaps.Clear();
        }

        /// <summary>The flap simulations with their renderers (tests and editor checks).</summary>
        public IReadOnlyList<(KlocekWearFlapSim sim, MeshRenderer renderer)> Flaps => flaps;

        /// <summary>
        /// One frame of the wearables without the player loop (editor checks): builds them if the look changed,
        /// copies the joint render state and steps every cloth by <paramref name="dt"/>, drawn or not.
        /// </summary>
        public void TickForChecks(float dt)
        {
            if (character == null) character = GetComponent<BlockyCharacter>();
            if (character == null || !character.IsBuilt) return;
            if (builtVersion != lookVersion) BuildWear();
            UpdateAtlas();
            SyncWear();
            StepFlaps(dt, true);
        }

        void StepFlaps() => StepFlaps(Time.deltaTime, false);

        void StepFlaps(float dt, bool all)
        {
            if (flaps.Count == 0) return;
            var legR = Source(WearJoint.UpperLegR);
            var legL = Source(WearJoint.UpperLegL);
            bool right = legR == null || legR.enabled, left = legL == null || legL.enabled; // a severed leg pushes nothing
            foreach (var (sim, renderer) in flaps)
            {
                if (renderer == null || !renderer.enabled || (!all && !renderer.isVisible)) continue;
                sim.Simulate(renderer.transform, character.HipRight, character.KneeRight, character.HipLeft, character.KneeLeft, dt, false, right, left, character.transform.position.y);
            }
        }
    }
}
