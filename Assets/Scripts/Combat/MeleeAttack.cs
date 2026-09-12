using UnityEngine;

namespace ProceduralHappy.Combat
{
    /// <summary>
    /// Golpe corpo a corpo genérico: causa dano em qualquer Health dentro de uma caixa,
    /// ignorando quem atacou. Usado tanto pelo player quanto pelos inimigos.
    /// </summary>
    public static class MeleeAttack
    {
        /// <summary>
        /// O que o golpe faz além de doer. Vem da arma, e vem ZERADO nas mãos dos inimigos
        /// (ver EnemyArsenal) — atordoar e arremessar são vantagens do jogador.
        /// </summary>
        public readonly struct Impact
        {
            public readonly float StunSeconds;
            public readonly float KnockbackForce;

            public Impact(float stunSeconds, float knockbackForce)
            {
                StunSeconds = stunSeconds;
                KnockbackForce = knockbackForce;
            }

            public bool IsEmpty => StunSeconds <= 0f && KnockbackForce <= 0f;

            public static Impact None => new Impact(0f, 0f);
        }

        public static void HitBox(Vector2 center, Vector2 size, float angle, float damage,
            GameObject attacker, Impact impact = default)
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle);
            foreach (Collider2D hit in hits)
            {
                if (hit.gameObject == attacker)
                {
                    continue;
                }

                if (!hit.TryGetComponent(out Health health))
                {
                    continue;
                }

                health.TakeDamage(damage);
                ApplyImpact(hit, attacker, impact);
            }
        }

        /// <summary>
        /// Atordoamento e arremesso são aplicados DEPOIS do dano: se o golpe matou, o alvo
        /// já foi destruído e não há mais o que empurrar — o TryGetComponent falha sozinho.
        /// </summary>
        private static void ApplyImpact(Collider2D hit, GameObject attacker, Impact impact)
        {
            if (impact.IsEmpty || hit == null || !hit.TryGetComponent(out Stagger stagger))
            {
                return;
            }

            stagger.Stun(impact.StunSeconds);

            if (impact.KnockbackForce > 0f && attacker != null)
            {
                Vector2 away = (Vector2)hit.transform.position - (Vector2)attacker.transform.position;
                stagger.Push(away, impact.KnockbackForce);
            }
        }
    }
}
