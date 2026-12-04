# Infinite Dungeon

Roguelike top-down 2D com masmorras geradas proceduralmente em Unity, combate baseado em estamina e adrenalina, três tipos de arma com nove variações, chefes únicos e modo PvP opcional online.

> **Página pública do jogo (Itch.io):** https://iury-amorim.itch.io/infinitedungeon

---

## Sobre o Jogo

Em **Infinite Dungeon**, cada tentativa gera um andar inédito sala por sala. Para avançar, o jogador precisa derrotar todos os inimigos da sala atual (destrancando as portas), gerenciar estamina e adrenalina, explorar o andar em busca de baús e poções e derrotar o chefe da última sala para abrir o portal de saída.

O risco faz parte da progressão:
- **Vitória:** todas as armas e a armadura carregadas ao atravessar o portal são guardadas no **Arsenal** permanente.
- **Derrota:** você perde aleatoriamente um dos itens que levou para a partida (nunca a última unidade de um tipo no acervo).

### Principais Características
- **Geração procedural em duas camadas:** topologia macro do andar (`FloorGenerator`) combinada com decoração e obstáculos por sala (`LevelAssembler` e `RoomDecorator`), garantindo caminhos alcançáveis entre portas, baús e inimigos.
- **9 variações de armas:** 3 formas (**Espada**, **Martelo**, **Arco**) × 3 variações (**Leve/Rápida**, **Equilibrada**, **Pesada**), cada uma com habilidade especial própria ativada com adrenalina cheia.
- **3 classes de armadura:** Leve, Equilibrada e Pesada, alterando mitigação de dano, velocidade de movimento e regeneração de estamina.
- **3 chefes únicos:** *A Caçadora* (Arco), *O Colosso* (Martelo) e *O Duelista* (Espada), utilizando versões extremas das mecânicas do jogador e golpes exclusivos.
- **Pathfinding eficiente:** `DijkstraMap` compartilhado por sala (`RoomPathfinder`), recalculado apenas quando o jogador muda de célula.
- **UI e sprites gerados em runtime:** cenas minimalistas (`MainMenu` e `SampleScene`) com interface, HUD e formas construídas dinamicamente via código.
- **Multiplayer PvP 1v1 opcional:** via **Photon Fusion** (modo *Shared*), com lobby seguro para trocar equipamentos, arena central compartilhada pela mesma seed e placar até 5 abates.

---

## Controles

| Ação | Comando |
| --- | --- |
| Movimentação (8 direções) | `W` `A` `S` `D` ou `Setas` |
| Dash (consome estamina) | `Espaço` |
| Selecionar arma (Espada / Martelo / Arco) | `1` / `2` / `3` |
| Ataque básico (direção do mouse) | `Botão Esquerdo do Mouse` |
| Habilidade especial (adrenalina cheia) | `Botão Direito do Mouse` |
| Interagir (baú, equipar drop, usar portal) | `E` |
| Guardar arma/armadura direto no arsenal | `F` |
| Pausar / Voltar ao menu (modo solo) | `ESC` |
| Abrir arsenal no lobby (modo PvP) | `Tab` |

---

## Screenshots da Gameplay

| Menu & Arsenal | Combate em Sala Procedural |
| :---: | :---: |
| ![Menu e Arsenal](Screenshots/arsenal.jpeg) | ![Combate em Sala Procedural](Screenshots/jogo_inimigos.jpeg) |

| Batalha contra Chefe | Multiplayer PvP 1v1 |
| :---: | :---: |
| ![Batalha contra Chefe](Screenshots/boss.jpeg) | ![Multiplayer PvP Online](Screenshots/pvp.jpeg) |

---

## Tecnologias Utilizadas

- **Motor Gráfico:** Unity `6000.6.0f1`
- **Linguagem:** C#
- **Renderização e UI:** Universal Render Pipeline (`17.6.0`), Unity uGUI (`2.6.0`)
- **Entrada:** Unity Input System (`1.20.0`)
- **Multiplayer (opcional):** Photon Fusion `2.1.4` (`GameMode.Shared` + WebSocket para WebGL)
- **Testes:** suíte de testes unitários/lógicos em `Tests/`

