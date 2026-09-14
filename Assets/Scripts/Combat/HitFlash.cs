using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// O alvo pisca branco ao levar um golpe. É o pedaço mais barato do impacto e o que
    /// mais importa: sem ele, acertar um inimigo de vida cheia não tem retorno nenhum na
    /// tela — a barrinha dele encolhe um pouco e é só.
    ///
    /// Guarda e devolve a cor original, então serve tanto para o inimigo (que veste a cor
    /// da arma) quanto para o jogador, sem precisar saber a cor de ninguém.
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        private const float Duration = 0.09f;

        private SpriteRenderer sr;
        private Color original;
        private float remaining;

        /// <summary>Faz <paramref name="target"/> piscar, criando o componente se precisar.</summary>
        public static void Play(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            var flash = target.GetComponent<HitFlash>();
            if (flash == null)
            {
                flash = target.AddComponent<HitFlash>();
            }

            flash.Begin();
        }

        private void Begin()
        {
            if (sr == null)
            {
                sr = GetComponent<SpriteRenderer>();
                if (sr == null)
                {
                    return;
                }

                original = sr.color;
            }

            // Só guarda a cor na PRIMEIRA piscada. Reler aqui no meio de uma piscada
            // gravaria o branco como "original" e o alvo ficaria branco para sempre.
            remaining = Duration;
            sr.color = Color.white;
        }

        private void Update()
        {
            if (sr == null || remaining <= 0f)
            {
                return;
            }

            remaining -= Time.deltaTime;

            if (remaining <= 0f)
            {
                sr.color = original;
            }
        }
    }
}
