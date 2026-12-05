using UnityEngine;

namespace EinabMan.UI
{
    [DisallowMultipleComponent]
    public sealed class MiniBossHealthBar : MonoBehaviour
    {
        public EnemyHealth health;
        public SpriteRenderer track;
        public SpriteRenderer fill;
        public float width = 1.44f;

        private void Start()
        {
            if (health)
            {
                health.Damaged += HandleDamaged;
                health.Died += HandleDied;
            }
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (health)
            {
                health.Damaged -= HandleDamaged;
                health.Died -= HandleDied;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
            UpdateFill();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void HandleDamaged(EnemyHealth enemy)
        {
            UpdateFill();
        }

        private void HandleDied(EnemyHealth enemy)
        {
            Hide();
        }

        private void UpdateFill()
        {
            if (!health || !fill) return;
            float fraction = Mathf.Clamp01((float)health.CurrentHealth / Mathf.Max(1, health.maxHealth));
            fill.transform.localScale = new Vector3(fraction, 1f, 1f);
            fill.transform.localPosition = new Vector3(-width * (1f - fraction) * 0.5f, 0f, 0f);
        }
    }
}
