using System;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class GrapePickup : MonoBehaviour
    {
        public float bobHeight = 0.16f;
        public float bobSpeed = 2.5f;
        [SerializeField, Min(0)] private int healthRestore;
        [SerializeField] private AudioClip pickupSound;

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
            if (healthRestore > 0) TryCollect(other);
        }

        private void TryCollect(Collider2D other)
        {
            if (collected || !other.CompareTag("Player")) return;
            if (healthRestore > 0 &&
                (!other.TryGetComponent(out PlayerHealth player) || !player.TryHeal(healthRestore))) return;

            collected = true;
            if (pickupSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(pickupSound);
            Collected?.Invoke();
            Destroy(gameObject);
        }
    }
}
