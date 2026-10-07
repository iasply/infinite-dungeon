using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ProceduralHappy.UI;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Menu de pausa da fase: ESC congela o jogo (Time.timeScale = 0) e oferece voltar ao
    /// menu principal. Instala-se sozinho ao carregar a cena da fase, então não depende de
    /// nenhum objeto na cena. Quem lê input em Update (jogador, interação, cheats) precisa
    /// consultar <see cref="IsPaused"/>, porque timeScale 0 não impede leitura de input.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private static readonly Vector2 ButtonSize = new Vector2(260f, 56f);

        public static bool IsPaused { get; private set; }

        private GameObject overlay;

        // Com "Reload Domain" desligado no Editor os statics sobrevivem entre um Play e
        // outro: sem este reset, IsPaused ficaria preso em true e o handler abaixo seria
        // inscrito de novo a cada Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallOnStartScene()
        {
            // sceneLoaded não dispara para a cena que já estava aberta ao iniciar o Play
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == GameScenes.Level && FindFirstObjectByType<PauseMenu>() == null)
            {
                new GameObject("PauseMenu").AddComponent<PauseMenu>();
            }
        }

        private void Start()
        {
            EnsureEventSystem();
            Build();
            overlay.SetActive(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetPaused(!IsPaused);
            }
        }

        private void OnDestroy()
        {
            // trocar de cena pausado deixaria o menu seguinte congelado
            if (IsPaused)
            {
                IsPaused = false;
                Time.timeScale = 1f;
            }
        }

        private void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            overlay.SetActive(paused);
        }

        private void ReturnToMenu()
        {
            SetPaused(false);
            LastGameResult.Value = GameResult.None; // desistir não é vitória nem derrota
            SceneManager.LoadScene(GameScenes.MainMenu);
        }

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

        private void Build()
        {
            Canvas canvas = HudLayout.CreateCanvas("Pause_Canvas", 500, interactive: true,
                scale: HudLayout.MenuScale);
            canvas.transform.SetParent(transform, false);

            overlay = new GameObject("Overlay", typeof(RectTransform));
            overlay.transform.SetParent(canvas.transform, false);
            HudLayout.Stretch(overlay.GetComponent<RectTransform>());
            overlay.AddComponent<Image>().color = UITheme.Overlay;

            Font font = HudLayout.Font;
            CreateLabel(font, "PAUSADO", 48, new Vector2(0f, 110f), new Vector2(600f, 70f));
            CreateButton(font, "Continuar", new Vector2(0f, 20f), UITheme.Accent, () => SetPaused(false));
            CreateButton(font, "Sair para o menu", new Vector2(0f, -56f), UITheme.Danger, ReturnToMenu);
        }

        private void CreateLabel(Font font, string content, int size, Vector2 position, Vector2 area)
        {
            var go = new GameObject($"Label_{content}", typeof(RectTransform));
            go.transform.SetParent(overlay.transform, false);
            Center(go.GetComponent<RectTransform>(), position, area);

            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.color = UITheme.TextPrimary;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
        }

        private void CreateButton(Font font, string label, Vector2 position, Color color,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Button_{label}", typeof(RectTransform));
            go.transform.SetParent(overlay.transform, false);
            Center(go.GetComponent<RectTransform>(), position, ButtonSize);

            var image = go.AddComponent<Image>();
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            HudLayout.ApplyButtonColors(button, color);

            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(go.transform, false);
            HudLayout.Stretch(text.rectTransform);
            text.font = font;
            text.text = label;
            text.fontSize = 26;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }
    }
}
