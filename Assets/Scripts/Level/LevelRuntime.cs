using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ProceduralHappy.Game;
using ProceduralHappy.Net;
using ProceduralHappy.Room;

namespace ProceduralHappy.Level
{
    /// <summary>
    /// Controla a fase jogável: monta a fase inteira uma vez (LevelAssembler), mas só
    /// instancia a sala atual como gameplay (RoomRuntime). Ao o jogador encostar numa
    /// porta, troca para a sala vizinha (se existir) e o reposiciona na porta oposta.
    /// Com os cheats ligados, R gera uma fase nova do zero, sem sair do Play.
    /// </summary>
    [RequireComponent(typeof(LevelAssembler))]
    public class LevelRuntime : MonoBehaviour
    {
        [SerializeField] private float tileSize = 1f;
        [SerializeField] private Transform player;

        /// <summary>Disparado quando a última sala da fase fica sem inimigos vivos.</summary>
        public event Action LevelCompleted;

        public Transform Player => player;

        private LevelAssembler assembler;
        private RoomRuntime currentRoomRuntime;
        private Vector2Int currentPosition;

        private void Awake()
        {
            assembler = GetComponent<LevelAssembler>();
        }

        private void Start()
        {
            RegenerateAndRestart();
        }

        private void Update()
        {
            if (PauseMenu.IsPaused || NetSession.IsOnline)
            {
                return; // online o andar é fixo: nada de regenerar nem pular de sala
            }

            if (Cheats.RegenerateLevelKey && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                RegenerateAndRestart();
            }
            else if (Cheats.JumpToBossKey && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                JumpToBossRoom();
            }
        }

        /// <summary>
        /// Cheat: vai direto para a sala do chefe (a última do caminho), entrando por uma
        /// das portas dela como se tivesse vindo da sala vizinha. Pula as salas do meio.
        /// </summary>
        private void JumpToBossRoom()
        {
            foreach (var pair in assembler.Rooms)
            {
                if (!pair.Value.IsLastRoom)
                {
                    continue;
                }

                if (pair.Key == currentPosition)
                {
                    return; // já está lá
                }

                currentPosition = pair.Key;

                // entra por uma porta que dê para uma sala existente; sem nenhuma, nasce no centro
                Vector2Int? entry = null;
                foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    if (assembler.Rooms.ContainsKey(currentPosition + direction))
                    {
                        entry = direction;
                        break;
                    }
                }

                BuildRoom(currentPosition, entry);
                return;
            }
        }

        private void RegenerateAndRestart()
        {
            if (NetSession.IsOnline)
            {
                // todos na mesma sala geram o mesmo andar: a semente vem do código da sala
                UnityEngine.Random.InitState(NetSession.Seed);
            }

            if (NetSession.IsOnline)
            {
                // PvP: lobby, arena, lobby. O índice 1 é sempre a arena.
                assembler.FloorGenerator.GenerateLinear(NetSession.RoomCount);
                NetSession.ArenaRoom = assembler.FloorGenerator.CellOrder[1];
            }
            else
            {
                assembler.FloorGenerator.Generate();
            }

            if (!assembler.Assemble())
            {
                return;
            }

            currentPosition = assembler.FloorGenerator.StartPosition;
            BuildRoom(currentPosition, null);
        }

        /// <summary>
        /// PvP: cada jogador nasce numa sala diferente do andar, espalhados do começo ao
        /// fim do caminho. Todos têm o mesmo andar (mesma semente), então escolher pelo
        /// número do slot dá o mesmo resultado em todos os computadores.
        /// </summary>
        public bool SpawnForSlot(int slot, int slotCount)
        {
            var order = assembler.FloorGenerator.CellOrder;
            if (order == null || order.Count == 0)
            {
                return false; // a fase ainda não foi gerada neste quadro
            }

            int index = slotCount <= 1 ? 0 : Mathf.Clamp(slot, 0, slotCount - 1) * (order.Count - 1) / (slotCount - 1);

            currentPosition = order[index];
            BuildRoom(currentPosition, null);
            return true;
        }

