using System;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;
using UnityEngine.Events;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // A floating pickup (jujubes, hearts, air-dash refills, story items). Touching it gives its reward and adds it to the bag.
    public sealed class GrapePickup : MonoBehaviour
    {
        // The kinds of reward a pickup can give.
        private enum Reward { OptionalCollectible, AirDashRecharge, ExtraLife, StoryItem }

        // Settings you can change in the Inspector.
        public float bobHeight = 0.16f;
        public float bobSpeed = 2.5f;
        [SerializeField, Min(0)] private int healthRestore;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private Reward reward;
        [SerializeField] private string inventoryName;
        [SerializeField, TextArea] private string inventoryDescription;
        [SerializeField] private Sprite inventoryPreview;
        [SerializeField] private UnityEvent onCollected;

        // True for pure collectibles (no healing and no special reward).
        public bool IsOptionalCollectible => healthRestore == 0 && reward == Reward.OptionalCollectible;

        // Event other scripts can listen to: this pickup was collected.
        public event Action Collected;

        // What the pickup keeps track of.
        private Vector3 startPosition;
        private float phase;
        private bool collected;

        // At start: remember the starting spot (each pickup bobs a little differently).
        private void Start()
        {
            startPosition = transform.localPosition;
            phase = transform.position.x;
        }

        // Every frame: bob gently up and down.
        private void Update()
        {
            Vector3 position = startPosition;
            position.y += Mathf.Sin((Time.time + phase) * bobSpeed) * bobHeight;
            transform.localPosition = position;
        }

        // Player touched it: try to collect.
        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCollect(other);
        }

        // Refills and hearts are re-checked while the player stands on them (they only work when needed).
        private void OnTriggerStay2D(Collider2D other)
        {
            if (healthRestore == 0 && (reward == Reward.AirDashRecharge || reward == Reward.ExtraLife))
                TryCollect(other);
        }

        // Collects the pickup if the reward can be used: store it, play the sound, tell listeners, then remove it.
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

        // Puts the right thing in the bag. Healing fruit heals now, or is saved for later if hearts are full.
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
                PlayerInventory.RecordInstantPickup("Spare hearts", "Restores 1 HP on pickup. The count shows how many you have used.", icon);
        }

        // Gives special rewards. Returns false when they are not needed yet (so the pickup stays).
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
