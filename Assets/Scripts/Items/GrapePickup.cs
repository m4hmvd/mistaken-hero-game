using System;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;
using UnityEngine.Events;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class GrapePickup : MonoBehaviour
    {
        private enum Reward { OptionalCollectible, AirDashRecharge, ExtraLife, StoryItem }

        public float bobHeight = 0.16f;
        public float bobSpeed = 2.5f;
        [SerializeField, Min(0)] private int healthRestore;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private Reward reward;
        [SerializeField] private string inventoryName;
        [SerializeField, TextArea] private string inventoryDescription;
        [SerializeField] private Sprite inventoryPreview;
        [SerializeField] private UnityEvent onCollected;

        public bool IsOptionalCollectible => healthRestore == 0 && reward == Reward.OptionalCollectible;

        public event Action Collected;

        private Vector3 startPosition;
        private float phase;
        private bool collected;

        private void Start()
        {
            startPosition = transform.localPosition;
            phase = transform.position.x;
        }

        private void Update()
        {
            Vector3 position = startPosition;
            position.y += Mathf.Sin((Time.time + phase) * bobSpeed) * bobHeight;
            transform.localPosition = position;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCollect(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (healthRestore == 0 && (reward == Reward.AirDashRecharge || reward == Reward.ExtraLife))
                TryCollect(other);
        }

        private void TryCollect(Collider2D other)
        {
            if (!isActiveAndEnabled || collected || !other.CompareTag("Player")) return;

            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (!player || player.IsKnockedOut) return;
            if (!ApplyReward(other, player)) return;

            collected = true;
            StoreInInventory(player);
            if (pickupSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(pickupSound);
            Collected?.Invoke();
            onCollected?.Invoke();
            Destroy(gameObject);
        }

        private void StoreInInventory(PlayerHealth player)
        {
            Sprite icon = TryGetComponent(out SpriteRenderer renderer) ? renderer.sprite : null;
            if (healthRestore > 0)
            {
                if (!player.TryHeal(healthRestore))
                    PlayerInventory.StoreHealingFruit(healthRestore, icon);
            }
            else if (reward == Reward.OptionalCollectible)
                PlayerInventory.CollectBunch(icon);
            else if (reward == Reward.StoryItem)
                PlayerInventory.CollectStoryItem(string.IsNullOrWhiteSpace(inventoryName)
                    ? gameObject.name.Replace(" Pickup", "").Replace("(Clone)", "")
                    : inventoryName, icon, inventoryPreview, inventoryDescription);
            else if (reward == Reward.AirDashRecharge)
                PlayerInventory.RecordInstantPickup("Air dash refills", "Recharges Air Dash on pickup. The count shows how many you have used.", icon);
            else if (reward == Reward.ExtraLife)
                PlayerInventory.RecordInstantPickup("Spare hearts", "Restores a life on pickup. The count shows how many you have used.", icon);
        }

        private bool ApplyReward(Collider2D collector, PlayerHealth player)
        {
            if (healthRestore > 0) return true;

            switch (reward)
            {
                case Reward.AirDashRecharge:
                    PlayerAbilities abilities = collector.GetComponentInParent<PlayerAbilities>();
                    return abilities && abilities.TryRechargeAirDash();
                case Reward.ExtraLife:
                    return player && player.TryRestoreLife();
                default:
                    return true;
            }
        }
    }
}
