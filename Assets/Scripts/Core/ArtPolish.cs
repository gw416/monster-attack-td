using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterAttackTD
{
    /// <summary>
    /// Gives a drawing made of flat shapes a cleaner look: solid parts get top-left lighting
    /// (shaded circles and rounded blocks) and the whole group gets one dark outline around
    /// its silhouette. The group becomes a SortingGroup so the outline stays behind its own parts.
    /// </summary>
    public static class ArtPolish
    {
        public static readonly Color Ink = new Color(0.1f, 0.08f, 0.08f, 1f);

        // Thin details, glows and overlays stay as they are.
        static readonly HashSet<string> Skip = new HashSet<string>
        {
            "Shadow", "Plank", "Aura", "OrbGlow", "Glow", "Rune", "Damage", "Eye", "Pip", "PipBack", "Dot",
            "Ripple", "Arrow", "ArrowHead", "Star", "RockLight", "Outline", "Band", "BandInner", "Mouth"
        };

        public static void Apply(Transform group, int sortingOrder, float thickness = 0.025f, bool shade = true)
        {
            var sg = group.GetComponent<SortingGroup>();
            if (sg == null) sg = group.gameObject.AddComponent<SortingGroup>();
            sg.sortingOrder = sortingOrder;

            foreach (var sr in group.GetComponentsInChildren<SpriteRenderer>(true).ToList())
            {
                if (sr.color.a < 0.9f || Skip.Contains(sr.name)) continue;
                Vector3 size = sr.transform.localScale;
                Sprite silhouette = sr.sprite;
                if (shade)
                {
                    if (sr.sprite == SpriteFactory.Circle)
                    {
                        sr.sprite = SpriteFactory.ShadedCircle;
                        silhouette = SpriteFactory.Circle;
                    }
                    else if (sr.sprite == SpriteFactory.Square && Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.y)) >= 0.1f)
                    {
                        sr.sprite = SpriteFactory.ShadedRounded;
                        silhouette = SpriteFactory.RoundedSquare;
                    }
                }
                var outline = SpriteFactory.Create("Outline", sr.transform, silhouette, Ink, -100, Vector3.zero,
                    new Vector2(1f + 2f * thickness / Mathf.Max(0.01f, Mathf.Abs(size.x)), 1f + 2f * thickness / Mathf.Max(0.01f, Mathf.Abs(size.y))));
                outline.transform.localRotation = Quaternion.identity;
            }
        }
    }
}
