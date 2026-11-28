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
            GameObject attacker, Impact impact = default, Color tint = default)
        {
            if (VisualOnly.Is(attacker))
            {
                return; // o golpe do adversário é só desenho aqui
            }

            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle);
            foreach (Collider2D hit in hits)
            {
                if (hit.gameObject == attacker || !hit.TryGetComponent(out Health health))
                {
                    continue;
                }

                // O ponto de contato, e não o centro da caixa: com o martelo, que cobre
                // 3x3 tiles, o centro fica longe de quem foi acertado e o estouro apareceria
                // no vazio.
                ResolveHit(hit, health, hit.ClosestPoint(center), damage, attacker, impact, tint);
            }
        }

        /// <summary>
        /// Golpe em meia lua: um círculo inteiro de raio <paramref name="radius"/>, cortado
        /// pelo ângulo — só quem está dentro de <paramref name="halfAngleDegrees"/> pra cada
        /// lado de <paramref name="facing"/> é acertado. É o corte da espada: mais largo que
        /// uma caixa estreita, mas ainda um LADO só, não a roda inteira do rodopio.
        /// </summary>
        public static void HitArc(Vector2 center, float radius, Vector2 facing, float halfAngleDegrees,
            float damage, GameObject attacker, Impact impact = default, Color tint = default)
        {
            if (VisualOnly.Is(attacker))
            {
                return;
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
            foreach (Collider2D hit in hits)
            {
                if (hit.gameObject == attacker || !hit.TryGetComponent(out Health health))
                {
                    continue;
                }

                Vector2 toHit = (Vector2)hit.transform.position - center;
                if (toHit.sqrMagnitude > 0.0001f && Vector2.Angle(facing, toHit) > halfAngleDegrees)
                {
                    continue; // dentro do círculo, mas do lado de fora do corte
                }

                ResolveHit(hit, health, hit.ClosestPoint(center), damage, attacker, impact, tint);
            }
        }

        private static void ResolveHit(Collider2D hit, Health health, Vector2 contact, float damage,
            GameObject attacker, Impact impact, Color tint)
        {
            health.TakeDamage(damage);

            // IsDead é lido DEPOIS do dano: é o próprio alvo que sabe se aquele golpe o
            // matou. O GameObject só é destruído no fim do quadro, então ele ainda responde.
            bool killingBlow = health.IsDead;

            ApplyImpact(hit, attacker, impact);
            Combat.Impact.Play(contact, hit.gameObject, tint, damage, killingBlow);
            Adrenaline.CreditDamage(attacker, damage, killingBlow);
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
