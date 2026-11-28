using System;
using System.Collections.Generic;
using UnityEngine;
using ProceduralHappy.Combat;
using ProceduralHappy.Enemy;
using ProceduralHappy.Game;
using ProceduralHappy.Gear;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Room
{
    /// <summary>
    /// Instancia uma RoomInstance como objetos reais de gameplay: paredes sólidas (com
    /// colisor), chão visual, portas como triggers (evento PlayerEntered em cada uma) e
    /// um marcador por inimigo. É a versão "jogável" de uma sala, uma de cada vez.
    /// Uma sala já limpa (RoomInstance.Cleared) nunca mais gera inimigos ao reconstruir.
    /// </summary>
    public class RoomRuntime : MonoBehaviour
    {
        public float TileSize { get; private set; }
        public RoomInstance Data { get; private set; }
        public List<RoomDoor> Doors { get; } = new List<RoomDoor>();

        /// <summary>True enquanto houver pelo menos um inimigo vivo desta sala.</summary>
        public bool HasLivingEnemies => livingEnemies > 0;

        /// <summary>O jogador apertou E no portal e escolheu encerrar o andar.</summary>
        public event Action ExitTaken;

        private int livingEnemies;

        /// <summary>
        /// Em que célula cada item vivo está — a fonte pra reescrever a RoomInstance.
        /// Dois dicionários tipados, e não um só com verificação de tipo na hora de
        /// salvar: aqui é a fábrica, que legitimamente conhece os dois tipos concretos.
        /// </summary>
        private readonly Dictionary<WeaponDrop, Vector2Int> weaponDrops = new Dictionary<WeaponDrop, Vector2Int>();

        private readonly Dictionary<ArmorDrop, Vector2Int> armorDrops = new Dictionary<ArmorDrop, Vector2Int>();

        private LevelExitPortal exitPortal;

        /// <summary>Distância mínima, em células, entre a saída e o ponto onde o chefe caiu.</summary>
        private const int MinExitDistance = 10;

        /// <summary>Mapa de custo até o jogador, compartilhado pelos inimigos desta sala.</summary>
        public RoomPathfinder Pathfinder { get; private set; }

        public void Build(RoomInstance room, float tileSize)
        {
            Data = room;
            TileSize = tileSize;

            // antes dos tiles: os inimigos criados abaixo procuram o pathfinder no pai.
            Pathfinder = gameObject.AddComponent<RoomPathfinder>();
            Pathfinder.Build(this);

            for (int y = 0; y < RoomPreset.Height; y++)
            {
                for (int x = 0; x < RoomPreset.Width; x++)
                {
                    BuildTile(room.GetTile(x, y), x, y, LocalPosition(x, y));
                }
            }

            RestoreDrops();
            RestoreChest();

            // a saída já estava aberta e o jogador saiu e voltou nesta sala: reabre no
            // mesmo lugar, senão ele ficaria preso no andar sem ter como encerrar.
            if (Data.ExitCell.HasValue)
            {
                OpenExit(Data.ExitCell.Value);
            }

            UpdateDoorLocks();
        }

        private void UpdateDoorLocks()
        {
            bool locked = HasLivingEnemies;
            foreach (RoomDoor door in Doors)
            {
                door.SetLocked(locked);
            }
        }

        public Vector3 GetDoorLocalPosition(Vector2Int direction)
        {
            Vector2Int cell = RoomDoorLayout.GetCell(direction);
            return LocalPosition(cell.x, cell.y);
        }

        private Vector3 LocalPosition(int x, int y)
        {
            float offset = (RoomPreset.Width - 1) * TileSize / 2f;
            return new Vector3(x * TileSize - offset, y * TileSize - offset, 0f);
        }

        // --- conversão célula <-> mundo -------------------------------------------
        // Fica aqui junto de LocalPosition de propósito: é a mesma convenção de
        // coordenadas, e separar as duas metades seria pedir pra elas divergirem.

        /// <summary>Centro da célula, em coordenadas de mundo.</summary>
        public Vector3 WorldPositionOf(Vector2Int cell) =>
            transform.TransformPoint(LocalPosition(cell.x, cell.y));

        /// <summary>Célula que contém uma posição de mundo (pode cair fora da sala).</summary>
        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            float offset = (RoomPreset.Width - 1) * TileSize / 2f;

            return new Vector2Int(
                Mathf.RoundToInt((local.x + offset) / TileSize),
                Mathf.RoundToInt((local.y + offset) / TileSize));
        }

        /// <summary>True se um personagem consegue ficar em pé nesta célula.</summary>
        public bool IsWalkable(Vector2Int cell)
        {
            if (cell.x < 0 || cell.x >= RoomPreset.Width || cell.y < 0 || cell.y >= RoomPreset.Height)
            {
                return false;
            }

            var tile = (RoomTile)Data.GetTile(cell.x, cell.y);
            return tile == RoomTile.Floor || tile == RoomTile.Door || tile == RoomTile.Enemy;
        }

        private void BuildTile(int value, int x, int y, Vector3 localPos)
        {
            switch ((RoomTile)value)
            {
                case RoomTile.Wall:
                    CreateWall(localPos);
                    break;
                case RoomTile.Floor:
                    CreateFloor(localPos, TileSprites.Floor);
                    break;
                case RoomTile.Door:
                    CreateFloor(localPos, TileSprites.Door);
                    CreateDoor(localPos, x, y);
                    break;
                case RoomTile.Enemy:
                    CreateFloor(localPos, TileSprites.Floor);
                    // online é PvP: o adversário é outro jogador, não os inimigos da fase
                    if (!Data.Cleared && !ProceduralHappy.Net.NetSession.IsOnline)
                    {
                        CreateEnemy(localPos, x, y);
                    }
                    break;
                case RoomTile.Pit:
                    CreatePit(localPos);
                    break;
            }
        }

        private void CreateWall(Vector3 localPos)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(transform);
            go.transform.localPosition = localPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = TileSprites.Wall;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * TileSize;
        }

        /// <summary>
        /// Buraco no chão: colisor sólido (nenhum personagem atravessa) marcado com
        /// ProjectilePassable, que é o que faz o tiro passar por cima em vez de parar nele.
        /// </summary>
        private void CreatePit(Vector3 localPos)
        {
            var go = new GameObject("Pit");
            go.transform.SetParent(transform);
            go.transform.localPosition = localPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = TileSprites.Pit;
            sr.sortingOrder = -1;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * TileSize;

            go.AddComponent<ProjectilePassable>();
        }

        private void CreateFloor(Vector3 localPos, Sprite sprite)
        {
            var go = new GameObject("Floor");
            go.transform.SetParent(transform);
            go.transform.localPosition = localPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -1;
        }

        private void CreateDoor(Vector3 localPos, int x, int y)
        {
            if (!RoomDoorLayout.TryGetDirection(x, y, out Vector2Int direction))
            {
                return;
            }

            var go = new GameObject($"Door_{direction}");
            go.transform.SetParent(transform);
            go.transform.localPosition = localPos;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = Vector2.one * TileSize;

            var door = go.AddComponent<RoomDoor>();
            door.Direction = direction;
            Doors.Add(door);
        }

        // --- armas largadas no chão ---------------------------------------------------

        // --- baú do tesouro ------------------------------------------------------------

        /// <summary>
        /// Recria o baú se a sala tem um e ele ainda não foi aberto. Onde ele fica já foi
        /// validado na montagem do andar (chão, e alcançável a pé); aqui é só construir.
        /// </summary>
        private void RestoreChest()
        {
            if (!Data.ChestCell.HasValue || Data.ChestOpened)
            {
                return;
            }

            Vector2Int cell = Data.ChestCell.Value;
            TreasureChest chest = TreasureChest.Spawn(transform, LocalPosition(cell.x, cell.y));

            chest.Opened += OnChestOpened;
        }

        /// <summary>
        /// O baú larga o prêmio no chão ao lado e some para sempre. Largar em vez de dar na
        /// mão é o que faz o prêmio passar pela mesma ficha de troca do resto — inclusive a
        /// pergunta "trocar pelo seu X?".
        /// </summary>
        private void OnChestOpened(TreasureChest chest)
        {
            Data.ChestOpened = true;

            Vector2Int cell = Data.ChestCell ?? WorldToCell(chest.transform.position);
            SpawnChestReward(cell);

            Destroy(chest.gameObject);
        }

        /// <summary>
        /// O que sai do baú. A poção é a mais comum de propósito: ela é a única fonte de
        /// vida do jogo, e num andar longo é o que decide se dá pra continuar.
        /// </summary>
        private void SpawnChestReward(Vector2Int cell)
        {
            float roll = UnityEngine.Random.value;

            if (roll < 0.5f)
            {
                HealthPotion potion = HealthPotion.Spawn(transform, LocalPosition(cell.x, cell.y));
                potion.Consumed += p => Destroy(p.gameObject);
                return;
            }

            if (roll < 0.8f)
            {
                SpawnWeaponDrop(cell, WeaponCatalog.Random());
                return;
            }

            SpawnArmorDrop(cell, ArmorCatalog.Random());
        }

        // --- saída do andar ------------------------------------------------------------

        /// <summary>
        /// Abre a saída onde o último inimigo do andar caiu. Não encerra a fase: só avisa
        /// que dá pra sair. Quem decide é o jogador, clicando no portal — e enquanto ele
        /// não clicar, dá tempo de pegar o que o chefe largou.
        /// </summary>
        /// <summary>
        /// Sorteia onde a saída se abre: uma célula alcançável, longe de
        /// <paramref name="awayFrom"/> (onde o chefe caiu). Se nenhuma estiver longe o
        /// bastante, usa a mais distante que existir — melhor perto do que nenhuma.
        /// </summary>
        private Vector2Int ChooseExitCell(Vector2Int awayFrom)
        {
            bool[] reachable = RoomDecorator.ComputeReachable(Data.Tiles, awayFrom);

            var faraway = new List<Vector2Int>();
            Vector2Int best = awayFrom;
            int bestDistance = -1;

            for (int y = 0; y < RoomPreset.Height; y++)
            {
                for (int x = 0; x < RoomPreset.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!reachable[y * RoomPreset.Width + x] || Data.GetTile(x, y) != (int)RoomTile.Floor)
                    {
                        continue;
                    }

                    int distance = Mathf.Abs(x - awayFrom.x) + Mathf.Abs(y - awayFrom.y);

                    if (distance >= MinExitDistance)
                    {
                        faraway.Add(cell);
                    }

                    if (distance > bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            return faraway.Count > 0 ? faraway[UnityEngine.Random.Range(0, faraway.Count)] : best;
        }

        private void OpenExit(Vector2Int cell)
        {
            if (exitPortal != null)
            {
                return; // já está aberta
            }

            Data.ExitCell = cell;

            exitPortal = LevelExitPortal.Spawn(transform, LocalPosition(cell.x, cell.y));
            exitPortal.Activated += () => ExitTaken?.Invoke();
        }

        /// <summary>
        /// Onde o item cai: a célula em que o inimigo morreu. O colisor dele pode tê-lo
        /// deixado encavalado numa parede ou num buraco no instante da morte — nesse caso
        /// o item iria parar num lugar que o jogador não alcança, então cai de volta na
        /// célula onde ele nasceu, que é chão alcançável por construção.
        /// </summary>
        private Vector2Int DropCell(Vector3 deathPosition, Vector2Int spawnCell)
        {
            Vector2Int cell = WorldToCell(deathPosition);
            return IsWalkable(cell) ? cell : spawnCell;
        }

        private void SpawnWeaponDrop(Vector2Int cell, WeaponDefinition weapon)
        {
            WeaponDrop drop = WeaponDrop.Spawn(transform, LocalPosition(cell.x, cell.y), weapon);
            drop.WeaponSwapped += _ => SyncDrops();
            drop.Taken += OnWeaponDropTaken;

            weaponDrops[drop] = cell;
            SyncDrops();
        }

        /// <summary>
        /// O jogador levou a arma sem deixar nada no lugar. A sala tira o item da lista
        /// ANTES de destruí-lo: o Destroy do Unity só acontece no fim do frame, e um
        /// SyncDrops que rodasse antes disso ainda veria o objeto vivo e o gravaria de
        /// volta — fazendo o item reaparecer na próxima entrada.
        /// </summary>
        private void OnWeaponDropTaken(WeaponDrop drop)
        {
            weaponDrops.Remove(drop);
            SyncDrops();

            Destroy(drop.gameObject);
        }

        /// <summary>Mesma ordem do OnWeaponDropTaken: tira da lista antes do Destroy.</summary>
        private void OnArmorDropTaken(ArmorDrop drop)
        {
            armorDrops.Remove(drop);
            SyncDrops();

            Destroy(drop.gameObject);
        }

        private void SpawnArmorDrop(Vector2Int cell, ArmorDefinition armor)
        {
            ArmorDrop drop = ArmorDrop.Spawn(transform, LocalPosition(cell.x, cell.y), armor);
            drop.ArmorSwapped += _ => SyncDrops();
            drop.Taken += OnArmorDropTaken;

            armorDrops[drop] = cell;
            SyncDrops();
        }

        /// <summary>
        /// Copia os itens vivos de volta pra RoomInstance. Roda quando um cai e quando um é
        /// trocado — ou seja, SEMPRE que muda —, e é isso que faz o que ficou no chão
        /// continuar lá quando o jogador sai e volta: a sala é remontada do zero nessa hora.
        ///
        /// Cuidado: isto NÃO pode rodar no OnDestroy da sala. Lá os drops filhos já foram
        /// destruídos, o "pair.Key == null" do Unity dá true para todos, e a lista seria
        /// reescrita vazia — apagando exatamente o que ela deveria preservar. Era essa a
        /// causa de os itens sumirem ao trocar de sala.
        /// </summary>
        private void SyncDrops()
        {
            Data.DroppedWeapons.Clear();
            Data.DroppedArmors.Clear();

            foreach (var pair in weaponDrops)
            {
                if (pair.Key == null)
                {
                    continue;
                }

                Data.DroppedWeapons.Add(new DroppedWeapon
                {
                    Cell = pair.Value,
                    Kind = pair.Key.Weapon.Kind,
                    Variant = pair.Key.Weapon.Variant
                });
            }

            foreach (var pair in armorDrops)
            {
                if (pair.Key == null)
                {
                    continue;
                }

                Data.DroppedArmors.Add(new DroppedArmor
                {
                    Cell = pair.Value,
                    Class = pair.Key.Armor.Class
                });
            }
        }

        private void RestoreDrops()
        {
            foreach (DroppedWeapon dropped in Data.DroppedWeapons.ToArray())
            {
                SpawnWeaponDrop(dropped.Cell, WeaponCatalog.Get(dropped.Kind, dropped.Variant));
            }

            foreach (DroppedArmor dropped in Data.DroppedArmors.ToArray())
            {
                SpawnArmorDrop(dropped.Cell, ArmorCatalog.Get(dropped.Class));
            }
        }

        private void CreateEnemy(Vector3 localPos, int tileX, int tileY)
        {
            // Cada inimigo nasce com uma das 9 armas do jogo, e veste a cor dela: a matiz
            // diz o que ele faz, o tom diz se a arma é leve ou pesada.
            // Guardamos a arma DO CATÁLOGO: é ela que cai no chão se ele largar. O inimigo
            // empunha a versão enfraquecida, mas quem pega o drop recebe a arma inteira.
            // A última sala tem o CHEFE do andar. Ele empunha uma das 3 armas e a leva ao
            // limite: mais vida, corpo maior e a habilidade especial saindo o tempo todo.
            BossDefinition boss = Data.IsLastRoom ? BossCatalog.Random() : null;

            WeaponDefinition weapon = boss != null
                ? WeaponCatalog.Get(boss.Kind, WeaponVariant.Heavy)
                : WeaponCatalog.Random();

            // ...e com uma das 3 armaduras, as mesmas do jogador. Ela aparece como uma
            // moldura em volta dele: a cor de dentro diz a arma, a de fora diz a armadura.
            // O chefe nunca vem de armadura leve: ela quase não apara, e um chefe que
            // derrete igual a um inimigo comum não é chefe.
            ArmorDefinition armorWorn = boss != null
                ? ArmorCatalog.Get(UnityEngine.Random.value < 0.5f ? ArmorClass.Heavy : ArmorClass.Balanced)
                : ArmorCatalog.Random();

            var go = new GameObject(boss != null
                ? $"Boss_{boss.DisplayName}"
                : $"Enemy_{weapon.Kind}_{weapon.Variant}_{armorWorn.Class}");
            go.transform.SetParent(transform);
            go.transform.localPosition = localPos;

            // A forma do corpo é a da arma que ele carrega — losango de espada, triângulo de
            // arco, hexágono de martelo — e não mais um quadrado igual pra todo mundo: a
            // silhueta já diz o que ele faz antes da cor confirmar.
            CreateArmorOutline(go.transform, armorWorn.Tint, weapon.Kind);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WeaponIconSprite.Shaded(weapon.Kind);
            sr.color = boss != null ? boss.Tint : weapon.Tint;
            sr.sortingOrder = 1;

            // O chefe é maior, e o corpo cresce junto. Escalar o GameObject inteiro faria o
            // colisor crescer também, o que é o certo — mas por isso as escalas do catálogo
            // são modestas: um corpo largo demais tromba nas quinas da sala.
            float scale = boss != null ? boss.Scale : 1f;
            go.transform.localScale = Vector3.one * scale;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = false; // sólido: bate em parede e no player ao perseguir
            // Mesmo corpo do jogador: cabe onde ele cabe. O chefe cresce na tela, mas o
            // colisor tem um teto — o diâmetro nunca passa de 90% de um bloco, senão ele
            // não atravessa corredor de 1 bloco por onde o pathfinder o manda e fica preso
            // onde um inimigo comum passaria.
            float maxRadius = TileSize * 0.45f / Mathf.Max(scale, 1f);
            collider.radius = Mathf.Min(CharacterBody.Radius, maxRadius);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<EnemyMarker>();
            go.AddComponent<Stagger>();

            // Depois do Stagger e do SpriteRenderer de propósito: a arrancada procura os
            // dois no Awake dela, e o Awake roda no instante do AddComponent.
            go.AddComponent<EnemyLunge>();

            // Mesma barra do jogador, mas enchendo mais rápido e começando num ponto
            // sorteado: se todos partissem de zero, as habilidades da sala sairiam todas
            // no mesmo instante.
            var enemyAdrenaline = go.AddComponent<Adrenaline>();
            enemyAdrenaline.ChargeMultiplier = boss != null
                ? boss.AdrenalineMultiplier
                : EnemyArsenal.AdrenalineChargeMultiplier;
            enemyAdrenaline.RandomizeStart(0.5f);

            // Antes de Health/Stamina: os dois procuram a armadura no Awake deles, e o
            // Awake de um componente roda assim que ele é adicionado.
            go.AddComponent<Armor>().Equip(armorWorn);

            var health = go.AddComponent<Health>();
            go.AddComponent<Stamina>();

            // Sem isto o corpo sumia no mesmo quadro em que a vida zerava — nenhum peso na
            // morte, por mais forte que o golpe final tivesse sido.
            go.AddComponent<DeathFade>();

            WeaponDefinition carried = boss != null
                ? EnemyArsenal.ForBoss(weapon, boss)
                : EnemyArsenal.ForEnemy(weapon);

            if (boss != null)
            {
                // A vida só pode ser ajustada DEPOIS do AddComponent: o Awake do Health roda
                // no instante em que ele é adicionado, e já enche a barra com o valor padrão.
                health.SetMaxAndFill(health.Max * boss.HealthMultiplier * Cheats.BossHealth.Value);

                // Chefe não fica no chão por muito tempo: o martelo atordoa menos nele.
                go.GetComponent<Stagger>().StunScale = Cheats.BossStun.Value;
            }

            var combat = go.AddComponent<EnemyCombat>();
            combat.Weapon = carried;
            combat.Boss = boss;
            combat.TileSize = TileSize;

            go.AddComponent<WorldHealthBar>();

            livingEnemies++;

            // A posição é lida na hora da morte, não agora: o inimigo anda, e o item tem
            // que cair onde ele caiu — não onde ele nasceu.
            Transform enemyTransform = go.transform;
            health.Died += () => OnEnemyDied(tileX, tileY, enemyTransform.position, weapon, armorWorn);
        }

        /// <summary>
        /// Mesma forma do corpo, maior, atrás dele, na cor da armadura — lê como uma borda.
        /// Usa a versão lisa (não sombreada): sombrear os dois faria o contorno competir
        /// com o brilho do corpo em vez de ficar atrás dele.
        /// </summary>
        private void CreateArmorOutline(Transform parent, Color tint, WeaponKind kind)
        {
            var go = new GameObject("ArmorOutline", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 1.32f;

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = WeaponIconSprite.Flat(kind);
            sr.color = tint;
            sr.sortingOrder = 0;
        }

        /// <summary>
        /// Sorteia o que cai, se cair algo. UM sorteio só, com as duas faixas lado a lado:
        /// é o que garante que arma e armadura nunca caem juntas, mantendo cada taxa
        /// exata — a de armadura sendo metade da de arma.
        /// </summary>
        private void RollDrop(Vector2Int cell, WeaponDefinition weapon, ArmorDefinition armorWorn,
            float weaponChance)
        {
            float armorChance = weaponChance * EnemyArsenal.ArmorDropRatio;
            float roll = UnityEngine.Random.value;

            if (roll < weaponChance)
            {
                SpawnWeaponDrop(cell, weapon);
            }
            else if (roll < weaponChance + armorChance)
            {
                SpawnArmorDrop(cell, armorWorn);
            }
        }

        private void OnEnemyDied(int tileX, int tileY, Vector3 deathPosition, WeaponDefinition weapon,
            ArmorDefinition armorWorn)
        {
            // Converte a célula pra chão permanentemente: essa sala nunca mais gera
            // esse inimigo, mesmo que seja reconstruída ao reentrar.
            Data.Tiles[tileY * RoomPreset.Width + tileX] = (int)RoomTile.Floor;

            livingEnemies--;
            GameStats.AddEnemyKilled();

            // O que fecha o andar larga a arma com muito mais frequência. Decrementar
            // antes do sorteio é o que deixa essa condição legível: "não sobrou ninguém".
            bool endsTheFloor = Data.IsLastRoom && livingEnemies <= 0;
            float dropChance = endsTheFloor ? EnemyArsenal.LastEnemyDropChance : EnemyArsenal.DropChance;

            Vector2Int deathCell = DropCell(deathPosition, new Vector2Int(tileX, tileY));
            RollDrop(deathCell, weapon, armorWorn, dropChance);

            // Depois do drop, e longe dele: a saída não pode ficar em cima do que o chefe
            // largou, senão o E que pega a arma e o E que sai da fase disputam a mesma
            // tecla no mesmo lugar — e sair sem querer custaria o item.
            if (endsTheFloor)
            {
                GameStats.AddBossDefeated();
                OpenExit(ChooseExitCell(deathCell));
            }

            if (livingEnemies <= 0)
            {
                Data.Cleared = true;
                GameStats.AddRoomCleared();
            }

            UpdateDoorLocks();
        }
    }
}
