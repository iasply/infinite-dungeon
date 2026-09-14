using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>Ações de ataque reaproveitadas pelas estratégias (golpe em caixa, projétil).</summary>
    internal static class EnemyAttackHelper
    {
        /// <summary>
        /// Golpe corpo a corpo do inimigo. Usa a MESMA animação do jogador — a espada
        /// varre, o martelo desaba —, e com isso o golpe deixa de sair instantâneo também
        /// deste lado.
        ///
        /// Isso é mais que enfeite: a preparação é o aviso. Antes, o golpe do inimigo
        /// aparecia e doía no mesmo quadro, e não havia o que ler para desviar. Agora o
        /// desvio é uma decisão, e o dash passa a ter uma resposta para quê.
        /// </summary>
        public static void HitTowardsPlayer(in EnemyAttackContext context, WeaponDefinition weapon,
            MonoBehaviour runner)
        {
            Vector2 facing = context.DirectionToPlayer;
            var boxSize = new Vector2(weapon.WidthTiles * context.TileSize,
                weapon.ReachTiles * context.TileSize);

            float windup = WeaponSwing.WindupFor(weapon);

            WeaponSwing.Spawn(context.Attacker.transform, facing, boxSize, weapon.Tint,
                windup, 0.15f, WeaponSwing.StyleFor(weapon));

            runner.StartCoroutine(LandAfterWindup(context.Attacker, facing, boxSize, weapon, windup));
        }

        private static System.Collections.IEnumerator LandAfterWindup(GameObject attacker,
            Vector2 facing, Vector2 boxSize, WeaponDefinition weapon, float windup)
        {
            if (windup > 0f)
            {
                yield return new WaitForSeconds(windup);
            }

            // Se ele morreu durante a preparação, o golpe não sai: o objeto some e a
            // corrotina morre junto com ele.
            if (attacker == null)
            {
                yield break;
            }

            // Recalculado: ele continua andando durante a preparação.
            Vector2 center = (Vector2)attacker.transform.position + facing * (boxSize.y * 0.5f);
            float angle = Vector2.SignedAngle(Vector2.up, facing);

            // Impact.None: atordoar e arremessar são vantagens do jogador (ver EnemyArsenal).
            MeleeAttack.HitBox(center, boxSize, angle, weapon.Damage, attacker,
                new MeleeAttack.Impact(weapon.StunSeconds, weapon.KnockbackForce), weapon.Tint);
        }

        public static void FireProjectile(in EnemyAttackContext context, float speed, float lifetime,
            float damage, Color tint)
        {
            Vector3 spawnPos = context.Position + (Vector3)context.DirectionToPlayer * (context.TileSize * 0.5f);
            Projectile.Spawn(spawnPos, context.DirectionToPlayer, speed, lifetime, damage, context.Attacker, tint);
        }
    }
}