---

## Como Clonar, Compilar e Rodar Localmente

### Pré-requisitos
- [Unity Hub](https://unity.com/download) com o **Unity `6000.6.0f1`** instalado (e o módulo **WebGL Build Support** / **Linux Build Support**, caso queira gerar builds para essas plataformas).
- Git instalado.

### 1. Clonar o repositório
```bash
git clone https://github.com/iasply/infinite-dungeon.git
cd "infinite-dungeon"
```

### 2. Abrir e rodar no Unity Editor
1. No **Unity Hub**, clique em **Add → Add project from disk** e selecione a pasta clonada.
2. Abra o projeto no Unity `6000.6.0f1`.
3. Abra a cena `Assets/Scenes/MainMenu.unity`.
4. Pressione **Play** para jogar no Editor.

### 3. Compilar via linha de comando (opcional)
Feche o Unity Editor antes de rodar os scripts de build automatizados (`Assets/Scripts/Editor/BuildMenu.cs`):

**Windows (PowerShell):**
```powershell
# Build de mercado (sem cheats) para Windows
.\Tools\build.ps1 -Config release -Platform windows

# Build WebGL pronta para GitHub Pages (pasta docs/)
.\Tools\build.ps1 -Config pages

# Builds Dev + Release para Windows e Linux
.\Tools\build.ps1 -Config all -Platform all
```

**Linux / macOS / Git Bash:**
```bash
./Tools/build.sh release linux
./Tools/build.sh pages
```

### 4. Testar a build WebGL (`docs/`) localmente
Navegadores bloqueiam arquivos WebGL abertos diretamente via `file://`. Para testar localmente, suba um servidor HTTP simples na pasta `docs/`:
```bash
python -m http.server 8000 --directory docs
```
Depois acesse `http://localhost:8000`.

---

## Estrutura do Projeto

```text
├── Assets/
│   ├── Data/               # ScriptableObjects e presets de sala
│   ├── Photon/             # SDK do Photon Fusion 2.1.4
│   ├── Resources/          # Sprites de tiles e prefab de avatar de rede
│   ├── Scenes/             # MainMenu.unity e SampleScene.unity
│   ├── Scripts/
│   │   ├── Abilities/      # Habilidades especiais e movesets dos chefes
│   │   ├── Combat/         # Vida, estamina, adrenalina, projéteis, baús e HUD
│   │   ├── Editor/         # Menu e scripts de build (Windows/Linux/WebGL)
│   │   ├── Enemy/          # IA, escalonamento, chefes e estratégias de ataque
│   │   ├── Floor/          # Gerador topológico do andar (FloorGenerator)
│   │   ├── Game/           # MainMenu, GameFlow, PauseMenu, Stats, Arsenal e Cheats
│   │   ├── Gear/           # Catálogo e cofre de armaduras + sistema de interação
│   │   ├── Level/          # Montador da fase (LevelAssembler) e runtime
│   │   ├── Net/            # Integração multiplayer PvP (Photon Fusion)
│   │   ├── Player/         # Movimento, dash, combate e interações do jogador
│   │   ├── Room/           # Salas, decoração, portas, portal e DijkstraMap
│   │   ├── UI/             # Tema e helpers de layout em runtime
│   │   └── Weapons/        # Catálogo das 9 armas, loadout e cofre permanente
│   └── WebGLTemplates/     # Template WebGL customizado para publicação web
├── docs/                   # Build WebGL publicada via GitHub Pages
├── Packages/               # Manifesto de pacotes Unity
├── ProjectSettings/        # Configurações do projeto Unity
├── Tests/                  # Casos de teste da lógica do jogo
└── Tools/                  # Scripts de build em linha de comando (build.ps1 / build.sh)
```
