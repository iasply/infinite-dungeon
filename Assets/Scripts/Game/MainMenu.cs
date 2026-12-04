using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProceduralHappy.Gear;
using ProceduralHappy.UI;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Menu inicial. Igual ao resto do projeto, monta a UI inteira em runtime — a cena
    /// MainMenu só precisa de uma câmera e de um objeto com este script.
    /// "Jogar" carrega a fase; ao morrer ou limpar a última sala o
    /// <see cref="GameFlow"/> traz o jogador de volta pra cá.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string title = "INFINITE DUNGEON";
        [SerializeField] private Vector2 buttonSize = new Vector2(260f, 56f);
        [SerializeField] private Color backgroundColor = UITheme.Background;
        [SerializeField] private Color buttonColor = UITheme.Accent;
        [SerializeField] private float arsenalColumnWidth = 360f;
        [SerializeField] private float statsPanelWidth = 380f;

        // A pilha do topo, de cima para baixo. Separadas o bastante para o bloco de
        // resultado (duas linhas) caber inteiro acima do primeiro botão.
        private const float TitleY = 200f;
        private const float ResultY = 128f;
        private const float DetailY = 88f;
        private const float FirstButtonY = 14f;

        private Font font;
        private ArsenalPanel arsenal;
        private StatsPanel stats;
        private CheatsPanel cheats;

        private void Start()
        {
            font = HudLayout.Font;

            // garante o kit inicial antes de desenhar qualquer contagem na tela
            WeaponVault.EnsureStartingKit();
            ArmorVault.EnsureStartingKit();

            EnsureEventSystem();
            Transform root = BuildCanvas();

            // Coluna única de cima para baixo. Os Y são espaçados a partir da ALTURA de
            // cada bloco: o aviso de derrota e o botão Jogar se sobrepunham porque os
            // números vinham de antes de existir uma segunda linha de resultado.
            CreateLabel(root, title, 52, FontStyle.Bold, Color.white, new Vector2(0f, TitleY), new Vector2(900f, 80f));
            CreateResultLabel(root);

            float step = buttonSize.y + 16f;
            CreateButton(root, "Jogar", new Vector2(0f, FirstButtonY), StartGame);
            CreateButton(root, "Meu arsenal", new Vector2(0f, FirstButtonY - step), OpenArsenal);
            CreateButton(root, "Estatísticas", new Vector2(0f, FirstButtonY - step * 2f), OpenStats);
#if !UNITY_WEBGL
            CreateButton(root, "Sair", new Vector2(0f, FirstButtonY - step * 3f), QuitGame);
#endif

            Button cheatsButton = Cheats.Available ? CreateCheatsButton(root) : null;

            // por último: fica por cima dos botões quando aberto
            arsenal = ArsenalPanel.Create(root, arsenalColumnWidth, font, buttonColor);
            stats = StatsPanel.Create(root, statsPanelWidth, font, buttonColor);

            if (cheatsButton != null)
            {
                cheats = CheatsPanel.Create(root, 440f, font);
                cheatsButton.onClick.AddListener(cheats.Show);
            }
        }

        /// <summary>Botão que abre o painel de cheats, só em Editor/Development Build. Canto inferior esquerdo.</summary>
        private Button CreateCheatsButton(Transform root)
        {
            var size = new Vector2(160f, 44f);
            var go = new GameObject("Button_Cheats", typeof(RectTransform));
            go.transform.SetParent(root, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(16f, 16f);

            var image = go.AddComponent<Image>();
            image.color = UITheme.Warning;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            HudLayout.ApplyButtonColors(button, UITheme.Warning);

            var label = CreateLabel(go.transform, "Cheats", 22, FontStyle.Bold, Color.black, Vector2.zero, size);
            HudLayout.Stretch(label.rectTransform);

            return button;
        }

        private void OpenArsenal() => arsenal.Show();

        private void OpenStats() => stats.Show();

        private void StartGame()
        {
            GameStats.AddGameStarted();
            LastGameResult.Value = GameResult.None;
            SceneManager.LoadScene(GameScenes.Level);
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CreateResultLabel(Transform root)
        {
            GameResult result = LastGameResult.Value;
            if (result == GameResult.None)
            {
                return;
            }

            bool victory = result == GameResult.Victory;
            string message = victory ? "Fase concluída!" : "Você morreu.";
            Color color = victory ? new Color(0.35f, 0.9f, 0.45f) : new Color(0.9f, 0.3f, 0.3f);

            CreateLabel(root, message, 28, FontStyle.Normal, color, new Vector2(0f, ResultY), new Vector2(900f, 40f));

            if (victory)
            {
                CreateSpoilsLabel(root);
            }
            else
            {
                CreateLossLabel(root);
            }
        }

        /// <summary>O que a derrota custou — dizer qual arma sumiu evita o jogador achar que é bug.</summary>
        private void CreateLossLabel(Transform root)
        {
            string lost = LastRunLoss.Value;

            string message = !string.IsNullOrEmpty(lost)
                ? $"Perdeu: {lost}"
                : "Não havia o que perder desta vez.";

            CreateLabel(root, message, 19, FontStyle.Italic, new Color(0.9f, 0.5f, 0.5f),
                new Vector2(0f, DetailY), new Vector2(900f, 28f));
        }

        /// <summary>
        /// O que a vitória acrescentou ao arsenal. Só as armas inéditas: repetir o que já
        /// estava guardado não é notícia.
        /// </summary>
        private void CreateSpoilsLabel(Transform root)
        {
            List<WeaponDefinition> spoils = LastRunSpoils.Value;
            if (spoils == null || spoils.Count == 0)
            {
                return;
            }

            var names = new string[spoils.Count];
            for (int i = 0; i < spoils.Count; i++)
            {
                names[i] = spoils[i].DisplayName;
            }

            CreateLabel(root, $"Guardado no arsenal: {string.Join(", ", names)}", 19, FontStyle.Italic,
                new Color(1f, 0.85f, 0.35f), new Vector2(0f, DetailY), new Vector2(900f, 28f));
        }

        // --- montagem da UI ---------------------------------------------------------

        /// <summary>
        /// Botões precisam de um EventSystem pra receber clique. O projeto usa só o
        /// Input System novo (activeInputHandler = 1), então o módulo tem que ser o
        /// InputSystemUIInputModule — o StandaloneInputModule antigo lança erro.
        /// </summary>
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private Transform BuildCanvas()
        {
            // interactive: true — o menu tem botão, precisa do GraphicRaycaster.
            Canvas canvas = HudLayout.CreateCanvas("MainMenu_Canvas", 0, interactive: true,
                scale: HudLayout.MenuScale);

            var background = new GameObject("Background", typeof(RectTransform));
            background.transform.SetParent(canvas.transform, false);
            HudLayout.Stretch(background.GetComponent<RectTransform>());
            background.AddComponent<Image>().color = backgroundColor;

            return canvas.transform;
        }

        private Text CreateLabel(Transform parent, string content, int fontSize, FontStyle style,
            Color color, Vector2 position, Vector2 size)
        {
            var go = new GameObject($"Label_{content}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Center(go.GetComponent<RectTransform>(), position, size);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;

            return text;
        }

        private void CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Button_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Center(go.GetComponent<RectTransform>(), position, buttonSize);

            var image = go.AddComponent<Image>();
            image.color = buttonColor;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            HudLayout.ApplyButtonColors(button, buttonColor);

            var labelText = CreateLabel(go.transform, label, 26, FontStyle.Bold, Color.white, Vector2.zero, buttonSize);
            HudLayout.Stretch(labelText.rectTransform);
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

    }
}
