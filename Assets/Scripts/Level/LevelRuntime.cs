using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ProceduralHappy.Room;

namespace ProceduralHappy.Level
{
    /// <summary>
    /// Controla a fase jogável: monta a fase inteira uma vez (LevelAssembler), mas só
    /// instancia a sala atual como gameplay (RoomRuntime). Ao o jogador encostar numa
    /// porta, troca para a sala vizinha (se existir) e o reposiciona na porta oposta.
    /// Pressione R para gerar uma fase nova do zero, sem sair do Play.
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
        private Sprite tileSprite;

        private void Awake()
        {
            assembler = GetComponent<LevelAssembler>();
            tileSprite = CreateSquareSprite();
        }

        private void Start()
        {
            RegenerateAndRestart();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                RegenerateAndRestart();
            }
        }

        private void RegenerateAndRestart()
        {
            assembler.FloorGenerator.Generate();
            if (!assembler.Assemble())
            {
                return;
            }

            currentPosition = assembler.FloorGenerator.StartPosition;
            BuildRoom(currentPosition, null);
        }

        private void BuildRoom(Vector2Int position, Vector2Int? spawnFromDirection)
        {
            DetachCurrentRoom();

            RoomInstance data = assembler.Rooms[position];

            var go = new GameObject($"Room_{position.x}_{position.y}");
            go.transform.SetParent(transform);
            go.transform.localPosition = Vector3.zero;

            currentRoomRuntime = go.AddComponent<RoomRuntime>();
            currentRoomRuntime.ExitTaken += OnExitTaken;
            currentRoomRuntime.Build(data, tileSize, tileSprite);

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
            cam.orthographicSize = RoomPreset.Height * tileSize * 0.6f;
        }

        private Sprite CreateSquareSprite()
        {
            const int size = 8;
            var texture = new Texture2D(size, size);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
