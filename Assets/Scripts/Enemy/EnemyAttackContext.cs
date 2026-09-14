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

        /// <summary>
        /// Quem roda as corrotinas. O golpe corpo a corpo tem preparação antes de doer, e
        /// isso acontece ao longo do tempo — só um MonoBehaviour vivo pode esperar.
        /// </summary>
        public readonly MonoBehaviour Runner;

        public EnemyAttackContext(GameObject attacker, MonoBehaviour runner, Vector3 position,
            Vector2 directionToPlayer, float tileSize)
        {
            Attacker = attacker;
            Runner = runner;
            Position = position;
            DirectionToPlayer = directionToPlayer;
            TileSize = tileSize;
        }
    }
}
