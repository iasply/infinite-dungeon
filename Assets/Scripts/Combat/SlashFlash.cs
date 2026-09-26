using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A faixa de um corte grande (o Corte Relâmpago da espada): duas camadas — a banda
    /// larga na cor da arma e um núcleo branco mais fino por dentro, o "fio da lâmina" —
    /// que somem sozinhas com o tempo.
    ///
    /// É um componente PRÓPRIO com Update, e não uma corrotina de quem disparou a
    /// habilidade, de propósito: quando quem usa a especial é um inimigo, e esse inimigo
    /// morre durante a preparação ou o próprio golpe (comum — é exatamente o tipo de golpe
    /// que também mata gente), a corrotina que criou o efeito morre junto com o dono dela,
    /// e o retângulo ficava preso na tela pra sempre porque nada mais existia pra apagá-lo.
    /// Como componente à parte, ele se destrói sozinho, e nunca depende de quem o criou
    /// continuar vivo.
    /// </summary>
    public class SlashFlash : MonoBehaviour
    {
        private const float Duration = 0.24f;

        private SpriteRenderer outer;
        private SpriteRenderer core;
        private float elapsed;

        public static void Spawn(Vector2 center, Vector2 size, float angle, Color tint)
        {
            var go = new GameObject("SlashFlash");
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            var flash = go.AddComponent<SlashFlash>();
            flash.outer = CreatePiece(go.transform, "Outer", size, tint, 3);
            flash.core = CreatePiece(go.transform, "Core", new Vector2(size.x * 0.3f, size.y), Color.white, 4);
        }

        private static SpriteRenderer CreatePiece(Transform parent, string name, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Square;
            renderer.sortingOrder = order;
            renderer.color = color;

            return renderer;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float fade = 1f - t * t; // segura brilhando, some rápido só no fim

            SetAlpha(outer, 0.85f * fade);
            SetAlpha(core, fade);

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            Color c = renderer.color;
            c.a = alpha;
            renderer.color = c;
        }
    }
}
