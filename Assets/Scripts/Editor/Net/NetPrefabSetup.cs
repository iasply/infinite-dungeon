using System.IO;
using Fusion;
using UnityEditor;
using UnityEngine;

namespace ProceduralHappy.Net.Editor
{
    /// <summary>
    /// Cria o prefab do avatar de rede. Um prefab do Fusion precisa de um NetworkObject
    /// "assado" pelo editor, então não dá para escrever o arquivo à mão: este script monta
    /// o objeto e salva como prefab, e o Fusion o registra na tabela de prefabs sozinho.
    /// Roda uma vez, sozinho, se o prefab ainda não existir.
    /// </summary>
    [InitializeOnLoad]
    internal static class NetPrefabSetup
    {
        private const string PrefabPath = "Assets/Resources/Net/RemoteAvatar.prefab";

        static NetPrefabSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PrefabPath))
                {
                    CreateAvatarPrefab();
                }
            };
        }

        [MenuItem("Tools/Multiplayer/Criar prefab do avatar")]
        private static void CreateAvatarPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));

            var go = new GameObject("RemoteAvatar");
            go.AddComponent<NetworkObject>();
            go.AddComponent<RemoteAvatar>();

            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Prefab do avatar criado em {PrefabPath}");
        }
    }
}
