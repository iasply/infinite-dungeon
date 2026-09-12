using UnityEngine;
using ProceduralHappy.Combat;

namespace ProceduralHappy.Enemy
{
    /// <summary>Ações de ataque reaproveitadas pelas estratégias (golpe em caixa, projétil).</summary>
    internal static class EnemyAttackHelper
    {
        public static void HitTowardsPlayer(in EnemyAttackContext context, float sizeAlongFacing,
            float sizeAcross, float damage, Color tint)
        {
            Vector2 facing = context.DirectionToPlayer;
            Vector2 center = (Vector2)context.Position + facing * (sizeAlongFacing * 0.5f);
            float angle = Vector2.SignedAngle(Vector2.up, facing);
            var boxSize = new Vector2(sizeAcross, sizeAlongFacing);

            MeleeAttack.HitBox(center, boxSize, angle, damage, context.Attacker);
            AttackFlash.Spawn(center, boxSize, angle, WithAlpha(tint, 0.5f), 0.15f);
        }

        public static void FireProjectile(in EnemyAttackContext context, float speed, float lifetime,
            float damage, Color tint)
        {
            Vector3 spawnPos = context.Position + (Vector3)context.DirectionToPlayer * (context.TileSize * 0.5f);
            Projectile.Spawn(spawnPos, context.DirectionToPlayer, speed, lifetime, damage, context.Attacker, tint);
        }

        // o flash e o projétil saem na cor da arma: dá pra saber o que te acertou
        private static Color WithAlpha(Color color, float alpha) =>
            new Color(color.r, color.g, color.b, alpha);
    }
}
