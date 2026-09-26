using UnityEngine;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// A animação de um golpe corpo a corpo: a preparação e a saída. Antes o golpe era
    /// instantâneo — um retângulo aparecia por 0,15s já com o dano aplicado —, o que fazia
    /// martelo e espada parecerem a mesma coisa apesar de um levar 5x mais tempo que o
    /// outro entre golpes.
    ///
    /// São gestos diferentes, porque as armas não deviam se parecer:
    ///   - Espada: a lâmina VARRE os 180° inteiros, de um lado ao outro — tem progressão,
    ///     não é a meia lua acendendo pronta de uma vez (isso lia como golpe de martelo).
    ///   - Martelo: o golpe CAI. Ergue crescendo, para no alto, e desaba de uma vez.
    ///
    /// O visual é filho de quem ataca, então a preparação acompanha quem se mexe durante
    /// ela — um golpe preso no chão enquanto o personagem anda lê como um erro.
    /// </summary>
    public class WeaponSwing : MonoBehaviour
    {
        public enum Style
        {
            /// <summary>Corte curto que varre de um lado ao outro (não usado hoje — ver Arc).</summary>
            Sweep,

            /// <summary>Golpe que ergue e desaba (martelo).</summary>
            Slam,

            /// <summary>Meia lua: a lâmina varre os 180° inteiros em volta de quem bateu (espada).</summary>
            Arc
        }

        /// <summary>Quanto o corte recua para trás antes de sair, em graus.</summary>
        private const float SweepArc = 62f;

        /// <summary>Metade do arco da meia lua — 90° pra cada lado fecha os 180°.</summary>
        private const float ArcSweepHalfAngle = 90f;

        /// <summary>Quanto o martelo cresce acima do tamanho final enquanto se ergue.</summary>
        private const float SlamOvershoot = 1.22f;

        private Style style;
        private float windup;
        private float release;
        private float elapsed;

        private SpriteRenderer sr;
        private Transform blade;
        private Vector2 size;
        private float baseAngle;
        private Vector3 restPosition;
        private Color tint;

        /// <summary>
        /// Quanto tempo o golpe se prepara antes de doer. Sai da cadência da arma, então
        /// uma variação pesada se prepara mais que uma leve sem precisar de tabela nova —
        /// mas com teto, senão o martelo pesado levaria meio segundo para começar.
        /// </summary>
        public static float WindupFor(WeaponDefinition weapon) => weapon.Kind switch
        {
            WeaponKind.Hammer => Mathf.Clamp(weapon.Cooldown * 0.22f, 0.12f, 0.30f),
            WeaponKind.Sword => Mathf.Clamp(weapon.Cooldown * 0.20f, 0.05f, 0.11f),
            _ => 0f
        };

        public static Style StyleFor(WeaponDefinition weapon) => weapon.Kind switch
        {
            WeaponKind.Hammer => Style.Slam,
            WeaponKind.Sword => Style.Arc,
            _ => Style.Sweep
        };

        /// <param name="size">
        /// Largura x alcance, iguais pra qualquer estilo. No Arc, "alcance" é o raio da
        /// meia lua (o comprimento da lâmina a partir de quem bateu).
        /// </param>
        public static void Spawn(Transform owner, Vector2 facing, Vector2 size, Color color,
            float windup, float release, Style style)
        {
            var go = new GameObject("WeaponSwing");
            go.transform.SetParent(owner, false);

            var swing = go.AddComponent<WeaponSwing>();
            swing.style = style;
            swing.windup = windup;
            swing.release = release;
            swing.size = size;
            swing.tint = color;
            swing.baseAngle = Vector2.SignedAngle(Vector2.up, facing);

            if (style == Style.Arc)
            {
                // O PAI fica no pivô (quem bateu) e gira; a lâmina é uma FILHA deslocada
                // pra fora dele. Girar o pai faz a filha varrer em volta dele — girar um
                // objeto só em torno do próprio centro (como Sweep/Slam fazem) não teria
                // essa órbita, e a meia lua pareceria acender no lugar em vez de cortar.
                go.transform.localPosition = Vector3.zero;

                var bladeObject = new GameObject("Blade", typeof(SpriteRenderer));
                bladeObject.transform.SetParent(go.transform, false);
                bladeObject.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);

                var bladeRenderer = bladeObject.GetComponent<SpriteRenderer>();
                bladeRenderer.sprite = CombatSprites.Square;
                bladeRenderer.sortingOrder = 3;

                swing.sr = bladeRenderer;
                swing.blade = bladeObject.transform;
            }
            else
            {
                go.transform.localPosition = facing * (size.y * 0.5f);

                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = CombatSprites.Square;
                renderer.sortingOrder = 3;

                swing.sr = renderer;
            }

            swing.restPosition = go.transform.localPosition;
            swing.Apply(0f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            float total = windup + release;
            if (elapsed >= total)
            {
                Destroy(gameObject);
                return;
            }

            Apply(elapsed);
        }

        private void Apply(float time)
        {
            bool preparing = time < windup;

            // Fase da preparação (0..1) ou da saída (0..1). Tratadas separadamente porque
            // a preparação é lenta e discreta, e a saída é rápida e forte.
            float t = preparing
                ? (windup <= 0f ? 1f : time / windup)
                : (release <= 0f ? 1f : (time - windup) / release);

            if (style == Style.Sweep)
            {
                ApplySweep(preparing, t);
            }
            else if (style == Style.Slam)
            {
                ApplySlam(preparing, t);
            }
            else
            {
                ApplyArc(preparing, t);
            }
        }

        /// <summary>
        /// A lâmina varre de -90° a +90° (relativo à mira) durante a saída — a progressão
        /// que faltava: em vez da meia lua acender inteira de uma vez (leitura de golpe de
        /// martelo), ela cruza o arco de um lado ao outro, como uma espada de verdade.
        /// </summary>
        private void ApplyArc(bool preparing, float t)
        {
            float sweep;
            float alpha;
            float length;

            if (preparing)
            {
                // Recua pro lado onde o corte começa, quase parada: dá pra ler de que lado
                // a lâmina vai sair antes dela sair de verdade.
                sweep = -ArcSweepHalfAngle;
                alpha = 0.3f * t;
                length = Mathf.Lerp(0.7f, 1f, t);
            }
            else
            {
                // Cruza o arco inteiro. Desacelera perto do fim, como o Sweep antigo, pra
                // o corte "terminar" em vez de sumir no meio do caminho.
                float ease = 1f - (1f - t) * (1f - t);
                sweep = Mathf.Lerp(-ArcSweepHalfAngle, ArcSweepHalfAngle, ease);
                alpha = Mathf.Lerp(0.9f, 0.15f, t);
                length = 1f;
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, baseAngle + sweep);
            blade.localScale = new Vector3(size.x, size.y * length, 1f);
            SetAlpha(alpha);
        }

        private void ApplySweep(bool preparing, float t)
        {
            float angle;
            float alpha;
            float scale;

            if (preparing)
            {
                // Recua até o limite do arco, quase invisível: é o braço indo para trás.
                angle = baseAngle + Mathf.Lerp(0f, SweepArc, t);
                alpha = 0.16f * t;
                scale = 0.75f;
            }
            else
            {
                // Cruza o arco inteiro e some. Desacelera no fim para o corte "terminar"
                // em vez de simplesmente apagar no meio do caminho.
                float ease = 1f - (1f - t) * (1f - t);
                angle = baseAngle + Mathf.Lerp(SweepArc, -SweepArc, ease);
                alpha = 0.75f * (1f - t);
                scale = Mathf.Lerp(0.9f, 1f, ease);
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = new Vector3(size.x * scale, size.y * scale, 1f);
            SetAlpha(alpha);
        }

        private void ApplySlam(bool preparing, float t)
        {
            float scale;
            float alpha;
            float reach;

            if (preparing)
            {
                // Ergue: cresce e se afasta um pouco, sem nunca ficar forte. O jogador
                // precisa ver que vem coisa, e o inimigo precisa ter tempo de sair.
                scale = Mathf.Lerp(0.35f, SlamOvershoot, t);
                alpha = 0.22f * t;
                reach = Mathf.Lerp(0.85f, 1.15f, t);
            }
            else
            {
                // Desaba: encolhe do exagero para o tamanho real de uma vez, no brilho
                // máximo. É o quadro em que o dano acontece.
                float ease = 1f - (1f - t) * (1f - t);
                scale = Mathf.Lerp(SlamOvershoot, 1f, ease);
                alpha = 0.8f * (1f - t);
                reach = Mathf.Lerp(1.15f, 1f, ease);
            }

            transform.localPosition = restPosition * reach;
            transform.localRotation = Quaternion.Euler(0f, 0f, baseAngle);
            transform.localScale = new Vector3(size.x * scale, size.y * scale, 1f);
            SetAlpha(alpha);
        }

        private void SetAlpha(float alpha)
        {
            Color c = tint;
            c.a = alpha;
            sr.color = c;
        }
    }
}