        private void BuildRoom(Vector2Int position, Vector2Int? spawnFromDirection)
        {
            DetachCurrentRoom();
            NetSession.LocalRoom = position;

            RoomInstance data = assembler.Rooms[position];

            var go = new GameObject($"Room_{position.x}_{position.y}");
            go.transform.SetParent(transform);
            go.transform.localPosition = Vector3.zero;

            currentRoomRuntime = go.AddComponent<RoomRuntime>();
            currentRoomRuntime.ExitTaken += OnExitTaken;
            currentRoomRuntime.Build(data, tileSize);

            foreach (RoomDoor door in currentRoomRuntime.Doors)
            {
                door.PlayerEntered += OnPlayerEnteredDoor;
            }

            PlacePlayer(spawnFromDirection);
            FitCamera();
        }

        /// <summary>
        /// Desliga a sala anterior ANTES de montar a nova. Não basta destruí-la: o Destroy
        /// do Unity só acontece no fim do frame, então as portas da sala velha continuam
        /// vivas e inscritas durante toda a montagem da nova.
        ///
        /// Era isso que impedia de voltar. Ao entrar na porta da esquerda, o jogador
        /// nascia colado na porta da direita da sala nova — que é exatamente onde a sala
        /// VELHA também tinha uma porta. O trigger dela disparava no mesmo frame e mandava
        /// de volta, então a volta parecia não funcionar.
        /// </summary>
        private void DetachCurrentRoom()
        {
            if (currentRoomRuntime == null)
            {
                return;
            }

            currentRoomRuntime.ExitTaken -= OnExitTaken;

            foreach (RoomDoor door in currentRoomRuntime.Doors)
            {
                door.PlayerEntered -= OnPlayerEnteredDoor;
            }

            Destroy(currentRoomRuntime.gameObject);
            currentRoomRuntime = null;
        }

        /// <summary>
        /// A fase acaba quando o jogador clica no portal, não quando o último inimigo cai.
        /// Foi essa mudança que deu tempo de pegar a arma que o chefe larga — antes o
        /// andar terminava no instante da morte dele e o item sumia junto com a cena.
        /// </summary>
        private void OnExitTaken()
        {
            LevelCompleted?.Invoke();
        }

        private void OnPlayerEnteredDoor(Vector2Int direction)
        {
            if (currentRoomRuntime != null && currentRoomRuntime.HasLivingEnemies)
            {
                return; // porta trancada: ainda tem inimigo vivo nesta sala
            }

            Vector2Int targetPosition = currentPosition + direction;
            if (!assembler.Rooms.ContainsKey(targetPosition))
            {
                return;
            }

            currentPosition = targetPosition;
            BuildRoom(currentPosition, -direction);
        }

        private void PlacePlayer(Vector2Int? spawnFromDirection)
        {
            if (player == null)
            {
                return;
            }

            Vector3 localPos;
            if (spawnFromDirection.HasValue)
            {
                Vector2Int direction = spawnFromDirection.Value;
                Vector3 doorLocalPos = currentRoomRuntime.GetDoorLocalPosition(direction);
                Vector3 inward = -(Vector3)(Vector2)direction * tileSize * 1.5f;
                localPos = doorLocalPos + inward;
            }
            else
            {
                localPos = Vector3.zero;
            }

            player.position = currentRoomRuntime.transform.TransformPoint(localPos);
        }

        private void FitCamera()
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic)
            {
                return;
            }

            cam.transform.position = new Vector3(0f, 0f, -10f);

            // 0.52 e não 0.6: a sala (32 de altura) cabe inteira a partir de 0.5 exato —
            // 0.6 deixava quase 20% de moldura vazia em volta dela, fazendo tudo (chão,
            // jogador, inimigo) renderizar menor na tela do que precisava.
            cam.orthographicSize = RoomPreset.Height * tileSize * 0.52f;
        }
    }
}
