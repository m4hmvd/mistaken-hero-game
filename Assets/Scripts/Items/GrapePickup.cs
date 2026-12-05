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
            if (healthRestore > 0 || reward == Reward.AirDashRecharge || reward == Reward.ExtraLife)
                TryCollect(other);
        }

        private void TryCollect(Collider2D other)
        {
            if (!isActiveAndEnabled || collected || !other.CompareTag("Player")) return;

            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player && player.IsKnockedOut) return;
            if (!ApplyReward(other, player)) return;

            collected = true;
            if (pickupSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(pickupSound);
            Collected?.Invoke();
            onCollected?.Invoke();
            Destroy(gameObject);
        }

        private bool ApplyReward(Collider2D collector, PlayerHealth player)
        {
            if (healthRestore > 0) return player && player.TryHeal(healthRestore);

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
