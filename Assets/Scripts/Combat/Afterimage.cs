using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Uma cópia congelada de um sprite, que some no lugar onde foi deixada. Soltando
    /// várias ao longo de um movimento rápido, elas formam o rastro que mostra o caminho
    /// percorrido — é o que faz um deslocamento curto e veloz ler como impulso, e não como
    /// o personagem ter piscado de um ponto ao outro.
    /// </summary>
    public class Afterimage : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Color baseColor;
        private float duration;
        private float elapsed;

        /// <summary>
        /// Deixa uma cópia de <paramref name="source"/> parada onde ele está agora.
        /// Fica solta no mundo, e não presa a quem a gerou: ela tem que ficar para trás.
        /// </summary>
        public static void Spawn(SpriteRenderer source, float duration, float startAlpha)
        {
            if (source == null || source.sprite == null)
            {
                return;
            }

            var go = new GameObject("Afterimage");
            go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            go.transform.localScale = source.transform.lossyScale;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = source.sprite;

            Color tint = source.color;
            tint.a = startAlpha;
            renderer.color = tint;

            // Atrás de quem a gerou: o rastro é passado, não pode cobrir o personagem.
            renderer.sortingOrder = source.sortingOrder - 1;

            var image = go.AddComponent<Afterimage>();
            image.sr = renderer;
            image.baseColor = tint;
            image.duration = duration;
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
