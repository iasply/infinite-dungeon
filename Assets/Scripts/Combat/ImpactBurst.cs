using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// O estouro no ponto de contato: um anel que abre rápido e some, mais alguns estilhaços
    /// saindo do centro. É a parte do impacto que diz ONDE o golpe encostou — a piscada do
    /// alvo diz que ele levou, mas não em que ponto.
    /// </summary>
    public class ImpactBurst : MonoBehaviour
    {
        private const float Duration = 0.18f;
        private const int ShardCount = 5;

        /// <summary>Estilhaços de um golpe fatal — mais estouro pro momento que fecha a luta.</summary>
        private const int BigShardCount = 9;

        private Transform ring;
        private Transform[] shards;
        private Vector2[] shardDirections;
        private float ringSize;
        private float shardReach;
        private float elapsed;

        /// <param name="big">True num golpe fatal: anel maior, mais estilhaços, mais alcance.</param>
        public static void Spawn(Vector2 point, Color tint, float strength, bool big = false)
        {
            var go = new GameObject("ImpactBurst");
            go.transform.position = point;

            var burst = go.AddComponent<ImpactBurst>();

            // Um golpe forte abre um estouro maior. A faixa é estreita de propósito: o que
            // varia bastante é a trepidação da câmera, não o tamanho do desenho — exceto no
            // golpe fatal, que ganha um teto próprio pra se destacar de qualquer outro.
            burst.ringSize = Mathf.Lerp(0.55f, big ? 1.35f : 1.05f, strength);
            burst.shardReach = Mathf.Lerp(0.30f, big ? 0.85f : 0.65f, strength);

            burst.ring = CreatePiece(go.transform, "Ring", CombatSprites.Circle, Brighten(tint), 20);

            int shardCount = big ? BigShardCount : ShardCount;
            burst.shards = new Transform[shardCount];
            burst.shardDirections = new Vector2[shardCount];

            // Ângulo inicial aleatório: dois golpes seguidos no mesmo lugar não podem
            // desenhar exatamente a mesma estrela, senão lê como um carimbo repetido.
            float baseAngle = Random.value * 360f;

            for (int i = 0; i < shardCount; i++)
            {
                float angle = (baseAngle + i * (360f / shardCount) + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;

                burst.shardDirections[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                burst.shards[i] = CreatePiece(go.transform, $"Shard{i}", CombatSprites.Square, Brighten(tint), 21);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);

            // Abre rápido e desacelera: um crescimento linear parece um balão inflando,
            // não uma pancada.
            float ease = 1f - (1f - t) * (1f - t);
            float fade = 1f - t;

            ring.localScale = Vector3.one * (ringSize * ease);
            SetAlpha(ring, fade * 0.9f);

            for (int i = 0; i < shards.Length; i++)
            {
                shards[i].localPosition = (Vector3)(shardDirections[i] * (shardReach * ease));
                shards[i].localScale = Vector3.one * (0.13f * fade);
                SetAlpha(shards[i], fade);
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private static Transform CreatePiece(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;

            return go.transform;
        }

        private static void SetAlpha(Transform piece, float alpha)
        {
            var renderer = piece.GetComponent<SpriteRenderer>();
            Color c = renderer.color;
            c.a = alpha;
            renderer.color = c;
        }

        /// <summary>
        /// Puxa a cor da arma para perto do branco. A cor crua some contra o inimigo, que
        /// veste exatamente ela — o estouro precisa saltar por cima do que ele acertou.
        /// </summary>
        private static Color Brighten(Color color) => Color.Lerp(color, Color.white, 0.55f);
    }
}
