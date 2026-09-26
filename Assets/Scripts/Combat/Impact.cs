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
        /// <param name="isKillingBlow">
        /// True se este golpe encerrou a vida do alvo. Quem chama já sabe (lê IsDead logo
        /// depois de aplicar o dano) — um golpe fatal estoura maior e treme mais forte,
        /// pra fechar diferente de um golpe qualquer.
        /// </param>
        public static void Play(Vector2 point, GameObject target, Color tint, float damage,
            bool isKillingBlow = false)
        {
            float strength = Mathf.Clamp01(damage / ReferenceDamage);

            ImpactBurst.Spawn(point, tint, strength, isKillingBlow);
            HitFlash.Play(target);
            CameraShake.Play(isKillingBlow ? Mathf.Min(1f, strength * 1.6f) : strength);

            // damage > 0 exclui os usos de Impact.Play que não são golpe nenhum (a poção e o
            // baú tocam o mesmo estouro com damage 0 só pelo "estalo" visual) — beber uma
            // poção não pode piscar a tela como se tivesse doído.
            if (damage > 0f && target != null && target.CompareTag("Player"))
            {
                ScreenFlash.Play(strength);
            }

            // SÓ pela força do golpe, nunca só por ter matado: golpe fraco que finaliza um
            // inimigo já sem vida (comum com a espada, que erra pouco e mata rápido) não é
            // um momento raro — é a maioria dos golpes corpo a corpo. Deixar QUALQUER morte
            // congelar o quadro é o que fazia todo ataque parecer engasgado: numa meia lua
            // que mata 2-3 inimigos fracos de uma vez, cada morte reiniciava o freeze do
            // zero (ver HitStop.Begin), empilhando congelamentos em vez de um só.
            if (strength >= HitStopThreshold)
            {
                HitStop.Play(strength);
            }
        }
    }
}
