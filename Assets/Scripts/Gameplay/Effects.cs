using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Tiny placeholder effects: a circle that grows and fades out.</summary>
    public class Effects : MonoBehaviour
    {
        SpriteRenderer sr;
        Color color;
        float size;
        float t;
        const float Duration = 0.25f;

        public static void Burst(Vector3 position, Color color, float size)
        {
            var go = new GameObject("Burst");
            go.transform.position = position;
            var fx = go.AddComponent<Effects>();
            fx.color = color;
            fx.size = size;
            fx.sr = SpriteFactory.Create("Shape", go.transform, SpriteFactory.Circle, color, SortOrder.Effect, Vector3.zero, size * 0.5f);
        }

        void Update()
        {
            t += Time.deltaTime / Duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            sr.transform.localScale = Vector3.one * Mathf.Lerp(size * 0.5f, size, t);
            sr.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
        }
    }
}
