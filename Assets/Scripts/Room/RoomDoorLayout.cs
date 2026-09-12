using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Convenção única de onde cada porta fica na borda de uma sala (meio de cada lado).
    /// Usada tanto para abrir portas na montagem (LevelAssembler) quanto para posicionar
    /// os triggers de porta e o jogador em runtime (RoomRuntime / LevelRuntime).
    /// </summary>
    public static class RoomDoorLayout
    {
        /// <summary>Lado do quadrado intocável em volta de cada porta, em células.</summary>
        public const int SafeZoneSize = 8;

        private static readonly Dictionary<Vector2Int, Vector2Int> CellByDirection = new()
        {
            { Vector2Int.up, new Vector2Int(RoomPreset.Width / 2, RoomPreset.Height - 1) },
            { Vector2Int.down, new Vector2Int(RoomPreset.Width / 2, 0) },
            { Vector2Int.left, new Vector2Int(0, RoomPreset.Height / 2) },
            { Vector2Int.right, new Vector2Int(RoomPreset.Width - 1, RoomPreset.Height / 2) },
        };

        public static IEnumerable<KeyValuePair<Vector2Int, Vector2Int>> All => CellByDirection;

        public static Vector2Int GetCell(Vector2Int direction) => CellByDirection[direction];

        public static bool TryGetDirection(int x, int y, out Vector2Int direction)
        {
            foreach (var kvp in CellByDirection)
            {
                if (kvp.Value.x == x && kvp.Value.y == y)
                {
                    direction = kvp.Key;
                    return true;
                }
            }

            direction = default;
            return false;
        }

        /// <summary>
        /// Quadrado 8x8 encostado na porta daquela direção, estendendo pra dentro da sala.
        /// Nada de gerado (parede nova, buraco, inimigo) pode entrar aqui: é o respiro de
        /// quem acabou de atravessar a porta, e o que garante que a porta nunca seja selada.
        /// </summary>
        public static RectInt GetSafeZone(Vector2Int direction)
        {
            const int size = SafeZoneSize;
            const int half = size / 2;

            Vector2Int doorCell = GetCell(direction);

            int minX;
            int minY;

            if (direction == Vector2Int.up)
            {
                minX = Mathf.Clamp(doorCell.x - half, 0, RoomPreset.Width - size);
                minY = RoomPreset.Height - size;
            }
            else if (direction == Vector2Int.down)
            {
                minX = Mathf.Clamp(doorCell.x - half, 0, RoomPreset.Width - size);
                minY = 0;
            }
            else if (direction == Vector2Int.left)
            {
                minX = 0;
                minY = Mathf.Clamp(doorCell.y - half, 0, RoomPreset.Height - size);
            }
            else
            {
                minX = RoomPreset.Width - size;
                minY = Mathf.Clamp(doorCell.y - half, 0, RoomPreset.Height - size);
            }

            return new RectInt(minX, minY, size, size);
        }
    }
}
