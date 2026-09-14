using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// O que acontece no instante em que um golpe conecta. Um ponto de entrada só, para
    /// todo golpe do jogo — flecha, martelo, espada, ataque de inimigo — dar a mesma
    /// sensação de contato em vez de cada um inventar a sua.
    ///
    /// Impacto aqui é a soma de quatro coisas pequenas, e é a soma que vende: o alvo
    /// pisca, um estouro aparece no ponto de contato, a câmera treme, e o golpe pesado
    /// congela o quadro por um instante. Nenhuma delas sozinha resolve.
    /// </summary>
    public static class Impact
    {
        /// <summary>Dano que conta como golpe cheio. Serve de régua para a força do efeito.</summary>
        private const float ReferenceDamage = 25f;

        /// <summary>Abaixo disto o congelamento não entra: ele só vale se for raro.</summary>
        private const float HitStopThreshold = 0.75f;

        /// <summary>
        /// Toca o impacto de um golpe que acertou.
        /// </summary>
        /// <param name="point">Onde encostou, em coordenadas de mundo.</param>
        /// <param name="target">Quem levou — pisca. Pode ser null.</param>
        /// <param name="tint">Cor da arma, para o estouro sair na cor de quem bateu.</param>
        /// <param name="damage">Quanto doeu; é o que dá a escala do efeito.</param>
        public static void Play(Vector2 point, GameObject target, Color tint, float damage)
        {
            float strength = Mathf.Clamp01(damage / ReferenceDamage);

            ImpactBurst.Spawn(point, tint, strength);
            HitFlash.Play(target);
            CameraShake.Play(strength);

            if (strength >= HitStopThreshold)
            {
                HitStop.Play(strength);
            }
        }
    }
}
