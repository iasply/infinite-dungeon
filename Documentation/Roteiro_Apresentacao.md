# Roteiro de Apresentação e Defesa — Infinite Dungeon (5 minutos)

Objetivo: cobrir **pitch comercial**, **escolhas de design**, **gameplay ao vivo na versão final (GitHub Pages)** e estar preparado para **Q&A técnico** sobre código e mecânicas.

---

## Estrutura do Vídeo / Defesa (5:00)

### 0:00 – 0:50 | Pitch Comercial (Vendendo a Ideia)
- **Abertura:** *"Infinite Dungeon é um roguelike top-down 2D onde cada descida gera uma masmorra inédita — e cada item que você escolhe levar é uma aposta real."*
- **Proposta de valor:**
  - Partidas rápidas, intensas e sempre diferentes (geração procedural de andares, salas e obstáculos).
  - Combate tático baseado em **estamina** e **adrenalina**, sem spam de botões.
  - Loop de risco e recompensa: vencer guarda novos equipamentos no **Arsenal permanente**; morrer custa aleatoriamente um dos itens carregados naquela corrida.
  - Extra: **PvP 1v1 online opcional** integrado com Photon Fusion usando apenas um código de sala.

---

### 0:50 – 2:05 | Escolhas de Design e Arquitetura
- **Três formas de arma, três ritmos de jogo:**
  - *Espada* (corte em meia-lua 180° + investida cortante), *Martelo* (impacto em área com atordoamento + onda de choque) e *Arco* (projéteis à distância que atravessam buracos + chuva de flechas).
  - As 9 armas surgem de 3 variações (*Rápida*, *Equilibrada*, *Pesada*), equilibradas por multiplicadores em `WeaponCatalog` para manter o DPS próximo e mudar o **ritmo**, não apenas o poder bruto.
- **Chefes como "versão extrema" do próprio jogador:**
  - *A Caçadora* (Arco), *O Colosso* (Martelo) e *O Duelista* (Espada) usam as mesmas regras e habilidades das armas do jogador — tornando os golpes legíveis antes mesmo de enfrentá-los.
- **UI e cena minimalistas em runtime:**
  - `MainMenu` e HUD são construídos 100% em código em tempo de execução, evitando conflitos de prefabs e facilitando manutenção e builds para múltiplas plataformas (Windows, Linux e WebGL no GitHub Pages).

---

### 2:05 – 4:30 | Demonstração de Gameplay (Versão Final Publicada)
> *Mostrar rodando na versão final publicada no Itch.io (`https://iury-amorim.itch.io/infinitedungeon`) — ou no navegador caso tenha publicado também o WebGL.*

1. **Menu Inicial & Arsenal (2:05 – 2:30):**
   - Mostrar o link público carregado no navegador, abrir **Meu Arsenal** (escolher armas/armadura ou deixar um slot vazio propositalmente) e **Estatísticas**.
   - Clicar em **Jogar**.
2. **Exploração, Combate e Obstáculos (2:30 – 3:35):**
   - Mostrar o movimento em 8 direções, dash (`Espaço`) consumindo estamina e corte em meia-lua / martelo / arco (`1/2/3`, clique esquerdo).
   - Destacar as portas trancadas enquanto há inimigos vivos e a abertura automática ao limpar a sala.
   - Mostrar obstáculos (buracos bloqueiam movimento, mas flechas passam por cima) e abrir um baú / coletar item (`E` para equipar ou `F` para guardar no arsenal).
   - Carregar a barra de adrenalina e usar a **habilidade especial** (botão direito).
3. **Chefe e Vitória (3:35 – 4:30):**
   - Entrar na última sala, enfrentar um dos chefes (mostrar leitura dos ataques e gerenciamento de estamina/poções).
   - Ao derrotar o chefe, mostrar o **portal de saída** abrindo, interagir com `E` e retornar automaticamente ao menu exibindo *"Fase concluída!"* e os espólios salvos no arsenal.

---

### 4:30 – 5:00 | Encerramento
- Mostrar rapidamente o painel de **Multiplayer (Photon Fusion)** no menu (explicar que basta compartilhar um código de sala para jogar PvP 1v1 na arena).
- Recapitular onde está hospedado (**Itch.io**: `https://iury-amorim.itch.io/infinitedungeon`), onde está o código (**GitHub**) e agradecer.

---

## Guia Rápido para Q&A Técnico (Perguntas Prováveis)

1. **"Como funciona a geração procedural do andar e das salas?"**
   - Em dois níveis: `FloorGenerator` gera o grafo/topologia em uma grade `9x9` (3 a 8 salas conectadas). Depois, `LevelAssembler` instancia `RoomPreset`s, abre portas nas direções conectadas, chama `RoomDecorator` para gerar paredes internas e buracos, e valida alcançabilidade com `ComputeReachableFromAllDoors` antes de posicionar inimigos e baús — garantindo que nenhuma sala nasça impossível.

2. **"Como os inimigos fazem pathfinding sem pesar no desempenho?"**
   - `RoomPathfinder` mantém um `DijkstraMap` único e compartilhado por todos os inimigos da sala, recalculado apenas quando o jogador muda de célula. Além disso, células encostadas em obstáculos recebem penalidade extra (`NearObstaclePenalty`) para os inimigos não ficarem presos em quinas.

3. **"Como funciona a IA dos inimigos e chefes?"**
   - `EnemyCombat` usa o padrão *Strategy* (`BoxHitStrategy` para corpo a corpo, `ProjectileStrategy` para distância) junto com antecipação de mira e reação ao dash do jogador. Os chefes reutilizam o mesmo sistema, somando `BossCatalog` (multiplicadores e recarga de adrenalina maior) e `BossMoveset` (golpe exclusivo adicional).

4. **"Como o jogo persiste o arsenal e as estatísticas?"**
   - `WeaponVault`, `ArmorVault` e `GameStats` persistem os dados em `PlayerPrefs`. `GameFlow` observa os eventos `Health.Died` e `LevelRuntime.LevelCompleted`: na vitória, salva o equipamento levado; na derrota, sorteia e remove apenas um item levado (garantindo que nunca remova a última unidade de cada tipo).

5. **"Como funciona o multiplayer PvP sem servidor dedicado?"**
   - Usa **Photon Fusion 2.1.4** em `GameMode.Shared` (com `WebSocket.jslib` no WebGL). Os clientes não trafegam o mapa pela rede: o código da sala é convertido em uma seed determinística via hash **FNV-1a** (`NetSession.Seed`), gerando o mesmo andar linear de 3 salas (Lobby 1, Arena, Lobby 2) nos dois lados.

6. **"Por que foi necessário ajustar a build WebGL para o GitHub Pages?"**
   - O GitHub Pages não permite configurar headers HTTP `Content-Encoding` para arquivos `.gz`/`.br`, então configuramos compressão Gzip com `DecompressionFallback` habilitado, arquivo `.nojekyll` em `docs/`, ocultação do botão *Sair* no navegador (`#if !UNITY_WEBGL`) e prevenção de scroll da página ao apertar `Espaço`/setas.
