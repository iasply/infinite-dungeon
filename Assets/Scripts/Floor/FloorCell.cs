using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHappy.Floor
{
    public enum FloorCellType
    {
        Normal,
        Start
    }

    /// <summary>
    /// Um nó do grid macro da fase (Floor): só sabe sua posição, se é a sala inicial e
    /// quais posições vizinhas estão conectadas. Não sabe nada sobre tiles, paredes ou
    /// portas — isso é responsabilidade do domínio Room.
    /// </summary>
    public class FloorCell
    {
        public Vector2Int Position;
        public FloorCellType Type;
        public readonly List<Vector2Int> Connections = new List<Vector2Int>();
    }
}
