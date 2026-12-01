using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>The faces and hands in the van: the nervous wait for the engine, the driver's work, the ride out.</summary>
    public sealed partial class GetawayDirector
    {
        /// <summary>The doors: the front ones pulled shut by whoever got in, the sliding door slammed behind the last one.</summary>
        void UpdateDoors(float t)
        {
            _rig.DoorL = _doorL < 0f ? VanLobbyTimeline.Open : Slammed(t, _doorL, VanLobbyTimeline.Open);
            _rig.DoorR = _doorR < 0f ? VanLobbyTimeline.Open : Slammed(t, _doorR, VanLobbyTimeline.Open);
            float shut = GetawayTimeline.SlideShut;
            _rig.Slide = t < shut - 0.32f ? 1f : t < shut ? 1f - CineKit.S(t, shut - 0.32f, shut) : 0f;
        }

        float _doorL = -1f, _doorR = -1f;

        static float Slammed(float t, float at, float open)
        {
            if (t < at - 0.22f) return open;
            if (t < at) { float k = (t - at + 0.22f) / 0.22f; return open * (1f - k * k); }
            float a = t - at;
            return Mathf.Max(0f, 0.012f * Mathf.Exp(-a * 18f) * Mathf.Sin(a * 60f));
        }

        // ================================================================ the passengers

        void SeatedLook(Rider r, float t, float dt)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank), floor = GetawayTimeline.FloorIt(crank);
            bool cranking = GetawayTimeline.Cranking(crank, t);
            float side = r.Seat % 2 == 0 ? -1f : 1f; // the window on this rider's side
            bool front = r.Seat == 1;
            float shotI = GetawayTimeline.ShotI(crank);
            r.NextLook -= dt;
            if (r.NextLook <= 0f)
            {
                // nervous: short, wide glances (the window, back through the rear glass, at the gate ahead, at the others)
                r.NextLook = (t < caught ? 0.35f : 0.8f) + (float)_rng.NextDouble() * (t < caught ? 0.8f : 1.6f);
                double roll = _rng.NextDouble();
                if (roll < 0.3) { r.WantYaw = side * (60f + 25f * (float)_rng.NextDouble()); r.WantPitch = -3f; }
                else if (roll < 0.55) { r.WantYaw = side * 125f; r.WantPitch = 0f; }
                else if (roll < 0.8) { r.WantYaw = ((float)_rng.NextDouble() - 0.5f) * 20f; r.WantPitch = 4f; }
                else { r.WantYaw = -side * 40f; r.WantPitch = 2f; }
            }
            float sd = GetawayTimeline.ShotD(crank);
            // something in the dark: the front passenger sees it first and points, the others turn to it
            if (t >= sd && t < caught + 0.9f) { r.WantYaw = front ? -4f : -side * 8f; r.WantPitch = 2f; }
            // backing out: some look back where they go, some keep their eyes on him; once away all look back at him
            if (t >= GetawayTimeline.ReverseAt(crank) && t < floor) { r.WantYaw = r.Phase > 4.5f ? side * 130f : side * 10f; r.WantPitch = 1f; }
            if (t >= floor + 0.8f && t < shotI + 1.5f) { r.WantYaw = side * 140f; r.WantPitch = 0f; }
            if (t >= shotI + 1.5f) { r.WantYaw = r.Phase * 7f % 40f - 20f; r.WantPitch = -6f; }
            float speed = t < caught ? 330f : 220f;
            r.LookYaw = Mathf.MoveTowards(r.LookYaw, r.WantYaw, speed * dt);
            r.LookPitch = Mathf.MoveTowards(r.LookPitch, r.WantPitch, 90f * dt);
            r.Flinch = Mathf.MoveTowards(r.Flinch, 0f, dt * 1.6f);
            r.Cheer = Mathf.MoveTowards(r.Cheer, 0f, dt * 0.55f);
            // out of breath after the sprint, settling over a few seconds; tense hunched breathing while it cranks
            float breath = Mathf.Clamp01(1f - (t - r.SeatedAt) / 4f) * 5f + (cranking ? 1.6f : 0.6f);
            var l = new VanSeating.Look
            {
                Yaw = r.LookYaw,
                Pitch = r.LookPitch + 2f * Mathf.Sin(t * 1.1f + r.Phase) - 14f * r.Flinch,
                Roll = (cranking ? 2.2f * Mathf.Sin(t * 29f + r.Phase) : 0f) + 6f * r.Flinch * Mathf.Sin(t * 31f),
                Lean = breath * Mathf.Sin(t * 5.2f + r.Phase) + (cranking ? 6f : 0f) - 10f * r.Flinch,
            };
            // the van's pull on the bodies: thrown forward as it backs off hard, back as it pulls away, sideways in the turn
            l.Lean += Mathf.Clamp(-_accel * 2.6f, -12f, 14f);
            l.Side += Mathf.Clamp(-_yawRate * _speed * 0.06f, -10f, 10f);
            if (t < caught && t > r.SeatedAt + 0.3f) Habit(r, ref l, t);
            if (front && t >= sd && t < caught + 0.5f)
            {
                // the front passenger: "there!" - the right arm out at the windscreen
                float k = CineKit.S(t, sd + 0.3f, sd + 0.6f) * (1f - CineKit.S(t, caught + 0.1f, caught + 0.45f));
                l.ReachRW = k;
                l.ReachR = new Vector3(0.1f, 0.68f, 0.66f);
            }
            if (r.Flinch > 0.05f)
            {
                // the hands come up in front of the face
                float f = Mathf.Clamp01(r.Flinch * 1.6f);
                l.ReachRW = Mathf.Max(l.ReachRW, f);
                l.ReachLW = Mathf.Max(l.ReachLW, f);
                l.ReachR = new Vector3(0.11f, 0.7f, 0.26f);
                l.ReachL = new Vector3(-0.12f, 0.66f, 0.27f);
            }
            if (r.Cheer > 0f)
            {
                float c = Mathf.Clamp01(r.Cheer * 2.5f) * Mathf.Clamp01((1f - r.Cheer) * 6f + 0.2f);
                float pump = 0.07f * Mathf.Sin(t * 13f + r.Phase);
                l.ReachRW = l.ReachLW = c;
                l.ReachR = new Vector3(0.24f, 0.98f + pump, 0.12f);
                l.ReachL = new Vector3(-0.24f, 0.98f - pump, 0.12f);
                l.Pitch -= 10f * c;
            }
            else if (t >= shotI + 1.5f && r.Phase < 4.5f)
            {
                // the ones not cheering slump back and blow out their cheeks
                float s = CineKit.S(t, shotI + 1.5f, shotI + 2.3f);
                l.Lean -= 9f * s;
                l.Pitch -= 12f * s;
            }
            r.Look = l;
        }

        /// <summary>What the hands do while the starter grinds.</summary>
        static void Habit(Rider r, ref VanSeating.Look l, float t)
        {
            switch (r.Habit)
            {
                case 0: // gripping the seat in front / the dash
                    l.ReachRW = l.ReachLW = 1f;
                    float z = r.Seat <= 1 ? 0.62f : 0.6f;
                    l.ReachR = new Vector3(0.14f, 0.66f, z);
                    l.ReachL = new Vector3(-0.14f, 0.66f, z);
                    l.Lean += 6f;
                    break;
                case 1: // biting the nails
                    l.ReachRW = 1f;
                    l.ReachR = new Vector3(0.03f + 0.01f * Mathf.Sin(t * 9f), 0.71f, 0.19f);
                    l.Pitch += 7f;
                    break;
                case 2: // arms hugged round the body
                    l.ReachRW = l.ReachLW = 1f;
                    l.ReachR = new Vector3(-0.13f, 0.47f, 0.16f);
                    l.ReachL = new Vector3(0.13f, 0.45f, 0.15f);
                    l.Lean += 4f;
                    break;
                default: // drumming on the knees
                    l.ReachRW = l.ReachLW = 1f;
                    l.ReachR = new Vector3(0.15f, 0.27f + 0.03f * Mathf.Abs(Mathf.Sin(t * 11f)), 0.31f);
                    l.ReachL = new Vector3(-0.15f, 0.27f + 0.03f * Mathf.Abs(Mathf.Sin(t * 11f + 1.3f)), 0.31f);
                    break;
            }
        }

        // ================================================================ the driver

        Vector3 SeatSpace(Vector3 world) => _van.Parts.Seats[0].InverseTransformPoint(world);

        void DriverLook(Rider r, float t)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank), floor = GetawayTimeline.FloorIt(crank);
            float shotI = GetawayTimeline.ShotI(crank);
            var l = new VanSeating.Look { Lean = 3f * Mathf.Sin(t * 5f) * Mathf.Clamp01(1f - (t - r.SeatedAt) / 3f) };
            // pulls his door shut
            float door = CineKit.S(t, _doorL - 0.45f, _doorL - 0.25f) * (1f - CineKit.S(t, _doorL + 0.05f, _doorL + 0.35f));
            if (door > 0f)
            {
                l.ReachLW = door;
                l.ReachL = SeatSpace(_rig.DoorInnerPull(true));
                l.Yaw = -50f * door;
                l.Side = -14f * door * (1f - CineKit.S(t, _doorL - 0.22f, _doorL));
            }
            // the key: reaches, misses the slot (a look down at it), gets it in, turns it on, holds it on the starter
            Vector3 key = SeatSpace(_van.Parts.Key.TransformPoint(new Vector3(0.01f, 0f, -0.035f)));
            float reach = CineKit.S(t, GetawayTimeline.KeyReach, GetawayTimeline.KeyReach + 0.2f) * (1f - CineKit.S(t, caught + 0.1f, caught + 0.4f));
            if (reach > 0f)
            {
                Vector3 miss = key + new Vector3(-0.05f, -0.045f, 0f);
                float onSlot = CineKit.S(t, GetawayTimeline.KeyMiss + 0.12f, GetawayTimeline.KeyIn);
                l.ReachRW = reach;
                l.ReachR = Vector3.Lerp(miss, key, onSlot) + new Vector3(0f, 0.012f * Mathf.Sin(t * 37f), 0f) * (1f - onSlot);
                l.Pitch += 18f * reach * (1f - 0.6f * CineKit.S(t, GetawayTimeline.KeyOn, GetawayTimeline.KeyOn + 0.4f));
                l.Yaw += 12f * reach;
                l.Lean += 8f * reach;
            }
            if (GetawayTimeline.Cranking(crank, t)) { l.Roll += 2.6f * Mathf.Sin(t * 29f); l.Lean += 5f; }
            if (GetawayTimeline.Paused(crank, t, out float pf, out float pt))
            {
                // off the key: two slaps on the top of the wheel, a look back at them
                float k = Mathf.InverseLerp(pf, pt, t);
                Vector3 top = SeatSpace(_van.Parts.SteeringWheel.TransformPoint(new Vector3(0f, VanModel.WheelRim, -0.02f)));
                float slap = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f));
                l.ReachR = top + new Vector3(0f, 0.09f * slap, -0.05f * slap);
                l.Pitch += 14f * Mathf.Sin(k * Mathf.PI);
                l.Yaw += 40f * CineKit.S(k, 0.55f, 0.8f);
            }
            if (t > caught && t < caught + 1.2f) l.Lean -= 9f * Mathf.Sin(Mathf.Clamp01((t - caught - 0.2f) / 0.9f) * Mathf.PI); // the killer in the lamps
            // the gear stick: into reverse with a crunch, then into first, later second
            Vector3 knob = SeatSpace(V(new Vector3(-0.09f, 0.98f, 1.09f)));
            float g2 = GetawayTimeline.SecondGear(crank);
            float gear = CineKit.S(t, caught + 0.35f, caught + 0.55f) * (1f - CineKit.S(t, GetawayTimeline.ReverseAt(crank) - 0.05f, GetawayTimeline.ReverseAt(crank) + 0.2f))
                         + CineKit.S(t, GetawayTimeline.FirstGear(crank) - 0.25f, GetawayTimeline.FirstGear(crank)) * (1f - CineKit.S(t, floor - 0.1f, floor + 0.15f))
                         + CineKit.S(t, g2 - 0.2f, g2) * (1f - CineKit.S(t, g2 + 0.25f, g2 + 0.5f));
            float grind = t > GetawayTimeline.Grind(crank) - 0.05f && t < GetawayTimeline.Grind(crank) + 0.3f ? 0.012f * Mathf.Sin(t * 70f) : 0f;
            // backing out: turned round over the right shoulder, the right arm over the passenger's backrest
            float back = CineKit.S(t, GetawayTimeline.ReverseAt(crank) - 0.1f, GetawayTimeline.ReverseAt(crank) + 0.3f) * (1f - CineKit.S(t, GetawayTimeline.ReverseEnd(crank) - 0.4f, GetawayTimeline.ReverseEnd(crank)));
            if (back > 0f)
            {
                l.ReachRW = back;
                l.ReachR = new Vector3(0.62f, 0.7f, -0.16f);
                l.Yaw += 100f * back;
                l.Side += 7f * back;
                l.Pitch -= 4f * back;
            }
            if (gear > 0f)
            {
                Vector3 from = l.ReachRW > 0.01f ? l.ReachR : knob;
                l.ReachR = Vector3.Lerp(from, knob + new Vector3(grind, 0f, 0f), Mathf.Clamp01(gear));
                l.ReachRW = Mathf.Max(l.ReachRW, Mathf.Clamp01(gear));
                l.Pitch += 6f * gear;
            }
            if (t >= floor)
            {
                // foot to the floor: hunched over the wheel, willing it on; a glance in the mirror; then the breath out
                float urge = CineKit.S(t, floor, floor + 0.4f) * (1f - CineKit.S(t, shotI + 1f, shotI + 2f));
                l.Lean += 9f * urge + 1.5f * Mathf.Sin(t * 17f) * urge;
                float mirror = Mathf.Max(0f, Mathf.Sin((t - floor - 2.2f) * 1.3f)) * CineKit.S(t, floor + 2f, floor + 2.4f);
                l.Yaw += 16f * mirror;
                l.Pitch -= 9f * mirror;
                l.Lean -= 7f * CineKit.S(t, shotI + 1.2f, shotI + 2.2f);
            }
            l.Lean += Mathf.Clamp(-_accel * 2.0f, -10f, 12f);
            l.Side += Mathf.Clamp(-_yawRate * _speed * 0.05f, -8f, 8f);
            r.Look = l;
        }
    }
}
