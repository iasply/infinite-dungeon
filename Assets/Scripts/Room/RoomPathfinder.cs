using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Cola entre a sala e o <see cref="DijkstraMap"/>: mantém um mapa de custo até o
    /// jogador, refeito só quando ele muda de célula, e traduz o próximo passo para uma
    /// direção de mundo que o inimigo possa jogar na velocidade do Rigidbody.
    ///
    /// Vive no mesmo GameObject do RoomRuntime e é compartilhado por todos os inimigos da
    /// sala — o cálculo é um só, por mais inimigos que existam.
    /// </summary>
    public class RoomPathfinder : MonoBehaviour
    {
        private RoomRuntime room;
        private Transform player;
        private DijkstraMap map;

        private Vector2Int sourceCell = new Vector2Int(int.MinValue, int.MinValue);

        public void Build(RoomRuntime owner)
        {
            room = owner;
            map = new DijkstraMap(RoomPreset.Width, RoomPreset.Height);
            map.SetWalkable(BuildWalkableGrid());
        }

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            player = playerObject != null ? playerObject.transform : null;
        }

        private void Update()
        {
            if (room == null || player == null)
            {
                return;
            }

            Vector2Int cell = room.WorldToCell(player.position);

            if (cell == sourceCell || !room.IsWalkable(cell))
            {
                // mesma célula: o mapa anterior ainda vale. Fora da sala ou em cima de
                // parede (empurrado por um colisor): mantém o último mapa bom.
                return;
            }

            sourceCell = cell;
            map.Recalculate(cell);
        }

        /// <summary>
        /// Direção do próximo passo de quem está em <paramref name="worldPosition"/> rumo
        /// ao jogador. False quando não existe caminho — aí quem chamou decide o que fazer
        /// (o EnemyCombat volta a perseguir em linha reta).
        /// </summary>
        public bool TryGetDirection(Vector3 worldPosition, out Vector2 direction)
        {
            direction = Vector2.zero;

            if (map == null || !map.HasField)
            {
                return false;
            }

            Vector2Int from = room.WorldToCell(worldPosition);
            if (!map.TryGetBestNeighbour(from, out Vector2Int step))
            {
                return false;
            }

            // Mira no centro da célula escolhida, e não só na direção crua: é o que impede
            // o inimigo de cortar a quina e encostar no colisor da parede vizinha.
            Vector2 target = room.WorldPositionOf(step);
            Vector2 delta = target - (Vector2)worldPosition;

            if (delta.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            direction = delta.normalized;
            return true;
        }

        private bool[] BuildWalkableGrid()
        {
            var walkable = new bool[RoomPreset.Width * RoomPreset.Height];

            for (int y = 0; y < RoomPreset.Height; y++)
            {
                for (int x = 0; x < RoomPreset.Width; x++)
                {
                    walkable[y * RoomPreset.Width + x] = room.IsWalkable(new Vector2Int(x, y));
                }
            }

            return walkable;
        }
    }
}
