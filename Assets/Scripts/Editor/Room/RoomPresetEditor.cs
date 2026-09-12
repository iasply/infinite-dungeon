using UnityEditor;
using UnityEngine;
using ProceduralHappy.Room;

namespace ProceduralHappy.EditorTools
{
    /// <summary>
    /// Inspector customizado para RoomPreset: mostra a matriz 32x32 como botões clicáveis
    /// em vez de um array plano de 1024 inteiros. Clicar numa célula alterna entre
    /// Parede(0) -> Chão(1) -> Porta(2). Inimigos não são desenhados aqui — o
    /// LevelAssembler escolhe onde eles nascem em runtime, entre as células de chão.
    /// </summary>
    [CustomEditor(typeof(RoomPreset))]
    public class RoomPresetEditor : Editor
    {
        private const float CellSize = 14f;
        private const float ViewHeight = 480f;

        private Vector2 scrollPos;

        public override void OnInspectorGUI()
        {
            var preset = (RoomPreset)target;

            EditorGUILayout.HelpBox(
                "Clique numa célula para alternar: Parede(0) -> Chão(1) -> Porta(2).\n" +
                "As bordas devem permanecer 0 (parede) — as portas são abertas automaticamente pela geração da fase.\n" +
                "Inimigos são decididos pelo script (LevelAssembler), não desenhados aqui.",
                MessageType.Info);

            EditorGUILayout.Space();

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(ViewHeight));

            for (int y = RoomPreset.Height - 1; y >= 0; y--)
            {
                EditorGUILayout.BeginHorizontal();

                for (int x = 0; x < RoomPreset.Width; x++)
                {
                    int value = preset.GetTile(x, y);
                    Color prevColor = GUI.backgroundColor;
                    GUI.backgroundColor = RoomTilePalette.GetColor(value);

                    if (GUILayout.Button(GUIContent.none, GUILayout.Width(CellSize), GUILayout.Height(CellSize)))
                    {
                        Undo.RecordObject(preset, "Edit Room Preset Tile");
                        preset.SetTile(x, y, (value + 1) % 3);
                        EditorUtility.SetDirty(preset);
                    }

                    GUI.backgroundColor = prevColor;
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }
    }
}
