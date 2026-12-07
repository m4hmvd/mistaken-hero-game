using UnityEngine;
using UnityEngine.UI;

namespace EinabMan.UI
{
    [DisallowMultipleComponent]
    // The health bar above an enemy: shows the name briefly, flashes the lost part on each hit, and fades out on defeat.
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        // How long the name, the hit flash and the fade last.
        private const float NameDuration = 1.35f;
        private const float FlashDuration = 0.2f;
        private const float FadeDuration = 0.35f;

        // The bar's parts (set in the Inspector).
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image flashMask;
        [SerializeField] private CanvasGroup flashGroup;
        [SerializeField] private GameObject namePlate;

        // Timers the bar keeps track of.
        private bool hasShownName;
        private float nameUntil;
        private float flashUntil;
        private float fadeUntil;

        // When shown: fully visible.
        private void OnEnable()
        {
            if (canvasGroup) canvasGroup.alpha = 1f;
        }

        // When hidden: reset the name and flash.
        private void OnDisable()
        {
            if (namePlate) namePlate.SetActive(false);
            if (flashGroup) flashGroup.alpha = 0f;
            flashUntil = 0f;
            fadeUntil = 0f;
        }

        // Sets how full the bar is. On a hit, the lost part flashes white for a moment.
        public void SetHealth(float fraction, bool showHit)
        {
            if (!healthFill) return;

            if (showHit && isActiveAndEnabled && flashMask && flashGroup && fraction < healthFill.fillAmount)
            {
                flashMask.fillAmount = Mathf.Max(healthFill.fillAmount,
                    flashUntil > Time.time ? flashMask.fillAmount : 0f);
                flashGroup.alpha = 1f;
                flashUntil = Time.time + FlashDuration;
            }

            healthFill.fillAmount = fraction;
        }

        // Gives any enemy the shared street-thug health bar (stored in Resources/UI so code can load it).
        // The bar floats "height" units above the enemy's feet. Returns null if it could not be loaded.
        public static EnemyHealthBar AddTo(Transform enemy, float height = 2.05f)
        {
            var prefab = Resources.Load<EnemyHealthBar>("UI/Street Enemy Health Bar");
            if (!enemy || !prefab) return null;

            EnemyHealthBar bar = Instantiate(prefab, enemy);
            bar.name = prefab.name;
            bar.transform.localPosition = new Vector3(0f, height, 0f);
            return bar;
        }

        // Starts fading the bar out.
        public void FadeOut()
        {
            fadeUntil = Time.time + FadeDuration;
        }

        // Every frame: show the name once, fade the hit flash, and fade the bar out when asked.
        private void Update()
        {
            if (namePlate && !hasShownName)
            {
                namePlate.SetActive(true);
                nameUntil = Time.time + NameDuration;
                hasShownName = true;
            }

            if (namePlate && namePlate.activeSelf && Time.time >= nameUntil)
                namePlate.SetActive(false);

            if (flashGroup && flashUntil > 0f)
            {
                flashGroup.alpha = Mathf.Clamp01((flashUntil - Time.time) / FlashDuration);
                if (Time.time >= flashUntil) flashUntil = 0f;
            }

            if (fadeUntil <= 0f) return;
            if (canvasGroup) canvasGroup.alpha = Mathf.Clamp01((fadeUntil - Time.time) / FadeDuration);
            if (Time.time >= fadeUntil) gameObject.SetActive(false);
        }
    }
}
