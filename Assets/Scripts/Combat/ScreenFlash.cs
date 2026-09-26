using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ProceduralHappy.UI;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Pisca a tela de vermelho, rápido, quando o JOGADOR leva um golpe. Antes disto o
    /// único retorno de tomar dano era a barra de vida encolher — fácil de não notar no
    /// meio de uma luta contra vários inimigos. Um flash de tela cobre esse ponto cego sem
    /// exigir que o jogador esteja olhando para a HUD no instante do golpe.
    ///
    /// Singleton preguiçoso, mesmo padrão do <see cref="CameraShake"/>: se monta sozinho no
    /// primeiro pedido e sobrevive a trocas de sala/fase (o dano continua acontecendo depois
    /// de cada uma delas).
    /// </summary>
    public class ScreenFlash : MonoBehaviour
    {
        private const float Duration = 0.22f;
        private const float MaxAlpha = 0.32f;

        private static readonly Color Tint = new Color(0.75f, 0.08f, 0.08f);

        private static ScreenFlash instance;

        private Image overlay;
        private Coroutine running;

        public static void Play(float strength)
        {
            if (instance == null)
            {
                instance = Create();
            }

            instance.Begin(Mathf.Clamp01(strength));
        }

        private static ScreenFlash Create()
        {
            Canvas canvas = HudLayout.CreateCanvas("ScreenFlash_Canvas", 200, interactive: false,
                scale: HudLayout.GameplayScale);
            DontDestroyOnLoad(canvas.gameObject);

            var overlayObject = new GameObject("Overlay", typeof(RectTransform));
            overlayObject.transform.SetParent(canvas.transform, false);
            HudLayout.Stretch(overlayObject.GetComponent<RectTransform>());

            var image = overlayObject.AddComponent<Image>();
            image.color = new Color(Tint.r, Tint.g, Tint.b, 0f);
            image.raycastTarget = false;

            var flash = canvas.gameObject.AddComponent<ScreenFlash>();
            flash.overlay = image;
            return flash;
        }

        private void Begin(float strength)
        {
            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(Fade(strength));
        }

        private IEnumerator Fade(float strength)
        {
            float peak = MaxAlpha * Mathf.Lerp(0.5f, 1f, strength);
            SetAlpha(peak);

            float elapsed = 0f;
            while (elapsed < Duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(peak, 0f, elapsed / Duration));
                yield return null;
            }

            SetAlpha(0f);
            running = null;
        }

        private void SetAlpha(float alpha)
        {
            Color c = overlay.color;
            c.a = alpha;
            overlay.color = c;
        }
    }
}
