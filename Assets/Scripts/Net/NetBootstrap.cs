using System.Collections;
using Fusion;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using ProceduralHappy.Combat;
using ProceduralHappy.Game;
using ProceduralHappy.Level;
using ProceduralHappy.Player;
using ProceduralHappy.UI;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Net
{
    /// <summary>
    /// Liga a rede às duas cenas sem editar nenhuma delas — mesmo truque do PauseMenu:
    /// ao carregar o menu, encerra qualquer sessão antiga e instala o painel de sala; ao
    /// carregar a fase, instala quem conduz a partida PvP.
    /// </summary>
    internal static class NetBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            // sceneLoaded não dispara para a cena que já estava aberta ao iniciar o Play
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == GameScenes.MainMenu)
            {
                LeaveSession();

                if (UnityEngine.Object.FindFirstObjectByType<NetRoomPanel>() == null)
                {
                    new GameObject("NetRoomPanel").AddComponent<NetRoomPanel>();
                }
            }
            else if (scene.name == GameScenes.Level && NetSession.IsOnline
                     && UnityEngine.Object.FindFirstObjectByType<NetMatch>() == null)
            {
                new GameObject("NetMatch").AddComponent<NetMatch>();
            }
        }

        /// <summary>Voltar ao menu encerra a sessão: sem isso o jogador continuaria "na sala".</summary>
        private static void LeaveSession()
        {
            if (NetSession.Runner != null)
            {
                NetSession.Runner.Shutdown();
            }

            NetSession.Runner = null;
        }
    }

    /// <summary>
    /// Conduz a partida PvP na fase de três salas (lobby, arena, lobby):
    ///   - cada jogador nasce no PRÓPRIO lobby e cria o seu avatar de rede;
    ///   - no lobby, Tab abre o arsenal, e o equipamento novo vale ao fechar;
    ///   - morrer manda de volta ao próprio lobby (não encerra a partida);
    ///   - o placar conta as mortes de cada lado, e quem chega a
    ///     <see cref="NetSession.KillsToWin"/> abates vence.
    /// </summary>
    internal class NetMatch : MonoBehaviour
    {
        private const float RefereeInterval = 0.25f;

        private bool started;
        private bool missingPrefabReported;
        private bool sawOpponent;
        private bool decided;
        private float nextCheck;

        private int slot;
        private RemoteAvatar ownAvatar;
        private Health playerHealth;
        private PlayerCombat combat;
        private LevelRuntime level;
        private GameFlow flow;

        private ArsenalPanel arsenal;
        private bool arsenalWasOpen;

        private int myDeaths;
        private int opponentDeaths;

        private void Update()
        {
            if (!started)
            {
                TryStart();
                return;
            }

            UpdateArsenal();

            if (!decided && Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + RefereeInterval;
                Referee();
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.Died -= OnLocalPlayerDied;
            }

            if (combat != null)
            {
                combat.SwingStarted -= OnSwingStarted;
                combat.ProjectileFired -= OnProjectileFired;
                combat.SpecialUsed -= OnSpecialUsed;
            }
        }

        private void TryStart()
        {
            NetworkRunner runner = NetSession.Runner;
            if (runner == null || !runner.IsRunning || runner.LocalPlayer == PlayerRef.None)
            {
                return;
            }

            var prefab = Resources.Load<GameObject>("Net/RemoteAvatar");
            if (prefab == null)
            {
                if (!missingPrefabReported)
                {
                    missingPrefabReported = true;
                    Debug.LogError("Prefab Resources/Net/RemoteAvatar ausente. Rode Tools > Multiplayer > Criar prefab do avatar.");
                }

                return;
            }

            // Em build o prefab vem do Resources e carrega aos poucos: spawnar antes de ele
            // estar pronto dá "Failed to load prefab synchronously". Pede o carregamento e
            // tenta de novo no quadro seguinte até chegar.
            var prefabObject = prefab.GetComponent<NetworkObject>();
            if (prefabObject.NetworkTypeId.IsPrefab
                && runner.Prefabs.Load(prefabObject.NetworkTypeId.AsPrefabId, isSynchronous: false) == null)
            {
                return;
            }

            level = FindFirstObjectByType<LevelRuntime>();
            flow = FindFirstObjectByType<GameFlow>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            slot = Mathf.Abs(runner.LocalPlayer.PlayerId) % NetSession.MaxPlayers;

            if (level == null || player == null || !level.SpawnForSlot(slot, NetSession.MaxPlayers))
            {
                return; // a fase ainda não terminou de ser gerada
            }

            // O jogador não pode ser destruído ao morrer: ele volta ao lobby.
            playerHealth = player.GetComponent<Health>();
            playerHealth.DeferDestruction = true;
            playerHealth.Died += OnLocalPlayerDied;

            NetworkObject avatar = runner.Spawn(prefab, Vector3.zero, Quaternion.identity);
            ownAvatar = avatar.GetComponent<RemoteAvatar>();

            // os golpes do jogador local também têm que ser DESENHADOS no outro computador
            combat = player.GetComponent<PlayerCombat>();
            if (combat != null)
            {
                combat.SwingStarted += OnSwingStarted;
                combat.ProjectileFired += OnProjectileFired;
                combat.SpecialUsed += OnSpecialUsed;
            }

            BuildArsenalUi();
            started = true;
        }

        private void OnSwingStarted(WeaponDefinition weapon, Vector2 facing)
        {
            ownAvatar.RPC_ShowSwing((int)weapon.Kind, (int)weapon.Variant, facing,
                combat.TileSize, combat.SwingFlashDuration);
        }

        private void OnProjectileFired(WeaponDefinition weapon, Vector3 position, Vector2 direction)
        {
            ownAvatar.RPC_ShowShot((int)weapon.Kind, (int)weapon.Variant, position, direction);
        }

        private void OnSpecialUsed(WeaponDefinition weapon, Vector2 aim)
        {
            ownAvatar.RPC_ShowSpecial((int)weapon.Kind, (int)weapon.Variant, aim, combat.TileSize);
        }

        private void OnLocalPlayerDied()
        {
            // no quadro seguinte: o golpe que matou ainda está sendo resolvido
            StartCoroutine(Respawn());
        }

        private IEnumerator Respawn()
        {
            yield return null;

            myDeaths++;
            ownAvatar.AddDeath();

            level.SpawnForSlot(slot, NetSession.MaxPlayers);
            playerHealth.Revive();
        }

        // --- arsenal no lobby ------------------------------------------------------

        private void BuildArsenalUi()
        {
            if (EventSystem.current == null)
            {
                new GameObject("EventSystem").AddComponent<EventSystem>();
            }

            Canvas canvas = HudLayout.CreateCanvas("Net_Canvas", 400, interactive: true, scale: HudLayout.MenuScale);
            canvas.transform.SetParent(transform, false);

            arsenal = ArsenalPanel.Create(canvas.transform, 360f, HudLayout.Font, UITheme.Accent);
        }

        private void UpdateArsenal()
        {
            if (arsenal == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool inLobby = !NetSession.InArena;

            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame && inLobby && !PauseMenu.IsPaused)
            {
                if (arsenal.IsOpen)
                {
                    arsenal.Hide();
                }
                else
                {
                    arsenal.Show();
                }
            }

            // saiu do lobby com o painel aberto: fecha, para não lutar com a tela por cima
            if (!inLobby && arsenal.IsOpen)
            {
                arsenal.Hide();
            }

            // o equipamento novo vale assim que o painel fecha
            if (arsenalWasOpen && !arsenal.IsOpen && playerHealth != null)
            {
                playerHealth.GetComponent<PlayerCombat>()?.ReloadLoadout();
            }

            arsenalWasOpen = arsenal.IsOpen;
        }

        // --- placar ----------------------------------------------------------------

        /// <summary>
        /// Quem chega a KillsToWin abates vence. O abate de um lado é a morte do outro, então
        /// cada cliente só lê os dois contadores. Adversário que some depois de ter sido
        /// visto (saiu da sala) também dá a vitória.
        /// </summary>
        private void Referee()
        {
            RemoteAvatar opponent = null;

            foreach (RemoteAvatar avatar in FindObjectsByType<RemoteAvatar>(FindObjectsSortMode.None))
            {
                if (!avatar.HasStateAuthority)
                {
                    opponent = avatar;
                    break;
                }
            }

            if (opponent != null)
            {
                sawOpponent = true;
                opponentDeaths = opponent.Deaths;
            }

            if (opponentDeaths >= NetSession.KillsToWin || (sawOpponent && opponent == null))
            {
                Finish(victory: true);
            }
            else if (myDeaths >= NetSession.KillsToWin)
            {
                Finish(victory: false);
            }
        }

        private void Finish(bool victory)
        {
            decided = true;

            if (victory)
            {
                flow?.DeclareVictory();
            }
            else
            {
                flow?.DeclareDefeat();
            }
        }

        private void OnGUI()
        {
            if (!started)
            {
                GUI.Label(new Rect(Screen.width / 2f - 100f, 16f, 200f, 24f), "Conectando...");
                return;
            }

            string score = $"Você {opponentDeaths}  x  {myDeaths} Adversário   (até {NetSession.KillsToWin})";
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Screen.width / 2f - 190f, 12f, 380f, 34f), score, style);

            if (!NetSession.InArena)
            {
                var hint = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(Screen.width / 2f - 250f, Screen.height - 44f, 500f, 28f),
                    "Lobby seguro — [Tab] arsenal  •  a arena fica na sala do meio", hint);
            }
        }
    }
}
