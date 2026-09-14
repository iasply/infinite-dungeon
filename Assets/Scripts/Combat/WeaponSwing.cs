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
    /// São dois gestos, porque as duas armas não deviam se parecer:
    ///   - Espada: o corte VARRE. Recua, cruza a área num arco e sai. Rápido.
    ///   - Martelo: o golpe CAI. Ergue crescendo, para no alto, e desaba de uma vez.
    ///
    /// O visual é filho de quem ataca, então a preparação acompanha quem se mexe durante
    /// ela — um golpe preso no chão enquanto o personagem anda lê como um erro.
    /// </summary>
    public class WeaponSwing : MonoBehaviour
    {
        public enum Style
        {
            /// <summary>Corte que varre de um lado ao outro (espada).</summary>
            Sweep,

            /// <summary>Golpe que ergue e desaba (martelo).</summary>
            Slam
        }

        /// <summary>Quanto o corte recua para trás antes de sair, em graus.</summary>
        private const float SweepArc = 62f;

        /// <summary>Quanto o martelo cresce acima do tamanho final enquanto se ergue.</summary>
        private const float SlamOvershoot = 1.22f;

        private Style style;
        private float windup;
        private float release;
        private float elapsed;

        private SpriteRenderer sr;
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

        public static Style StyleFor(WeaponDefinition weapon) =>
            weapon.Kind == WeaponKind.Hammer ? Style.Slam : Style.Sweep;

        public static void Spawn(Transform owner, Vector2 facing, Vector2 size, Color color,
            float windup, float release, Style style)
        {
            var go = new GameObject("WeaponSwing");
            go.transform.SetParent(owner, false);

            // Posicionado em coordenadas locais: o golpe fica colado em quem o deu.
            go.transform.localPosition = facing * (size.y * 0.5f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = CombatSprites.Square;
            renderer.sortingOrder = 3;

            var swing = go.AddComponent<WeaponSwing>();
            swing.sr = renderer;
            swing.style = style;
            swing.windup = windup;
            swing.release = release;
            swing.size = size;
            swing.tint = color;
            swing.baseAngle = Vector2.SignedAngle(Vector2.up, facing);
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
            else
            {
                ApplySlam(preparing, t);
            }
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
