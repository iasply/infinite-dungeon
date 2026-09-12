using UnityEngine;

namespace ProceduralHappy.Enemy
{
    /// <summary>Tudo que uma estratégia de ataque precisa pra executar, sem depender do EnemyCombat.</summary>
    public readonly struct EnemyAttackContext
    {
        public readonly GameObject Attacker;
        public readonly Vector3 Position;
        public readonly Vector2 DirectionToPlayer;
        public readonly float TileSize;

        public EnemyAttackContext(GameObject attacker, Vector3 position, Vector2 directionToPlayer, float tileSize)
        {
            Attacker = attacker;
            Position = position;
            DirectionToPlayer = directionToPlayer;
            TileSize = tileSize;
        }
    }
}
