using UnityEngine;
using UnityEngine.UI;

namespace EinabMan.UI
{
    [DisallowMultipleComponent]
    // The on-screen HUD: level name, objective, hearts, lives, jujube counter, move cooldowns, boss health bar, and the "Press E" prompt.
    public sealed class EinabHud : MonoBehaviour
    {
        // The 7 levels (the number is shown as "LEVEL 01" and so on).
        public enum Stage { AccidentalHero = 1, RooftopTrail = 2, WantedHero = 3, ScorpionsTrap = 4, CityInChaos = 5, FoodFight = 6, FinalMistake = 7 }

        // The HUD's parts and settings (set in the Inspector).
        [SerializeField] private Stage startingStage = Stage.FoodFight;
        [SerializeField, Min(1)] private int maxPlayerHealth = 5;
        [SerializeField] private Image playerHealthFill;
        [SerializeField] private Image playerHealthIcon;
        [SerializeField] private Text playerHealthCount, playerLives;
        [SerializeField] private Image[] hearts;
        [SerializeField] private Sprite heartFull, heartEmpty;
        [SerializeField] private GameObject objectivePanel, bossPanel, interactionPanel;
        [SerializeField] private Text levelLabel, objectiveText, bossName, bossCount, interactionText;
        [SerializeField] private Image dashIcon, superIcon, bossTrack, bossFill;
        [SerializeField] private Text dashState, superState;
        [SerializeField] private GameObject airPunchSlot;
        [SerializeField] private Image airPunchIcon;
        [SerializeField] private Text airPunchState;
        [SerializeField] private Sprite faresTrack, faresFill, tamerTrack, tamerFill;

        // What the HUD keeps track of (it only redraws numbers when they change).
        private int bossMax;
        private Text jujubeCount;
        private int? defaultObjectiveMaxSize;
        private int lastDashCooldown = -1;
        private int lastCooldown = -1;
        private int lastAirPunchCooldown = -1;
        private static readonly Color spentTint = new Color(0.55f, 0.49f, 0.57f, 0.36f);

        // The picture behind the "Press E" prompt (other UI copies its look).
        internal Sprite InteractionPlate =>
            interactionPanel && interactionPanel.TryGetComponent(out Image plate) ? plate.sprite : null;

        // Before start: set up the HUD for the level chosen in the Inspector.
        private void Awake()
        {
            if (bossMax == 0) InitializeFromScene();
        }

        // Uses the starting level and objective typed into the scene.
        private void InitializeFromScene()
        {
            InitializeLevel(startingStage, objectiveText ? objectiveText.text : string.Empty);
        }

        // Sets up the HUD for a level with its default opening objective.
        public void SetLevel(Stage stage)
        {
            string objective = stage switch
            {
                Stage.AccidentalHero => "Inspect the formula bench",
                Stage.RooftopTrail => "Find the missing parcel",
                Stage.WantedHero => "Reach the shop shutter",
                Stage.ScorpionsTrap => "The Scorpion's Trap",
                Stage.CityInChaos => "Talk to Taysir",
                Stage.FinalMistake => "Reach the storage tower",
                _ => "Reach the food warehouse"
            };
            InitializeLevel(stage, objective);
        }

        // Writes the level number, picks the right boss name and bar art, and resets everything.
        private void InitializeLevel(Stage stage, string openingObjective)
        {
            bool final = stage == Stage.FinalMistake;
            bossMax = final ? 8 : 6;
            if (levelLabel) levelLabel.text = $"LEVEL {(int)stage:00}";
            if (bossName)
            {
                bossName.text = stage switch
                {
                    Stage.ScorpionsTrap => "AL-AQRAB",
                    Stage.FinalMistake => "TAMER",
                    _ => "FARES"
                };
            }
            if (bossTrack) bossTrack.sprite = final ? tamerTrack : faresTrack;
            if (bossFill) bossFill.sprite = final ? tamerFill : faresFill;
            SetObjective(openingObjective);
            SetPlayerHealth(maxPlayerHealth);
            SetDashCooldown(0f);
            SetSuperPunchCooldown(0f);
            HideBoss();
            HideInteraction();
        }

        // Changes the objective text (optionally with a smaller maximum font size). Empty text hides the panel.
        public void SetObjective(string value, int? maxFontSize = null)
        {
            if (objectiveText)
            {
                defaultObjectiveMaxSize ??= objectiveText.resizeTextMaxSize;
                objectiveText.resizeTextMaxSize = maxFontSize ?? defaultObjectiveMaxSize.Value;
                objectiveText.text = value;
            }
            if (objectivePanel) objectivePanel.SetActive(!string.IsNullOrWhiteSpace(value));
        }

        // Makes the objective box taller and lets long text wrap and shrink to fit.
        public void FixObjectiveLayout()
        {
            if (objectivePanel)
            {
                RectTransform panel = objectivePanel.GetComponent<RectTransform>();
                if (panel) panel.sizeDelta = new Vector2(panel.sizeDelta.x, 112f);
            }

            if (!objectiveText) return;
            RectTransform textRect = objectiveText.rectTransform;
            if (textRect)
            {
                textRect.anchoredPosition = new Vector2(textRect.anchoredPosition.x, -38f);
                textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, 66f);
            }

            objectiveText.resizeTextForBestFit = true;
            objectiveText.resizeTextMinSize = 12;
            objectiveText.resizeTextMaxSize = 22;
            objectiveText.horizontalOverflow = HorizontalWrapMode.Wrap;
            objectiveText.verticalOverflow = VerticalWrapMode.Overflow;
            objectiveText.alignment = TextAnchor.UpperLeft;
            defaultObjectiveMaxSize = 22;
        }

