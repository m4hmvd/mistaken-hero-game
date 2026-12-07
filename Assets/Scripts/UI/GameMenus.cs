using EinabMan.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EinabMan.UI
{
    [DefaultExecutionOrder(-1000)]
    // Handles game-wide menu actions: the Esc pause menu in every level, loading the main menu, starting a new game, and game over.
    public sealed class GameMenus : MonoBehaviour
    {
        // Scene names and menu colours.
        private const string MainMenuScene = "MainMenu";
        private const string GameOverScene = "GameOver";
        private const string FirstLevel = "Level01";

        private static readonly Color Plum = new Color32(35, 27, 46, 255);
        private static readonly Color Maroon = new Color32(59, 37, 54, 255);
        private static readonly Color Gold = new Color32(255, 197, 110, 255);
        private static readonly Color Cream = new Color32(246, 227, 187, 255);

        // Set only on the main menu scene (so Esc does not open a pause menu there).
        [SerializeField] private EventSystem menuEvents;

        // Shared pause state. BlocksGameplay tells every other script to ignore input while paused, frozen, or on the frame a menu closed.
        private static GameMenus gameplayMenu;
        private static bool paused;
        private static int menuFrame = -1;
        public static bool BlocksGameplay => paused || Time.timeScale <= 0f || menuFrame == Time.frameCount;

        // What the pause menu keeps track of.
        private GameObject menu;
        private EventSystem events;
        private GameObject previousSelection;
        private Button primary;
        private Font bodyFont;
        private bool ownsPause;
        private bool previousAudioPause;
        private float previousTimeScale;

        // Runs once when the game starts: reset the pause state and add a pause menu whenever a level loads.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            gameplayMenu = null;
            paused = false;
            menuFrame = -1;
            SceneManager.sceneLoaded -= AddPauseMenu;
            SceneManager.sceneLoaded += AddPauseMenu;
        }

        // Also add one to the very first scene that was opened.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AddInitialPauseMenu()
        {
            AddPauseMenu(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        // Adds a pause menu to a scene, but only if it has a player in it (so menus and cutscene scenes are skipped).
        private static void AddPauseMenu(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || !scene.IsValid() ||
                (gameplayMenu && gameplayMenu.gameObject.scene == scene)) return;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.GetComponentInChildren<PlayerHealth>(true)) continue;
                var menuObject = new GameObject("Pause Menu");
                SceneManager.MoveGameObjectToScene(menuObject, scene);
                gameplayMenu = menuObject.AddComponent<GameMenus>();
                return;
            }
        }

        // On the main menu: highlight the first button so the keyboard works right away.
        private void Start()
        {
            if (menuEvents) menuEvents.SetSelectedGameObject(menuEvents.firstSelectedGameObject);
        }

        // Every frame: Esc toggles the pause menu (not during cutscene videos).
        private void Update()
        {
            if (menuEvents || !Input.GetKeyDown(KeyCode.Escape)) return;

            if (ownsPause || (Time.timeScale > 0f && !FindObjectOfType<VideoPlayer>()))
                SetPaused(!ownsPause);
        }

        // Pauses or resumes: freezes time and sound, and shows or hides the menu.
        private void SetPaused(bool value)
        {
            if (value == ownsPause) return;
            ownsPause = value;
            paused = value;
            menuFrame = Time.frameCount;

            if (value)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = true;

                if (!menu) BuildPauseMenu();
                previousSelection = events.currentSelectedGameObject;
                menu.SetActive(true);
                events.SetSelectedGameObject(primary.gameObject);
            }
            else
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                if (menu) menu.SetActive(false);
                if (events) events.SetSelectedGameObject(previousSelection);
            }
        }

        // If the level closes while paused, restore time and sound.
        private void OnDestroy()
        {
            if (!ownsPause) return;
            paused = false;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
        }

        // Starts a brand new game from Level 1 (lives and inventory are reset).
        public static void StartNewGame()
        {
            PlayerHealth.ResetLives();
            Load(FirstLevel);
        }

        // Goes to the main menu.
        public static void LoadMainMenu() => Load(MainMenuScene);

        // Shows the game over screen.
        public static void ShowGameOver()
        {
            Load(GameOverScene);
        }

        // Loads a scene with time and sound back to normal.
        private static void Load(string scene)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(scene);
        }

        // Used by the pause menu's "Main Menu" button.
        public void GoToMainMenu()
        {
            SetPaused(false);
            Load(MainMenuScene);
        }

        // Used by the main menu's buttons.
        public void PlayFromMenu() => StartNewGame();
        public void QuitGame() => Application.Quit();

        // Builds the pause menu in code: dark backdrop, panel, title, "Resume" and "Main Menu" buttons.
        private void BuildPauseMenu()
        {
            events = EventSystem.current;
            if (!events)
            {
                var input = new GameObject("Menu Event System", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(transform, false);
                events = input.GetComponent<EventSystem>();
            }

            bodyFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            menu = new GameObject("Pause Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            menu.transform.SetParent(transform, false);
            var canvas = menu.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = menu.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = (RectTransform)menu.transform;
            Image shade = Picture(root, "Backdrop", new Color32(21, 15, 29, 146));
            shade.raycastTarget = true;

            Image panel = Picture(root, "Menu Panel", new Color32(27, 20, 36, 255));
            Place(panel.rectTransform, 0, 0, 660, 464);
            RectTransform layout = panel.rectTransform;
            Accent(layout, "Top Border", new Color32(139, 87, 97, 255), 0, 230, 660, 3);
            Accent(layout, "Gold Corner", Gold, -277, 229, 106, 6);
            Accent(layout, "Gold Edge", Gold, -327, 178, 6, 102);
            Accent(layout, "Title Rule", new Color32(105, 71, 99, 255), 0, 57, 520, 2);
            Label(layout, "PAUSED", 80, Cream, 0, 134, 520, 120, true);
            primary = AddButton(layout, "Resume", -9, 520, true, () => SetPaused(false));
            LinkButtons(primary, AddButton(layout, "Main Menu", -101, 520, false, GoToMainMenu));
            Label(layout, "ESC  Resume", 23, new Color32(203, 179, 194, 255), 0, -183, 520, 42, false);
        }

        // Lets the keyboard/controller move between the two buttons.
        private static void LinkButtons(Button top, Button bottom)
        {
            top.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = bottom };
            bottom.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = top };
        }

        // Builds one styled button with its frame, colours, label and arrow.
        private Button AddButton(RectTransform parent, string title, float y, float width, bool featured,
            UnityAction action)
        {
            const float height = 74f;
            Color trim = featured ? new Color32(255, 211, 138, 255) : new Color32(149, 104, 117, 255);
            Color fill = featured ? Gold : Maroon;
            Color ink = featured ? Plum : Cream;
            Image hitbox = Picture(parent, title, Color.clear);
            hitbox.raycastTarget = true;
            RectTransform rect = hitbox.rectTransform;
            Place(rect, 0, y, width, height);

            Accent(rect, "Button Shadow", new Color32(10, 8, 18, 200), 4, -4, width, height - 16);
            Accent(rect, "Button Frame", trim, 0, 0, width, height - 16);
            Accent(rect, "Frame Corners", trim, 0, 0, width - 16, height);
            Image face = Accent(rect, "Button Face", fill, 0, 0, width - 6, height - 22);
            Accent(rect, "Top Bevel", fill, 0, 26, width - 20, 16);
            Accent(rect, "Bottom Bevel", fill, 0, -26, width - 20, 16);
            Accent(rect, "Icon Divider", featured ? new Color32(152, 87, 54, 255) : trim,
                width * 0.5f - 63, 0, 2, 40);

            Button button = hitbox.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.normalColor = featured ? new Color32(222, 210, 219, 255) : Color.white;
            colors.highlightedColor = featured ? Color.white : new Color32(255, 238, 222, 255);
            colors.pressedColor = new Color32(195, 169, 174, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.09f;
            if (!featured)
            {
                face.color = new Color32(83, 57, 76, 255);
                colors.normalColor = new Color32(181, 167, 181, 255);
                colors.selectedColor = Color.white;
                colors.highlightedColor = Color.white;
            }
            button.colors = colors;
            button.onClick.AddListener(action);

            Label(rect, title, 30, ink, -19, 0, width - 105, 58, true, TextAnchor.MiddleLeft);
            Label(rect, featured ? "›" : "‹", 42, ink, width * 0.5f - 33, 2, 40, 54, true);
            return button;
        }

        // Creates one coloured rectangle and places it.
        private static Image Accent(RectTransform parent, string name, Color color, float x, float y,
            float width, float height)
        {
            Image image = Picture(parent, name, color);
            Place(image.rectTransform, x, y, width, height);
            return image;
        }

        // Creates one text label and places it.
        private void Label(RectTransform parent, string value, int size, Color color, float x, float y,
            float width, float height, bool bold, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var obj = new GameObject(value, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var label = obj.GetComponent<Text>();
            label.font = bodyFont;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.fontSize = size;
            label.color = color;
            label.text = value;
            label.alignment = alignment;
            label.raycastTarget = false;
            Place(label.rectTransform, x, y, width, height);
        }

        // Creates a coloured rectangle that fills its parent.
        private static Image Picture(RectTransform parent, string name, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var picture = obj.GetComponent<Image>();
            picture.color = color;
            picture.raycastTarget = false;
            var rect = picture.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return picture;
        }

        // Centres a UI element at a position with a size.
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
