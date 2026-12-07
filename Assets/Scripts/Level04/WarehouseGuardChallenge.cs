using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    // Level 4 guard challenge. Guard 1: dodge his shot so it hits the red button, which drops a crate on him. Guard 2: air punch the high button to open the catwalk.
    public sealed class WarehouseGuardChallenge : MonoBehaviour
    {
        // References, art and sounds (set in the Inspector), plus what the challenge keeps track of.
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth runner;
        [SerializeField] private EnemyHealth lookout;
        [SerializeField] private Transform firstButton;
        [SerializeField] private Transform firstCargo;
        [SerializeField] private GameObject firstSupport;
        [SerializeField] private Sprite buttonPressed;
        [SerializeField] private Sprite shotSprite;
        [SerializeField] private AudioClip shotSound;
        [SerializeField] private EnemyHealth secondButton;
        [SerializeField] private Transform secondDeck;
        [SerializeField] private Tilemap floor;
        [SerializeField] private PhysicsMaterial2D frictionlessMaterial;
        [SerializeField] private TileBase leftBankEdge;
        [SerializeField] private TileBase rightBankEdge;
        [SerializeField] private TextMesh firstLabel;
        [SerializeField] private TextMesh secondLabel;
        [SerializeField] private AudioClip warning;
        [SerializeField] private AudioClip machinery;
        [SerializeField] private AudioClip success;

        [SerializeField] private AudioClip buttonSound;
        [SerializeField] private AudioClip crateImpactSound;
        [SerializeField] private AudioClip hingeSound;
        [SerializeField] private AudioClip fallSound;
        private bool busy, secondSolved, secondGuardActive;
        private WarehouseEnemy secondGuardAttack;
        private BoxCollider2D deckCollider, buttonHitbox;
        private Rigidbody2D playerBody;
        private float nextRush;
        private Collider2D playerCollider;
        // True once both guards are beaten.
        public bool IsComplete => runner.isDead && lookout.isDead;

        // At start: find the player's parts and set up both guards and buttons.
        private void Start()
        {
            playerCollider = player.GetComponent<Collider2D>();
            playerBody = player.GetComponent<Rigidbody2D>();

            foreach (var guard in new[] { runner, lookout })
            {
                guard.IsInvulnerable = true;
                foreach (var col in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(guard.GetComponent<Collider2D>(), col);
            }
            secondGuardAttack = lookout.GetComponent<WarehouseEnemy>();
            secondButton.IsInvulnerable = true;
            // A child collider is visible to AirPunchProjectile.GetComponentInParent,
            // but not to basic or super punches, which use GetComponent on the hitbox.
            var hitbox = new GameObject("Air Punch Button Hitbox");
            hitbox.transform.SetParent(secondButton.transform, false);
            buttonHitbox = hitbox.AddComponent<BoxCollider2D>();
            buttonHitbox.offset = new Vector2(0f, .5f);
            buttonHitbox.size = new Vector2(.75f, .95f);
            foreach (var col in player.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(buttonHitbox, col);

            secondDeck.gameObject.layer = LayerMask.NameToLayer("Ground");
            deckCollider = secondDeck.gameObject.AddComponent<BoxCollider2D>();
            deckCollider.offset = new Vector2(2f, -.12f);
            deckCollider.size = new Vector2(4f, .24f);
            deckCollider.sharedMaterial = frictionlessMaterial;
            deckCollider.usedByEffector = true;
            var effector = secondDeck.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useSideFriction = false;
            effector.useSideBounce = false;

            // Five-cell opening, capped using the original warehouse floor-edge tiles.
            for (int x = 13; x <= 17; x++)
                floor.SetTile(new Vector3Int(x, -4, 0), null);
            floor.SetTile(new Vector3Int(12, -4, 0), leftBankEdge);
            floor.SetTile(new Vector3Int(18, -4, 0), rightBankEdge);
            floor.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
            floor.GetComponent<CompositeCollider2D>().GenerateGeometry();
            secondLabel.text = "L - AIR PUNCH";
            Physics2D.SyncTransforms();
        }

        // Called every frame by the level: run the first guard's shots, then the second button.
        public void Tick(bool interact)
        {
            if (!runner.isDead)
            {
                hud.SetObjective("Dodge the shot near the red button");
                hud.HideInteraction();
                if (!busy && Time.time >= nextRush && InFirstEncounter())
                    StartCoroutine(FirstShot());
                return;
            }

            if (!lookout.isDead)
            {
                hud.HideInteraction();
                secondButton.IsInvulnerable = false;
                if (!secondGuardActive && !secondSolved)
                {
                    secondGuardActive = true;
                    if (secondGuardAttack) secondGuardAttack.enabled = true;
                }
                hud.SetObjective(secondSolved ? "Catwalk opening" : "Jump and Air Punch the button [L]");
                if (secondButton.isDead && !secondSolved)
                    StartCoroutine(OpenSecondCatwalk());
            }
        }

        // Every frame: falling into the gap under the catwalk knocks the player out.
        private void Update()
        {
            if (GameMenus.BlocksGameplay || !playerBody || player.IsKnockedOut) return;
            int cellX = floor.WorldToCell(player.transform.position).x;
            if (cellX < 13 || cellX > 17 || player.transform.position.y >= -43.4f) return;

            player.Fall();
            Play(fallSound);
        }

        // An arcade projectile follows the visible lane; no physical weapon simulation.
        // True when the player stands between the red button and the first guard.
        private bool InFirstEncounter()
        {
            float x = player.transform.position.x;
            return !player.IsKnockedOut && x > firstButton.position.x + .5f &&
                x < runner.transform.position.x - .65f;
        }

        // The guard warns, then fires along the lane. If the shot reaches the button (player dodged), the crate drops; if it hits the player, try again.
        private IEnumerator FirstShot()
        {
            busy = true;
            var visual = runner.GetComponent<SpriteRenderer>();
            var anim = runner.GetComponent<Animator>();
            visual.flipX = true;
            visual.color = new Color(1f, .65f, .35f);
            firstLabel.text = "GET READY";
            anim.Play("Attack", 0, 0f);
            Play(warning);
            yield return new WaitForSeconds(.8f);
            visual.color = Color.white;
            if (player.IsKnockedOut)
            {
                anim.Play("Idle", 0, 0f);
                busy = false;
                yield break;
            }
            firstLabel.text = "DODGE!";
            Play(shotSound);
            var shot = new GameObject("FirstGuard Arcade Shot");
            var sprite = shot.AddComponent<SpriteRenderer>();
            sprite.sprite = shotSprite;
            sprite.sortingLayerName = "Player";
            sprite.sortingOrder = 2;
            Vector3 target = firstButton.GetComponent<SpriteRenderer>().bounds.center;
            Vector3 origin = new Vector3(runner.transform.position.x - .6f, target.y, target.z);
            shot.transform.position = origin;
            bool blocked = false;
            for (float t = 0; t < 1.15f; t += Time.deltaTime)
            {
                Vector3 prev = shot.transform.position;
                shot.transform.position = Vector3.Lerp(origin, target, Mathf.Clamp01(t / 1.15f));
                Bounds body = playerCollider.bounds;
                if (!player.IsKnockedOut && target.y >= body.min.y && target.y <= body.max.y &&
                    body.min.x <= prev.x && body.max.x >= shot.transform.position.x)
                {
                    player.TakeDamage(1);
                    blocked = true;
                    break;
                }
                yield return null;
            }
            Destroy(shot);
            anim.Play("Idle", 0, 0f);
            if (!blocked && !player.IsKnockedOut)
            {
                yield return FirstCargoDrop();
            }
            else
            {
                firstLabel.text = "TRY AGAIN";
                nextRush = Time.time + 1.25f;
            }
            busy = false;
        }

        // The button is pressed: the crate falls and knocks out the first guard, then breaks.
        private IEnumerator FirstCargoDrop()
        {
            firstButton.GetComponent<SpriteRenderer>().sprite = buttonPressed;
            firstLabel.text = "PRESSED";
            Play(buttonSound);
            if (firstSupport) firstSupport.SetActive(false);
            Play(machinery);
            Vector3 start = firstCargo.position;
            Vector3 end = start + Vector3.down * 2.5f;
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                firstCargo.position = Vector3.Lerp(start, end, t / .45f);
                yield return null;
            }
            firstCargo.position = end;
            Play(crateImpactSound);
            // Existing non-graphic arcade knockout state.
            runner.IsInvulnerable = false;
            runner.TakeDamage(runner.maxHealth);
            runner.GetComponent<Collider2D>().enabled = false;
            firstLabel.text = "ONLINE";
            Play(success);
            // Reuse the exact six-frame boss cargo effect, keeping the puzzle unchanged.
            var cargoVisual = firstCargo.GetComponent<SpriteRenderer>();
            var crane = FindObjectOfType<WarehouseCrane>();
            if (crane && cargoVisual)
            {
                int originalOrder = cargoVisual.sortingOrder;
                Sprite original = cargoVisual.sprite;
                cargoVisual.sortingOrder = 2;
                yield return crane.PlayCrateBreak(cargoVisual);
                firstCargo.gameObject.SetActive(false);
                cargoVisual.sprite = original;
                cargoVisual.sortingOrder = originalOrder;
            }
            else
            {
                yield return new WaitForSeconds(.2f);
                firstCargo.gameObject.SetActive(false);
            }
        }

        // Second button hit: the catwalk swings open.
        private IEnumerator OpenSecondCatwalk()
        {
            secondSolved = true;
            buttonHitbox.enabled = false;
            secondLabel.text = "OPENING";
            Play(buttonSound);
            Play(hingeSound);
            secondButton.GetComponent<SpriteRenderer>().sprite = buttonPressed;
            if (secondGuardAttack) secondGuardAttack.enabled = false;
            // Keep the rotating deck solid when open; no walking through the visible hinge.
            deckCollider.usedByEffector = false;
            yield return new WaitForSeconds(.1f);
            var guardCollider = lookout.GetComponent<Collider2D>();
            guardCollider.enabled = false;
            Vector3 start = lookout.transform.position;
            // Stylized platformer animation: rotate the sprite and slide the NPC out of view.
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                float progress = Mathf.Clamp01(t / .45f);
                secondDeck.localRotation = Quaternion.Euler(0f, 0f, -90f * progress);
                lookout.transform.position = start + Vector3.down * (progress * progress * 4.5f);
                yield return null;
            }
            secondDeck.localRotation = Quaternion.Euler(0f, 0f, -90f);
            lookout.IsInvulnerable = false;
            lookout.TakeDamage(lookout.maxHealth);
            lookout.gameObject.SetActive(false);
            secondLabel.text = "ONLINE";
            Play(success);
        }

        // Plays a sound effect.
        private static void Play(AudioClip clip)
        {
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(clip);
        }
    }
}
