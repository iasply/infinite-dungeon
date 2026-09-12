using ProceduralHappy.Weapons;

namespace ProceduralHappy.Enemy
{
    /// <summary>
    /// Golpe corpo a corpo: acerta uma caixa à frente, do tamanho que a arma disser.
    /// Atende tanto o golpe em área quanto o golpe rápido — as duas formas só diferem no
    /// alcance e na largura, que são números da arma, não comportamento.
    /// </summary>
    public class BoxHitStrategy : IEnemyAttackStrategy
    {
        public bool ChasesPlayer => true;

        public float GetEngageRange(WeaponDefinition weapon, float tileSize, float detectionRange) =>
            weapon.EngageRangeTiles * tileSize;

        public void Execute(in EnemyAttackContext context, WeaponDefinition weapon)
        {
            EnemyAttackHelper.HitTowardsPlayer(context,
                weapon.ReachTiles * context.TileSize,
                weapon.WidthTiles * context.TileSize,
                weapon.Damage,
                weapon.Tint);
        }
    }
}
