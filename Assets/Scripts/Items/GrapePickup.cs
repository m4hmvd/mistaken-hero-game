using System;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class GrapePickup : MonoBehaviour
    {
        public float bobHeight = 0.16f;
        public float bobSpeed = 2.5f;

        public event Action Collected;

        private Vector3 startPosition;
        private float phase;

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
            if (!other.CompareTag("Player")) return;

            Collected?.Invoke();
            Destroy(gameObject);
        }
    }
}
