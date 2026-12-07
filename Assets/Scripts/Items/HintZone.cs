using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class HintZone : MonoBehaviour
    {
        public string message = "S  -  CROUCH";
        public EinabHud hud;

        private void Awake()
        {
            Collider2D trigger = GetComponent<Collider2D>();
            if (trigger) trigger.isTrigger = true;
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (!hud) hud = FindObjectOfType<EinabHud>(true);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (hud) hud.ShowInteraction(message);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (hud) hud.HideInteraction();
        }

        private void OnDisable()
        {
            if (hud) hud.HideInteraction();
        }
    }
}
