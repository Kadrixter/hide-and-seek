using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Effects of the old minibus: the exhaust (a thin grey-blue haze at idle that follows <see cref="VanRig.Rumble"/>,
    /// a thick black puff when it catches or revs), rust flakes shaken off the sill by a slammed door, a little dust
    /// on the ground.
    /// </summary>
    public sealed class VanFx : MonoBehaviour
    {
        VanRig _rig;
        ParticleSystem _ps;
        float _burst;

        /// <summary>The exhaust of this van (made on first use, lives under the exhaust tip).</summary>
        public static VanFx Exhaust(VanRig rig)
        {
            var fx = rig.Parts.ExhaustTip.GetComponent<VanFx>();
            if (fx != null) return fx;
            fx = rig.Parts.ExhaustTip.gameObject.AddComponent<VanFx>();
            fx._rig = rig;
            fx._ps = MakeSmoke(rig.Parts.ExhaustTip);
            return fx;
        }

        /// <summary>A thick black puff (1 = the first catch).</summary>
        public void Burst(float strength)
        {
            _burst = Mathf.Max(_burst, strength);
            var main = _ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.06f, 0.06f, 0.065f, 0.9f), new Color(0.14f, 0.14f, 0.15f, 0.8f));
            _ps.Emit(Mathf.RoundToInt(26 * strength));
        }

        void LateUpdate()
        {
            if (_rig == null || _ps == null) return;
            _burst = Mathf.MoveTowards(_burst, 0f, Time.deltaTime * 1.2f);
            var main = _ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                Color.Lerp(new Color(0.42f, 0.45f, 0.5f, 0.28f), new Color(0.08f, 0.08f, 0.09f, 0.85f), _burst),
                Color.Lerp(new Color(0.3f, 0.32f, 0.36f, 0.2f), new Color(0.15f, 0.15f, 0.16f, 0.7f), _burst));
            var em = _ps.emission;
            em.rateOverTime = _rig.Rumble > 0.01f ? 7f + 12f * _rig.Rumble + 40f * _burst : 0f;
        }

        static ParticleSystem MakeSmoke(Transform tip)
        {
            var go = new GameObject("ExhaustSmoke");
            go.transform.SetParent(tip, false);
            go.transform.localRotation = Quaternion.LookRotation(Vector3.back + Vector3.down * 0.15f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.015f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 5f));
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.08f), new GradientAlphaKey(0.35f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.5f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = FxUtil.Soft;
            r.sortingFudge = 2f;
            ps.Play();
            return ps;
        }

        /// <summary>Rust flakes shaken loose: small brown-orange bits tumbling to the ground.</summary>
        public static void RustFlakes(Vector3 at, Vector3 outward, int count)
        {
            var go = new GameObject("RustFlakes");
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(outward + Vector3.down * 0.3f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.024f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.17f, 0.06f), new Color(0.22f, 0.09f, 0.04f));
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, count), new ParticleSystem.Burst(0.12f, count / 3) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.9f, 0.05f, 0.05f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = new Material(Shader.Find("Sprites/Default")) { name = "RustFlake" };
            ps.Play();
        }

        public static void Dust(Vector3 at, float size) => DustFx.Puff(at, Vector3.up, 10, 0.5f, 0.25f * size);
    }
}
