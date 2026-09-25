using UnityEngine;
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

        /// <summary>
        /// Só uma parte do voo conta: a flecha precisa CHEGAR, e ainda sobrar margem para o
        /// jogador não estar exatamente parado onde estava.
        /// </summary>
        private const float UsableFlight = 0.9f;

        /// <summary>
        /// O menor entre o quanto ele enxerga e o quanto a flecha dele voa.
        ///
        /// O segundo limite é o que impede o arqueiro pesado de ficar atirando de longe
        /// para nada: a flecha dele é lenta e morre por tempo de vida, então a partir de
        /// certa distância ela nem chega. Sem essa conta, aumentar a detecção transformaria
        /// justamente a variação mais pesada num inimigo inofensivo, parado atirando no ar.
        /// </summary>
        public float GetEngageRange(WeaponDefinition weapon, float tileSize, float detectionRange) =>
            Mathf.Min(detectionRange * tileSize,
                weapon.ProjectileSpeed * weapon.ProjectileLifetime * UsableFlight);

        public void Execute(in EnemyAttackContext context, WeaponDefinition weapon)
        {
            EnemyAttackHelper.FireProjectile(context, weapon.ProjectileSpeed, weapon.ProjectileLifetime,
                weapon.Damage, weapon.Tint);
        }
    }
}
