using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: furnishing. Each room is laid out in its own frame (<see cref="SchoolFrame"/>: u = metres from the
    /// wall the room faces, v = from the left wall when looking at it), so one recipe serves rooms turned any way.
    /// Nothing is put in front of a door (<see cref="SchoolFree"/>). This file: the frame, the helpers, the dispatch
    /// by <see cref="SchoolUse"/>; the recipes live in the School* room files.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private readonly struct SchoolFrame
        {
            public readonly SchoolRoom Room;
            public readonly float L, Wd, Yaw; // depth from the front wall, width, yaw of "looking at the front wall"

            public SchoolFrame(SchoolRoom r)
            {
                Room = r;
                bool ns = r.Front == 'N' || r.Front == 'S';
                L = ns ? r.R.height : r.R.width;
                Wd = ns ? r.R.width : r.R.height;
                Yaw = r.Front == 'N' ? 0f : r.Front == 'S' ? 180f : r.Front == 'W' ? 270f : 90f;
            }

            public Vector2 P(float u, float v)
            {
                var q = Room.R;
                switch (Room.Front)
                {
                    case 'N': return new Vector2(q.xMin + v, q.yMin + u);
                    case 'S': return new Vector2(q.xMax - v, q.yMax - u);
                    case 'W': return new Vector2(q.xMin + u, q.yMax - v);
                    default: return new Vector2(q.xMax - u, q.yMin + v);
                }
            }
        }

        private static SchoolFrame _fr;
        private static System.Random _rnd = new(1);

        /// <summary>Prototype names with numbers in them: always with a dot, whatever the system language.</summary>
        private static string SKey(FormattableString text) => FormattableString.Invariant(text);

        private static float Rn(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);
        private static bool Chance(float p) => _rnd.NextDouble() < p;

        /// <summary>Distance from a plan point to the nearest opening of the storey (doors only, or windows only).</summary>
        private static float SchoolGapDistance(Vector2 p, bool windows)
        {
            float best = 99f;
            foreach (var g in _scGaps)
            {
                if (g.Window != windows || (!windows && g.Bottom > 3f)) continue;
                float along = g.Horizontal ? p.x : p.y, across = g.Horizontal ? p.y : p.x;
                float d = Mathf.Max(g.From - along, 0f, along - g.To);
                best = Mathf.Min(best, Mathf.Sqrt(d * d + (across - g.C) * (across - g.C)));
            }
            return best;
        }

        /// <summary>True when the plan point keeps <paramref name="radius"/> m clear of every doorway.</summary>
        private static bool SchoolFree(Vector2 p, float radius) => SchoolGapDistance(p, false) >= radius;

        private static bool SchoolByWindow(Vector2 p, float radius) => SchoolGapDistance(p, true) < radius;

        /// <summary>Places a prototype in the current room's frame; skipped (null) when it would stand in a doorway.</summary>
        private static GameObject FPut(string key, Action build, float u, float v, float rel = 0f, float h = 0f, float clear = 0.9f)
        {
            var p = _fr.P(u, v);
            if (clear > 0f && !SchoolFree(p, clear)) return null;
            return Put(key, build, p.x, p.y, _fr.Yaw + rel, h);
        }

        private static GameObject FPut(Action build, float u, float v, float rel = 0f, float h = 0f, float clear = 0.9f) => FPut(build.Method.Name, build, u, v, rel, h, clear);

        private static GameObject FCabinet(float u, float v, float rel, bool open) => FPut(open ? "CabinetOpen" : "Cabinet", () => SchoolCabinet(open), u, v, rel, 0f, 1f);

        private static GameObject FRack(float u, float v, float rel, int load) => FPut("Rack" + load, () => SchoolRack(load), u, v, rel, 0f, 1.1f);

        private static GameObject FTable(float u, float v, float rel, float w = 1.6f, float d = 0.8f, float h = 0.75f, float clear = 1f) =>
            FPut(SKey($"Table_{w:0.0}_{d:0.0}_{h:0.00}"), () => SchoolTable(w, d, h, SM.Wood), u, v, rel, 0f, clear);

        /// <summary>Tips a placed piece over: lying on its back / side, pushed a little, lifted so it rests on the floor.</summary>
        private static void SchoolTopple(GameObject go, float lift, bool sideways = false)
        {
            if (go == null) return;
            go.transform.rotation = Quaternion.Euler(0f, go.transform.eulerAngles.y + Rn(-40f, 40f), 0f) * (sideways ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(-90f, 0f, 0f));
            go.transform.position += Vector3.up * lift;
        }

        private static void SchoolNudge(GameObject go, float shift, float turn)
        {
            if (go == null) return;
            go.transform.position += new Vector3(Rn(-shift, shift), 0f, Rn(-shift, shift));
            go.transform.rotation = Quaternion.Euler(0f, go.transform.eulerAngles.y + Rn(-turn, turn), 0f);
        }

        /// <summary>
        /// The plan coordinate of the inner wall face of a room's side at <paramref name="along"/>, NaN where there is
        /// no wall (the room runs on into a corridor).
        /// </summary>
        private static float SchoolWallFace(SchoolRoom r, char side, float along)
        {
            bool h = side == 'N' || side == 'S';
            float c = r.Coord(side), t = SchoolPlan.Wall, into = side == 'N' || side == 'W' ? 1f : -1f, outs = c - into * 0.3f;
            if (r.Kind == SchoolKind.Room || r.Kind == SchoolKind.Stair) return c + into * t;
            var nb = h ? SchoolPlan.Neighbour(_scRooms, along, outs, r) : SchoolPlan.Neighbour(_scRooms, outs, along, r);
            if (nb == null) return c + into * t;
            return SchoolDrawsWall(nb, SchoolOpposite(side), c) ? c : float.NaN;
        }

        private static void SchoolFurnish(List<SchoolRoom> rooms)
        {
            int index = 0;
            _scGraffitiCount = _scBloodCount = 0;
            foreach (var r in rooms)
            {
                _fr = new SchoolFrame(r);
                _rnd = new System.Random(r.Floor * 1000 + 37 * index++ + 11);
                switch (r.Use)
                {
                    case SchoolUse.Class: SchoolClassroom(); break;
                    case SchoolUse.Corridor: case SchoolUse.BackCorridor: SchoolCorridor(r); break;
                    case SchoolUse.Hall: SchoolHall(r); break;
                    case SchoolUse.Nook: SchoolNook(r); break;
                    case SchoolUse.Chem: case SchoolUse.Bio: case SchoolUse.Physics: SchoolLab(r); break;
                    case SchoolUse.ChemStore: SchoolChemStore(); break;
                    case SchoolUse.Music: SchoolMusicRoom(); break;
                    case SchoolUse.Art: SchoolArtRoom(); break;
                    case SchoolUse.Computers: SchoolComputerRoom(); break;
                    case SchoolUse.Library: SchoolLibrary(); break;
                    case SchoolUse.Reading: SchoolReadingRoom(); break;
                    case SchoolUse.Aula: SchoolAula(r); break;
                    case SchoolUse.Radio: SchoolRadioRoom(); break;
                    case SchoolUse.Attic: SchoolAttic(); break;
                    case SchoolUse.Wc: SchoolToilets(r); break;
                    case SchoolUse.Closet: SchoolCloset(); break;
                    case SchoolUse.Nurse: SchoolNurse(); break;
                    case SchoolUse.Office: case SchoolUse.Head: SchoolOffice(r); break;
                    case SchoolUse.Staff: SchoolStaffRoom(); break;
                    case SchoolUse.Shop: SchoolShop(); break;
                    case SchoolUse.Porter: SchoolPorter(); break;
                    case SchoolUse.Canteen: SchoolCanteen(); break;
                    case SchoolUse.Kitchen: SchoolKitchen(); break;
                    case SchoolUse.Lockers: SchoolChangingRoom(); break;
                    case SchoolUse.GymStore: SchoolGymStore(); break;
                    case SchoolUse.Gym: SchoolGym(r); break;
                    case SchoolUse.Balcony: SchoolBalcony(r); break;
                    case SchoolUse.GymRoof: SchoolGymRoof(r); break;
                    case SchoolUse.Boiler: SchoolBoilerRoom(); break;
                    case SchoolUse.Coal: SchoolCoalStore(); break;
                    case SchoolUse.Switchboard: SchoolSwitchRoom(); break;
                    case SchoolUse.Shelter: SchoolShelter(); break;
                    case SchoolUse.Cages: SchoolCages(r); break;
                    case SchoolUse.Pantry: SchoolPantry(); break;
                    case SchoolUse.Workshop: SchoolWorkshop(); break;
                    case SchoolUse.Archive: SchoolArchive(); break;
                    case SchoolUse.Tunnel: SchoolTunnel(r); break;
                    case SchoolUse.Showers: SchoolShowers(r); break;
                    case SchoolUse.Weights: SchoolWeightRoom(); break;
                }
                if (r.Kind != SchoolKind.Roof && r.Kind != SchoolKind.Deck && r.Use != SchoolUse.Tunnel) { SchoolDecay(r); SchoolDetails(r); } // MultiplayerBuilder.SchoolDecay.cs / SchoolDetails.cs
            }
            Debug.Log($"[School] floor {_scFloor}: {_scGraffitiCount} graffiti, {_scBloodCount} blood marks");
        }
    }
}
