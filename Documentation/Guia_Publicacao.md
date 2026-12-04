# Guia de Publicação — Itch.io

Este guia cobre a publicação do **Infinite Dungeon** no Itch.io (download do executável Windows).

---

## Itch.io (Download Windows)

O Itch.io aceita arquivos de até **1 GB** por upload e hospeda o executável **Windows Release** (`Builds/Release-Windows`).

### O que subir no Itch.io
- **Download Windows:**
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
