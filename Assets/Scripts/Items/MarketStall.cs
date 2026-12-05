using System;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class MarketStall : MonoBehaviour
    {
        public string stallName = "Market stall";
        public EnemyHealth guard;
        public Transform vendor;
        public Gate shutter;
        public GameObject rescuedEffect;
        public string rescueBark = "Thank you!";

        public event Action<MarketStall> Rescued;

        public bool IsRescued { get; private set; }

        private void Start()
        {
            if (guard) guard.Died += HandleGuardDied;
        }

        private void OnDestroy()
        {
            if (guard) guard.Died -= HandleGuardDied;
        }

        private void HandleGuardDied(EnemyHealth enemy)
        {
            if (IsRescued) return;
            IsRescued = true;

            if (shutter) shutter.Open();
            if (rescuedEffect) rescuedEffect.SetActive(true);
            Rescued?.Invoke(this);
        }
    }
}
