using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// Round card table built at runtime (garage look like the chess table: satin charcoal, steel, red vinyl stools):
    /// a padded rail round a green felt, a steel pedestal on a round foot, six stools round it (seat s at
    /// <see cref="PanTable.SeatAngle"/>), the chess table's pendant lamp above. Local space: origin on the floor under the
    /// table centre. Colliders: an octagon of two boxes (the table) and an invisible blocker above it.
    /// </summary>
    public sealed class PanTableModel
    {
        public const float TopY = 0.64f, R = 0.6f, RailW = 0.07f;
        public const float SurfaceY = TopY + 0.004f;
        public const float StoolR = R + 0.29f;
        public const float FeltR = R - RailW;

        public Transform Root, Cards;
        public TableKit Kit;
        public Material CardMat, Felt;

        public static PanTableModel Build(Transform root, Material template)
        {
            int style = LobbyLayout.Garage ? TableKit.GarageStyle : 0;
            var m = new PanTableModel { Root = root, Kit = new TableKit(template, root.gameObject.layer, style) };
            var k = m.Kit;
            m.Felt = k.Mat(new Color(0.07f, 0.27f, 0.15f), 0f, 0.06f, BoardArt.Felt);
            m.Felt.mainTextureScale = new Vector2(6f, 6f);
            var rail = k.Garage ? k.Mat(new Color(0.06f, 0.06f, 0.065f), 0.05f, 0.5f, BoardArt.Leather) : k.Leather;

            // Felt disc, slightly above the top so it never fights with the rail.
            k.Part("Felt", root, BoardMeshes.Lathe("pan_felt", new List<Vector2>
            {
                new(FeltR + 0.004f, TopY - 0.01f), new(FeltR, SurfaceY), new(FeltR, SurfaceY), new(0f, SurfaceY),
            }, 64, 6f), m.Felt, Vector3.zero);
            // Padded rail (vinyl) round the felt, with a bullnose outer edge.
            var railP = new List<Vector2>();
            railP.Add(new Vector2(FeltR - 0.004f, TopY - 0.045f));
            railP.Add(new Vector2(R - 0.02f, TopY - 0.045f));
            BoardMeshes.Arc(railP, R - 0.02f, TopY - 0.01f, 0.035f, -90f, 0f, 5);
            BoardMeshes.Arc(railP, R - 0.035f, TopY - 0.01f, 0.05f, 0f, 90f, 8);
            BoardMeshes.Arc(railP, FeltR + 0.012f, TopY + 0.026f, 0.014f, 90f, 200f, 5);
            railP.Add(new Vector2(FeltR - 0.002f, TopY - 0.004f));
            k.Part("Rail", root, BoardMeshes.Lathe("pan_rail", railP, 64, 3f), rail, Vector3.zero);
            // Dark wood / charcoal apron under the rail (what the knees see).
            k.Part("Apron", root, BoardMeshes.Lathe("pan_apron", new List<Vector2>
            {
                new(0.1f, TopY - 0.1f), new(R - 0.06f, TopY - 0.1f), new(R - 0.06f, TopY - 0.1f), new(R - 0.05f, TopY - 0.045f), new(0.1f, TopY - 0.045f),
            }, 48, 2f), k.TableWood, Vector3.zero);
            // Steel pedestal on a round foot.
            k.Part("Pedestal", root, BoardMeshes.Lathe("pan_pedestal", new List<Vector2>
            {
                new(0f, 0f), new(0.31f, 0f), new(0.31f, 0f), new(0.32f, 0.012f), new(0.29f, 0.03f), new(0.12f, 0.055f), new(0.06f, 0.09f),
                new(0.048f, 0.14f), new(0.045f, TopY - 0.2f), new(0.055f, TopY - 0.17f), new(0.048f, TopY - 0.15f), new(0.05f, TopY - 0.13f),
                new(0.16f, TopY - 0.1f), new(0.16f, TopY - 0.1f), new(0f, TopY - 0.1f),
            }, 40, 2f), k.LegWood, Vector3.zero);
            k.Part("PedestalRing", root, BoardMeshes.Lathe("pan_pedring", new List<Vector2>
            {
                new(0.046f, 0.3f), new(0.06f, 0.3f), new(0.064f, 0.31f), new(0.06f, 0.32f), new(0.046f, 0.32f),
            }, 32, 2f), k.Brass, Vector3.zero);

            for (int s = 0; s < PanGame.Seats; s++)
            {
                float a = PanTable.SeatAngle(s) * Mathf.Deg2Rad;
                k.Stool(root, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * StoolR);
            }

            // Collision: an octagon (two boxes), plus the blocker so nobody stands on the table.
            for (int i = 0; i < 2; i++)
            {
                var g = new GameObject("TableCollider") { layer = root.gameObject.layer };
                g.transform.SetParent(root, false);
                g.transform.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
                var c = g.AddComponent<BoxCollider>();
                c.center = new Vector3(0f, (TopY + 0.03f) * 0.5f, 0f);
                c.size = new Vector3(R * 1.9f, TopY + 0.03f, R * 1.9f);
                var bl = new GameObject("TableBlocker") { layer = 2 };
                bl.transform.SetParent(root, false);
                bl.transform.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
                var bc = bl.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, TopY + 1.2f, 0f);
                bc.size = new Vector3(R * 1.9f, 2.4f, R * 1.9f);
            }

            m.Cards = new GameObject("Cards") { layer = k.Layer }.transform;
            m.Cards.SetParent(root, false);
            m.CardMat = PanCardArt.CardMaterial(k);
            return m;
        }

        /// <summary>A card object (two-sided, one renderer) under <paramref name="parent"/>; face = card id or <see cref="PanCardArt.Back"/>.</summary>
        public Transform Card(int face, Transform parent)
        {
            var g = Kit.Part("Card", parent ?? Cards, PanCardArt.Card(face), CardMat, Vector3.zero, Quaternion.identity, false);
            return g.transform;
        }
    }
}
