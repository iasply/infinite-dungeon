using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// Ataque de longe: atira um projétil. Se estiver além do próprio alcance de detecção,
    /// se aproxima só até a borda dele — nunca entra em corpo a corpo por vontade própria.
    /// </summary>
    public class ProjectileStrategy : IEnemyAttackStrategy
    {
        public bool ChasesPlayer => true;

        public float GetEngageRange(WeaponDefinition weapon, float tileSize, float detectionRange) =>
            detectionRange;

        public void Execute(in EnemyAttackContext context, WeaponDefinition weapon)
        {
            EnemyAttackHelper.FireProjectile(context, weapon.ProjectileSpeed, weapon.ProjectileLifetime,
                weapon.Damage, weapon.Tint);
        }
    }
}
