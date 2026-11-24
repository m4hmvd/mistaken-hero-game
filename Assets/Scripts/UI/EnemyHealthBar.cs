using UnityEngine;
using UnityEngine.UI;

namespace EinabMan.UI
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        private const float NameDuration = 1.35f;
        private const float FlashDuration = 0.2f;
        private const float FadeDuration = 0.35f;

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image flashMask;
        [SerializeField] private CanvasGroup flashGroup;
        [SerializeField] private GameObject namePlate;

        private bool hasShownName;
        private float nameUntil;
        private float flashUntil;
        private float fadeUntil;

        private void OnEnable()
        {
            if (canvasGroup) canvasGroup.alpha = 1f;
        }

        private void OnDisable()
        {
            if (namePlate) namePlate.SetActive(false);
            if (flashGroup) flashGroup.alpha = 0f;
            flashUntil = 0f;
            fadeUntil = 0f;
        }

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

        public void FadeOut()
        {
            fadeUntil = Time.time + FadeDuration;
        }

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
