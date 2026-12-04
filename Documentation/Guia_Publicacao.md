# Guia de Publicação — GitHub Pages e Itch.io

Este guia cobre as duas opções aceitas em `requisitos.txt` para deixar o **Infinite Dungeon** acessível publicamente.

---

## Opção A — GitHub Pages (WebGL direto da pasta `docs/`)

1. Aguarde a conclusão da build em `docs/` (`Tools/build.ps1 -Config pages`).
2. Teste localmente antes de subir:
   ```bash
   python -m http.server 8000 --directory docs
   ```
   Acesse `http://localhost:8000` e valide menu, combate, chefe, portal e (se quiser) PvP online.
3. Confirme que nenhum arquivo em `docs/Build/` ultrapassa **100 MB** (limite do GitHub).
4. Envie para o GitHub:
   ```bash
   git add .
   git commit -m "Adiciona documentacao, README e build WebGL para GitHub Pages"
   git push origin main
   ```
5. No GitHub, acesse o repositório → **Settings → Pages**:
   - **Source:** `Deploy from a branch`
   - **Branch:** `main` | Pasta: `/docs` → clique em **Save**.
6. Em 1–3 minutos o jogo ficará público em `https://iasply.github.io/procedural-happy/`.

---

## Opção B — Itch.io (WebGL no navegador e/ou Download Windows)

O Itch.io aceita arquivos de até **1 GB** por upload e pode hospedar tanto a versão **HTML5/WebGL** (a mesma da pasta `docs/`) quanto o executável **Windows Release** (`Builds/Release-Windows`).

### O que subir no Itch.io
- **Para rodar direto no navegador (recomendado):**
  1. Compacte o **conteúdo** da pasta `docs/` em um `.zip` (garantindo que `index.html`, `Build/` e `TemplateData/` fiquem na raiz do `.zip`, não dentro de uma subpasta `docs/`).
  2. No painel do projeto no Itch.io, em **Kind of project**, selecione **HTML**.
  3. Faça upload do `.zip` e marque **"This file will be played in the browser"**.
  4. Em **Viewport dimensions**, configure `1280 x 720` (ou `960 x 600`) e habilite **Fullscreen button**.
- **Para disponibilizar download Windows (opcional / plano B):**
  > **Importante:** Não suba `Builds/Dev-Windows` (contém o painel de Cheats). Gere antes a versão de mercado (usa Mono e leva menos de 1 minuto):
  ```powershell
  .\Tools\build.ps1 -Config release -Platform windows
  ```
  Compacte o conteúdo de `Builds/Release-Windows` em `InfiniteDungeon-Windows.zip` e faça upload marcando a plataforma **Windows**.

### Configurações obrigatórias na página do Itch.io
- **Visibility & access:** marcar **Public** (após salvar a primeira vez como Draft, mude para Public).
- **Descrição e Instruções (copiar e colar no campo Description):**

```markdown
**Infinite Dungeon** é um roguelike top-down 2D com masmorras geradas proceduralmente, combate tático baseado em estamina e adrenalina, 9 variações de armas, 3 armaduras, 3 chefes únicos e modo PvP 1v1 online opcional.

### Objetivo
Explore o andar sala por sala, derrote todos os inimigos para destrancar as portas, abra baús pelo caminho e vença o chefe da última sala para abrir o portal de saída.
- **Vitória:** os equipamentos carregados são guardados no seu Arsenal permanente.
- **Derrota:** você perde aleatoriamente um dos itens levados na corrida (nunca a última unidade do acervo).

### Controles
- **W A S D / Setas:** Mover em 8 direções
- **Espaço:** Dash (consome estamina)
- **1 / 2 / 3:** Trocar entre Espada, Martelo e Arco
- **Botão Esquerdo do Mouse:** Ataque básico (na direção do cursor)
- **Botão Direito do Mouse:** Habilidade especial (requer adrenalina cheia)
- **E:** Interagir (abrir baú, equipar item, usar portal)
- **F:** Guardar arma ou armadura encontrada direto no arsenal
- **ESC:** Pausar / voltar ao menu
- **Tab:** Abrir arsenal no lobby (modo PvP online)
```

### Instruções de Download e Instalação (copiar e colar no campo *Download and install instructions* do Itch.io)

```markdown
### Download e Instalação (Windows)
1. Faça o download do arquivo **InfiniteDungeon-Dev-Windows.zip**.
2. **Extraia (descompacte)** todo o conteúdo do `.zip` para uma pasta no seu computador (clique com o botão direito → *Extrair tudo...*). Não execute o jogo diretamente de dentro do `.zip`, pois ele precisa dos arquivos da pasta `ProceduralHappy_Data` e das DLLs ao lado do executável.
3. Abra a pasta extraída e execute **`ProceduralHappy.exe`**.
4. *(Opcional)* Caso o Windows SmartScreen exiba o aviso *"O Windows protegeu o computador"*, clique em **Mais informações → Executar assim mesmo**.
```
