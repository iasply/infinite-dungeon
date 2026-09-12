using System;
using UnityEngine;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Parâmetros da "vida" que o RoomDecorator sopra em cada sala na hora que a fase é
    /// gerada. Fica serializado no LevelAssembler para dar pra ajustar sem recompilar.
    /// </summary>
    [Serializable]
    public class RoomDecorationSettings
    {
        [Header("Overgrow: a borda cresce pra dentro da sala")]
        [Tooltip("Chance de cada passo, em ordem. O 2º só é sorteado se o 1º cresceu, e assim por diante.")]
        [SerializeField]
        private float[] overgrowChances = { 0.75f, 0.45f, 0.25f };

        [Header("Paredes soltas no meio da arena")]
        [SerializeField] private int minWallClusters = 3;
        [SerializeField] private int maxWallClusters = 7;
        [SerializeField] private int minWallClusterCells = 3;
        [SerializeField] private int maxWallClusterCells = 10;

        [Header("Buracos (o tiro passa, o personagem não)")]
        [SerializeField] private int minPits = 1;
        [SerializeField] private int maxPits = 4;
        [SerializeField] private int minPitCells = 4;
        [SerializeField] private int maxPitCells = 14;

        private static readonly float[] DefaultOvergrowChances = { 0.75f, 0.45f, 0.25f };

        public float[] OvergrowChances =>
            overgrowChances != null && overgrowChances.Length > 0 ? overgrowChances : DefaultOvergrowChances;

        public int MinWallClusters => minWallClusters;
        public int MaxWallClusters => maxWallClusters;
        public int MinWallClusterCells => minWallClusterCells;
        public int MaxWallClusterCells => maxWallClusterCells;

        public int MinPits => minPits;
        public int MaxPits => maxPits;
        public int MinPitCells => minPitCells;
        public int MaxPitCells => maxPitCells;
    }
}
