using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Drives one minibus (<see cref="VanModel"/>): the front doors on their hinges (0 shut .. 1 wide open), the
    /// sliding door (pops out, then runs back on its rail), wheel spin and steering (the steering wheel turns with
    /// it), the ignition key, head / tail / brake lamps with real spot lights, the dome and the dash glow, and the
    /// body on its springs: <see cref="Kick"/> (a slammed door, someone climbing in), <see cref="Crank"/> (the
    /// starter's compression pulses), <see cref="Rumble"/> (a rough idle with the odd stumble) and road shake.
    /// A pine-tree air freshener swings under the mirror. Everything is set by the caller and applied in LateUpdate.
    /// </summary>
    public sealed class VanRig : MonoBehaviour
    {
        public VanModel.Parts Parts { get; private set; }

        [Range(0f, 1f)] public float DoorL, DoorR, Slide;
        /// <summary>Front wheel angle, degrees (+ = right).</summary>
        public float Steer;
        /// <summary>Wheel roll, degrees (add distance / radius).</summary>
        public float Spin;
        float _lastSpin, _shownSpin;
        const float MaxRollStep = 24f;
        /// <summary>Key: 0 off, 1 on, 1.3 = held on the starter.</summary>
        public float KeyTurn;
        public bool Head, Tail, Brake;
        [Range(0f, 1f)] public float Dome, Dash;
        /// <summary>Engine running: 0 off .. 1 idle (rough), more = revving.</summary>
        public float Rumble;
        /// <summary>Starter turning the engine over: 0..1.</summary>
        public float Crank;
        /// <summary>Speed for the road shake (m/s).</summary>
        public float Speed;
        /// <summary>Extra light intensity of the head lamps (dims while cranking).</summary>
        public float HeadPower = 1f;

        const float MaxDoor = 68f;
        static readonly Vector3 Pivot = new Vector3(0f, 0.75f, 0f);

        // springs: heave, pitch, roll (value, velocity)
        float _h, _hv, _p, _pv, _r, _rv, _t, _stumble, _stumbleAt = 1.2f;
        Light _spotL, _spotR, _tailLight;
        Transform _tree;
        float _treeA, _treeV, _treeB, _treeBV;
        Vector3 _lastBodyPos;

        public void Init(VanModel.Parts p)
        {
            Parts = p;
            _spotL = HeadSpot("HeadSpotL", -0.67f);
            _spotR = HeadSpot("HeadSpotR", 0.67f);
            var tl = VanModel.Node("TailLight", p.Body, p.Body.gameObject.layer);
            tl.localPosition = new Vector3(0f, 0.85f, VanModel.ZR - 0.25f);
            _tailLight = tl.gameObject.AddComponent<Light>();
            _tailLight.type = LightType.Point;
            _tailLight.color = new Color(1f, 0.08f, 0.05f);
            _tailLight.range = 3f;
            _tailLight.shadows = LightShadows.None;
            _tailLight.enabled = false;
            _tree = VanModel.BuildFreshener(p.Body);
            Apply(0f);
        }

        Light HeadSpot(string name, float x)
        {
            var t = VanModel.Node(name, Parts.Body, Parts.Body.gameObject.layer);
            t.localPosition = new Vector3(x, 0.74f, VanModel.ZF + 0.12f);
            t.localRotation = Quaternion.Euler(7f, x > 0f ? 4f : -4f, 0f);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 62f;
            l.range = 34f;
            l.color = new Color(1f, 0.88f, 0.66f);
            l.intensity = 0f;
            l.shadows = x < 0f ? LightShadows.Soft : LightShadows.None;
            l.enabled = false;
            return l;
        }

        /// <summary>An impulse on the body (car space point, car space direction, roughly m/s).</summary>
        public void Kick(Vector3 point, Vector3 impulse)
        {
            Vector3 arm = point - Pivot;
            _hv += impulse.y * 0.6f;
            // roll from sideways pushes and downward pushes off the centre line, pitch likewise along the car
            _rv += (-impulse.x * arm.y * 2.4f + impulse.y * arm.x * 1.6f) * 9f;
            _pv += (impulse.z * arm.y * 1.6f - impulse.y * arm.z * 1.1f) * 9f;
        }

        void LateUpdate() => Apply(Time.deltaTime);

        /// <summary>Applies the current settings now (editor shots, a snap after teleporting).</summary>
        public void ApplyNow() => Apply(0f);

        void Apply(float dt)
        {
            var p = Parts;
            if (p == null) return;
            _t += dt;
            // ---- springs (about 1.4 Hz, lightly damped worn shocks)
            Spring(ref _h, ref _hv, 9f, 3.2f, dt);
            Spring(ref _p, ref _pv, 9f, 2.6f, dt);
            Spring(ref _r, ref _rv, 8.6f, 2.2f, dt);
            float rx = _p, rz = _r, hy = _h;
            if (Crank > 0f)
            {
                // compression strokes: a lurch every quarter turn at ~4.5 Hz, the whole body rocking on its mounts
                float ph = _t * 4.6f * Mathf.PI * 2f;
                float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(ph * 0.5f)), 6f);
                rz += Crank * (0.55f * pulse - 0.2f);
                rx += Crank * 0.12f * Mathf.Sin(ph);
                hy += Crank * 0.004f * pulse;
            }
            if (Rumble > 0f)
            {
                float f = _t * 31f;
                rz += Rumble * 0.16f * (Mathf.PerlinNoise(f, 1.7f) - 0.5f) * 2f;
                rx += Rumble * 0.08f * (Mathf.PerlinNoise(f, 6.3f) - 0.5f) * 2f;
                hy += Rumble * 0.0015f * (Mathf.PerlinNoise(f, 9.1f) - 0.5f);
                // a tired engine misfires now and then: a short shudder
                _stumbleAt -= dt;
                if (_stumbleAt <= 0f) { _stumble = 1f; _stumbleAt = 0.9f + Mathf.PerlinNoise(_t, 3f) * 1.6f; }
                _stumble = Mathf.MoveTowards(_stumble, 0f, dt * 6f);
                rz += Rumble * _stumble * 0.35f * Mathf.Sin(_t * 55f);
            }
            if (Speed > 0.1f)
            {
                float f = _t * (4f + Speed * 0.6f);
                hy += Mathf.Min(1f, Speed / 8f) * 0.008f * (Mathf.PerlinNoise(f, 2.2f) - 0.5f);
                rz += Mathf.Min(1f, Speed / 8f) * 0.5f * (Mathf.PerlinNoise(f, 4.4f) - 0.5f);
                rx += Mathf.Min(1f, Speed / 8f) * 0.3f * (Mathf.PerlinNoise(f, 8.8f) - 0.5f);
            }
            var rot = Quaternion.Euler(rx, 0f, rz);
            p.Body.localRotation = rot;
            p.Body.localPosition = Pivot - rot * Pivot + Vector3.up * hy;

            // ---- doors, wheels, steering, key
            p.DoorFL.localRotation = Quaternion.Euler(0f, Ease(DoorL) * MaxDoor, 0f);
            p.DoorFR.localRotation = Quaternion.Euler(0f, -Ease(DoorR) * MaxDoor, 0f);
            float pop = Mathf.Clamp01(Slide / 0.14f), run = Mathf.Clamp01((Slide - 0.1f) / 0.9f);
            pop = pop * pop * (3f - 2f * pop);
            p.Slide.localPosition = new Vector3(0.065f * pop, 0f, -0.035f * pop - 1.24f * run);
            p.Slide.localRotation = Quaternion.Euler(0f, 2.5f * pop * (1f - run), 0f);
            // The shown roll turns at most MaxRollStep a frame: the steel wheel's six windows repeat every 60 deg, so a real
            // 45-60 deg a frame (30-40 km/h at 30 fps) would look frozen or spinning backwards (the wagon-wheel effect).
            float roll = Spin - _lastSpin;
            _lastSpin = Spin;
            if (Mathf.Abs(roll) > 360f) roll = 0f; // a reset or a jump
            _shownSpin = Mathf.Repeat(_shownSpin + Mathf.Clamp(roll, -MaxRollStep, MaxRollStep), 360f);
            for (int i = 0; i < 4; i++) if (p.Wheels[i] != null) p.Wheels[i].localRotation = Quaternion.Euler(_shownSpin, 0f, 0f);
            for (int i = 0; i < 2; i++) if (p.Steer[i] != null) p.Steer[i].localRotation = Quaternion.Euler(0f, Steer, 0f);
            p.SteeringWheel.localRotation = VanModel.WheelRest * Quaternion.Euler(0f, 0f, -Steer * 14f);
            p.Key.localRotation = VanModel.KeyRest * Quaternion.Euler(0f, 0f, -KeyTurn * 70f);

            // ---- lamps
            float hp = Mathf.Clamp01(HeadPower);
            p.HeadGlow.color = Head ? new Color(1f, 0.93f, 0.78f) * (0.35f + 0.65f * hp) : new Color(0f, 0f, 0f, 0f);
            p.TailGlow.color = Tail ? new Color(0.8f, 0.06f, 0.04f, 0.72f) : new Color(0f, 0f, 0f, 0f);
            p.BrakeGlow.color = Brake ? new Color(1f, 0.14f, 0.09f, 0.88f) : new Color(0f, 0f, 0f, 0f);
            p.DomeGlow.color = Dome > 0.01f ? new Color(1f, 0.86f, 0.6f, Dome) : new Color(0f, 0f, 0f, 0f);
            p.DashGlow.color = Dash > 0.01f ? new Color(0.45f, 1f, 0.55f, 0.22f * Dash) : new Color(0f, 0f, 0f, 0f);
            foreach (var l in new[] { _spotL, _spotR })
            {
                l.enabled = Head;
                l.intensity = Head ? 2.4f * (0.3f + 0.7f * hp) : 0f;
            }
            _tailLight.enabled = Tail || Brake;
            _tailLight.intensity = Brake ? 1.2f : 0.45f;
            p.Dome.enabled = Dome > 0.01f;
            p.Dome.intensity = Dome * 0.9f;

            // ---- the lucky cat on the dash waves forever (battery)
            if (p.CatPaw != null) p.CatPaw.localRotation = Quaternion.Euler(-10f + 28f * Mathf.Sin(_t * 7.2f), 0f, 0f);

            // ---- air freshener: a pendulum driven by the body's motion
            if (_tree != null && dt > 0f)
            {
                Vector3 bp = p.Body.TransformPoint(new Vector3(0f, 1.6f, 0.74f));
                Vector3 acc = (bp - _lastBodyPos) / dt;
                _lastBodyPos = bp;
                Vector3 local = p.Body.InverseTransformDirection(acc);
                _treeV += (-_treeA * 30f - _treeV * 1.2f) * dt - local.z * 0.6f * dt * 10f;
                _treeBV += (-_treeB * 30f - _treeBV * 1.2f) * dt + local.x * 0.6f * dt * 10f;
                _treeA = Mathf.Clamp(_treeA + _treeV * dt, -0.7f, 0.7f);
                _treeB = Mathf.Clamp(_treeB + _treeBV * dt, -0.7f, 0.7f);
                _tree.localRotation = Quaternion.Euler(_treeA * Mathf.Rad2Deg, 0f, _treeB * Mathf.Rad2Deg);
            }
        }

        static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        static void Spring(ref float x, ref float v, float w, float damp, float dt)
        {
            if (dt <= 0f) return;
            int steps = Mathf.CeilToInt(dt / 0.008f);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                v += (-w * w * x - damp * v) * h;
                x += v * h;
            }
        }

        /// <summary>World point of a car-space point on a front door, following the door as it swings.</summary>
        public Vector3 OnDoor(bool left, Vector3 carPoint) => (left ? Parts.DoorFL : Parts.DoorFR).TransformPoint(carPoint - VanModel.HingePoint(left));

        /// <summary>World point of a front door's outer handle (for the hand reaching it).</summary>
        public Vector3 DoorHandle(bool left) => OnDoor(left, new Vector3(left ? -1.01f : 1.01f, 0.98f, VanModel.ZDoorR + 0.16f));

        /// <summary>World point on the armrest pull inside a front door (where the hand pulls it shut).</summary>
        public Vector3 DoorInnerPull(bool left) => OnDoor(left, new Vector3(left ? -0.86f : 0.86f, 0.98f, VanModel.ZDoorR + 0.3f));

        /// <summary>World point of the sliding door handle.</summary>
        public Vector3 SlideHandle => Parts.Slide.TransformPoint(new Vector3(1.0f, 0.98f, VanModel.ZSlideF - 0.14f));
    }
}
