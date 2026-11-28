using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProceduralHappy.Net
{
    /// <summary>
    /// Painel do menu para jogar PvP online (opcional): digita-se um código de sala. Quem
    /// digitar o MESMO código cai no mesmo andar (a semente vem do código) e se enxerga.
    /// Usa IMGUI de propósito: não exige mexer na cena nem no MainMenu.
    /// </summary>
    internal class NetRoomPanel : MonoBehaviour
    {
        private const string LevelScenePath = "Assets/Scenes/SampleScene.unity";

        private string code = string.Empty;
        private string status = string.Empty;
        private bool connecting;

        private void OnGUI()
        {
            const float width = 220f;
            GUILayout.BeginArea(new Rect(Screen.width - width - 16f, 16f, width, 160f), GUI.skin.box);
            GUILayout.Label("Multiplayer (Photon Fusion)");
            GUILayout.Label("Código da sala:");

            GUI.enabled = !connecting;
            code = GUILayout.TextField(code, 16);

            if (GUILayout.Button(connecting ? "Conectando..." : "Entrar / criar sala"))
            {
                Join();
            }

            GUI.enabled = true;

            if (status.Length > 0)
            {
                GUILayout.Label(status);
            }

            GUILayout.EndArea();
        }

        private async void Join()
        {
            string room = code.Trim();
            if (room.Length == 0)
            {
                status = "Digite um código de sala.";
                return;
            }

            if (string.IsNullOrEmpty(Fusion.Photon.Realtime.PhotonAppSettings.Global.AppSettings.AppIdFusion))
            {
                status = "App ID do Photon não configurado.";
                return;
            }

            connecting = true;
            status = string.Empty;

            // Sem isto, trocar de janela (para testar com duas instâncias) congela o jogo e a
            // conexão cai por timeout — foi o que o log do build mostrou.
            Application.runInBackground = true;

            var runnerObject = new GameObject("NetworkRunner");
            DontDestroyOnLoad(runnerObject);
            var runner = runnerObject.AddComponent<NetworkRunner>();

            // antes do StartGame: a fase carrega durante ele e já precisa saber que é online
            NetSession.RoomCode = room;
            NetSession.Runner = runner;

            var scene = new NetworkSceneInfo();
            scene.AddSceneRef(SceneRef.FromIndex(SceneUtility.GetBuildIndexByScenePath(LevelScenePath)));

            var task = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = room,
                Scene = scene,
                PlayerCount = NetSession.MaxPlayers,
            });

            await task;

            if (!task.Result.Ok)
            {
                status = $"Falha: {task.Result.ShutdownReason}";
                NetSession.Runner = null;
                Destroy(runnerObject);
                connecting = false;
            }
        }
    }
}
