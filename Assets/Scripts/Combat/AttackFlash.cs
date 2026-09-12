using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Feedback visual breve de um golpe corpo a corpo: aparece no formato exato da
    /// hitbox e desaparece (fade-out) rapidamente. Usado pelo player e pelos inimigos.
    /// </summary>
    public class AttackFlash : MonoBehaviour
    {
        private float duration;
        private float elapsed;
        private SpriteRenderer sr;
        private Color baseColor;

        public static AttackFlash Spawn(Vector2 center, Vector2 size, float angle, Color color, float duration)
        {
            var go = new GameObject("AttackFlash");
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CombatSprites.Square;
            sr.color = color;
            sr.sortingOrder = 3;

            var flash = go.AddComponent<AttackFlash>();
            flash.Init(duration);
            return flash;
        }

        public void Init(float durationSeconds)
        {
            duration = durationSeconds;
            sr = GetComponent<SpriteRenderer>();
            baseColor = sr.color;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);

            Color c = baseColor;
            c.a = baseColor.a * (1f - t);
            sr.color = c;

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