        // Swaps in different art for the health bar.
        public void SetHealthBarSprites(Sprite trackSprite, Sprite fillSprite)
        {
            foreach (Image image in GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Health track" && trackSprite) image.sprite = trackSprite;
                if (image.name == "Health fill" && fillSprite)
                {
                    image.sprite = fillSprite;
                    image.type = Image.Type.Filled;
                    image.fillMethod = Image.FillMethod.Horizontal;
                }
            }
        }

        // Sets how many hearts the player can have (shows/hides heart icons).
        public void SetMaxHealth(int maximum)
        {
            maxPlayerHealth = Mathf.Max(1, maximum);
            if (hearts != null)
            {
                for (int i = 0; i < hearts.Length; i++)
                {
                    if (!hearts[i]) continue;
                    hearts[i].gameObject.SetActive(i < maxPlayerHealth);
                }
            }
            SetPlayerHealth(maxPlayerHealth, maxPlayerHealth);
        }

        // Sets the hearts using the HUD's own maximum.
        public void SetPlayerHealth(int remaining)
        {
            SetPlayerHealth(remaining, maxPlayerHealth);
        }

        // Shows the lives counter.
        public void SetPlayerLives(int remaining)
        {
            if (playerLives) playerLives.text = $"LIVES  {remaining}";
        }

        // Shows a jujube counter under the lives (created the first time it is needed).
        public void SetJujubeCount(int collected, int total)
        {
            if (!playerLives) return;
            if (!jujubeCount)
            {
                var panel = (RectTransform)playerLives.transform.parent;
                jujubeCount = Instantiate(playerLives, panel);
                jujubeCount.name = "Jujube count";
                jujubeCount.raycastTarget = false;
                jujubeCount.rectTransform.anchoredPosition = new Vector2(0f, -panel.rect.height - 5f);
                jujubeCount.rectTransform.sizeDelta = new Vector2(200f, 22f);
                var outline = jujubeCount.GetComponent<Outline>();
                if (!outline) outline = jujubeCount.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.13f, 0.08f, 0.12f);
            }
            jujubeCount.text = $"JUJUBES  {collected}/{total}";
        }

        // Fills the health bar and heart icons to match the player's hearts.
        public void SetPlayerHealth(int remaining, int maxHealth)
        {
            int maximum = Mathf.Max(1, maxHealth);
            int current = Mathf.Clamp(remaining, 0, maximum);
            if (playerHealthFill) playerHealthFill.fillAmount = (float)current / maximum;
            if (playerHealthIcon) playerHealthIcon.sprite = current > 0 ? heartFull : heartEmpty;
            if (playerHealthCount) playerHealthCount.text = $"{current} / {maximum}";
            if (hearts == null) return;
            for (int i = 0; i < hearts.Length; i++)
                if (hearts[i]) hearts[i].sprite = i < current ? heartFull : heartEmpty;
        }

        // Greys out the dash icon and shows the seconds left until it can be used.
        public void SetDashCooldown(float remainingSeconds)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
            if (seconds == lastDashCooldown) return;
            lastDashCooldown = seconds;
            if (dashIcon) dashIcon.color = seconds == 0 ? Color.white : spentTint;
            if (dashState)
            {
                dashState.text = seconds > 0 ? seconds + "s" : string.Empty;
                dashState.gameObject.SetActive(seconds > 0);
            }
        }

        // Pass remaining gameplay time so the HUD follows pause and checkpoint resets.
        public void SetSuperPunchCooldown(float remainingSeconds)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
            if (seconds == lastCooldown) return;
            lastCooldown = seconds;
            if (superIcon) superIcon.color = seconds == 0 ? Color.white : spentTint;
            if (superState)
            {
                superState.text = seconds == 0 ? string.Empty : seconds + "s";
                superState.gameObject.SetActive(seconds > 0);
            }
        }

        // Greys out the air punch icon and shows the seconds left until it can be used.
        public void SetAirPunchCooldown(float remainingSeconds)
        {
            if (!airPunchSlot) return;
            if (!airPunchSlot.activeSelf) airPunchSlot.SetActive(true);
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
            if (seconds == lastAirPunchCooldown) return;
            lastAirPunchCooldown = seconds;
            if (airPunchIcon) airPunchIcon.color = seconds == 0 ? Color.white : spentTint;
            if (!airPunchState) return;
            airPunchState.text = seconds > 0 ? seconds + "s" : string.Empty;
            airPunchState.gameObject.SetActive(seconds > 0);
        }

        // Shows the boss bar and fills it to match the boss's health.
        public void SetBossHealth(int remaining)
        {
            if (bossMax == 0) InitializeFromScene();
            int current = Mathf.Clamp(remaining, 0, bossMax);
            if (bossCount) bossCount.text = current + " / " + bossMax;
            if (bossFill) bossFill.fillAmount = (float)current / bossMax;
            if (bossPanel) bossPanel.SetActive(true);
        }

        // Hides the boss bar.
        public void HideBoss()
        {
            if (bossPanel) bossPanel.SetActive(false);
        }

        // Shows the "Press E" prompt with a message.
        public void ShowInteraction(string action)
        {
            if (interactionText) interactionText.text = action;
            if (interactionPanel) interactionPanel.SetActive(!string.IsNullOrWhiteSpace(action));
        }

        // Hides the "Press E" prompt.
        public void HideInteraction()
        {
            if (interactionPanel) interactionPanel.SetActive(false);
        }
    }
}
