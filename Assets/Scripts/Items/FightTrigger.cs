using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class FightTrigger : MonoBehaviour
    {
        public GuardLogic[] guards = new GuardLogic[0];
        public EnemyHealth[] guardHealth = new EnemyHealth[0];
        public BasketThrower[] throwers = new BasketThrower[0];
        public EinabHud hud;
        public string fightObjective = "Clear the rooftop";
        public string clearObjective = "Bounce up to the cat";
        public bool dormantUntilTriggered = true;

        private bool started;
        private int remaining;

        private void Awake()
        {
            Collider2D trigger = GetComponent<Collider2D>();
            if (trigger) trigger.isTrigger = true;

            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (!hud) hud = FindObjectOfType<EinabHud>(true);

            if (!dormantUntilTriggered) return;
            foreach (GuardLogic guard in guards)
                if (guard) guard.isActive = false;
            foreach (EnemyHealth health in guardHealth)
                if (health) health.IsInvulnerable = true;
            foreach (BasketThrower thrower in throwers)
                if (thrower) thrower.active = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (started || !other.CompareTag("Player")) return;
            started = true;

            if (hud) hud.SetObjective(fightObjective);

            remaining = 0;
            foreach (GuardLogic guard in guards)
                if (guard) guard.isActive = true;
            foreach (BasketThrower thrower in throwers)
                if (thrower) thrower.active = true;

            foreach (EnemyHealth health in guardHealth)
            {
                if (!health) continue;
                health.IsInvulnerable = false;
                health.Died += HandleGuardDied;
                remaining++;
            }
        }

        private void HandleGuardDied(EnemyHealth enemy)
        {
            remaining--;
            if (remaining <= 0)
            {
                foreach (BasketThrower thrower in throwers)
                    if (thrower) thrower.active = false;
                if (hud) hud.SetObjective(clearObjective);
            }
        }

        private void OnDestroy()
        {
            foreach (EnemyHealth health in guardHealth)
                if (health) health.Died -= HandleGuardDied;
        }
    }
}
