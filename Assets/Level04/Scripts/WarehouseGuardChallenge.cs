using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    public sealed class WarehouseGuardChallenge : MonoBehaviour
    {
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth runner;
        [SerializeField] private EnemyHealth lookout;
        [SerializeField] private Tilemap floor;
        [SerializeField] private Transform bridgeControl;
        [SerializeField] private Transform cargoControl;
        [SerializeField] private Transform cargo;
        [SerializeField] private GameObject cargoSupport;
        [SerializeField] private TextMesh bridgeLabel;
        [SerializeField] private TextMesh cargoLabel;
        [SerializeField] private Sprite onSprite;
        [SerializeField] private AudioClip warning;
        [SerializeField] private AudioClip machinery;
        [SerializeField] private AudioClip success;

        private readonly Vector3Int[] bridgeCells = {
            new Vector3Int(-6,-4,0), new Vector3Int(-5,-4,0), new Vector3Int(-4,-4,0)
        };
        private TileBase[] bridgeTiles;
        private Vector3 runnerHome, cargoHome;
        private bool bridgeOpen, busy, revealed, cargoBusy;
        private float resetAt, nextRush;
        private Rigidbody2D playerBody;
        private Collider2D playerCollider;
        private Coroutine secondAttack;
        public bool IsComplete => runner.isDead && lookout.isDead;

        private void Start()
        {
            runnerHome = runner.transform.position;
            cargoHome = cargo.position;
            playerBody = player.GetComponent<Rigidbody2D>();
            playerCollider = player.GetComponent<Collider2D>();
            bridgeTiles = new TileBase[bridgeCells.Length];
            for (int i = 0; i < bridgeCells.Length; i++)
                bridgeTiles[i] = floor.GetTile(bridgeCells[i]);

            foreach (var guard in new[] { runner, lookout })
            {
                guard.IsInvulnerable = true;
                foreach (var col in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(guard.GetComponent<Collider2D>(), col);
            }
            cargoControl.gameObject.SetActive(false);
            cargoLabel.text = "CONTROL LOCKED";
        }

        public void Tick(bool interact)
        {
            if (!runner.isDead)
            {
                hud.SetObjective("Bait the charging guard - use the bridge");
                bool near = Near(bridgeControl, 2f);
                if (near)
                {
                    hud.ShowInteraction("E - Retract bridge");
                    if (interact && !bridgeOpen)
                    {
                        SetBridge(true);
                        resetAt = Time.time + 2.2f;
                        Play(machinery);
                    }
                }
                else hud.HideInteraction();

                if (bridgeOpen && Time.time >= resetAt) SetBridge(false);
                if (!busy && Time.time >= nextRush &&
                    player.transform.position.x > 39f && player.transform.position.x < 45f)
                    StartCoroutine(Rush());
                return;
            }

            if (!lookout.isDead)
            {
                if (player.transform.position.x < 48.1f)
                {
                    hud.SetObjective("Collect the cell and jump across the gap");
                    hud.HideInteraction();
                    return;
                }
                if (!revealed)
                {
                    hud.SetObjective("Dodge the lookout's attack to reveal control");
                    hud.HideInteraction();
                    if (secondAttack == null && Time.time >= nextRush &&
                        Mathf.Abs(player.transform.position.x - lookout.transform.position.x) < 3.5f)
                        secondAttack = StartCoroutine(LookoutAttack());
                }
                else
                {
                    hud.SetObjective("Use the cargo control to stun the lookout");
                    if (Near(cargoControl, 2f) && !cargoBusy)
                    {
                        hud.ShowInteraction("E - Release cargo");
                        if (interact) StartCoroutine(CargoDrop());
                    }
                    else hud.HideInteraction();
                }
            }
        }

        private void Update()
        {
            // The pit is a cartoon platforming obstacle, not a life-consuming dead end.
            if (!player.IsKnockedOut && player.transform.position.y < -43.4f &&
                player.transform.position.x > 39f && player.transform.position.x < 55f)
            {
                Vector2 safe = new Vector2(43.6f, -41.61f);
                playerBody.position = safe;
                player.transform.position = safe;
                playerBody.velocity = Vector2.zero;
                Physics2D.SyncTransforms();
            }
        }

        private IEnumerator Rush()
        {
            busy = true;
            var visual = runner.GetComponent<SpriteRenderer>();
            visual.flipX = true;
            visual.color = new Color(1f, .65f, .35f);
            bridgeLabel.text = "GET READY";
            Play(warning);
            yield return new WaitForSeconds(.65f);
            visual.color = Color.white;
            bridgeLabel.text = "RETRACT [E]";
            runner.GetComponent<Animator>().Play("Attack", 0, 0f);
            bool tagged = false;
            while (runner.transform.position.x > 42.2f)
            {
                runner.transform.position += Vector3.left * (5.5f * Time.deltaTime);
                float x = runner.transform.position.x;
                if (bridgeOpen && x > 45.3f && x < 47.9f)
                {
                    runner.IsInvulnerable = false;
                    runner.TakeDamage(runner.maxHealth);
                    runner.GetComponent<Collider2D>().enabled = false;
                    bridgeLabel.text = "JUMP ACROSS";
                    resetAt = float.PositiveInfinity;
                    Play(success);
                    Vector3 start = runner.transform.position;
                    for (float t = 0; t < .3f; t += Time.deltaTime)
                    {
                        runner.transform.position = start + Vector3.down * (t * 7f);
                        yield return null;
                    }
                    runner.gameObject.SetActive(false);
                    busy = false;
                    yield break;
                }
                if (!tagged && playerCollider.bounds.SqrDistance(runner.transform.position + Vector3.up) < .35f)
                {
                    tagged = true;
                    player.TakeDamage(1);
                }
                yield return null;
            }
            yield return new WaitForSeconds(.55f);
            runner.transform.position = runnerHome;
            runner.GetComponent<Animator>().Play("Idle", 0, 0f);
            bridgeLabel.text = "BRIDGE [E]";
            nextRush = Time.time + 1.25f;
            busy = false;
        }

        private IEnumerator LookoutAttack()
        {
            var visual = lookout.GetComponent<SpriteRenderer>();
            var anim = lookout.GetComponent<Animator>();
            visual.color = new Color(1f,.65f,.35f);
            visual.flipX = player.transform.position.x < lookout.transform.position.x;
            Play(warning);
            anim.Play("Attack", 0, 0f);
            yield return new WaitForSeconds(.9f);
            visual.color = Color.white;
            bool dodged = player.transform.position.y > lookout.transform.position.y + .75f ||
                          Mathf.Abs(player.transform.position.x - lookout.transform.position.x) > 2.2f;
            if (dodged)
            {
                revealed = true;
                cargoControl.gameObject.SetActive(true);
                cargoLabel.text = "CARGO [E]";
                Play(success);
            }
            else player.TakeDamage(1);
            anim.Play("Idle", 0, 0f);
            nextRush = Time.time + 1.2f;
            secondAttack = null;
        }

        private IEnumerator CargoDrop()
        {
            cargoBusy = true;
            if (cargoSupport) cargoSupport.SetActive(false);
            cargoLabel.text = "RELEASED";
            Play(machinery);
            Vector3 end = cargoHome + Vector3.down * 2.5f;
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                cargo.position = Vector3.Lerp(cargoHome, end, t / .45f);
                yield return null;
            }
            // Arcade-style stun and defeat, using the existing knockout animation.
            lookout.IsInvulnerable = false;
            lookout.TakeDamage(lookout.maxHealth);
            lookout.GetComponent<Collider2D>().enabled = false;
            cargo.position = cargoHome;
            cargo.gameObject.SetActive(false);
            cargoControl.GetComponent<SpriteRenderer>().sprite = onSprite;
            cargoLabel.text = "ONLINE";
            Play(success);
        }

        private void SetBridge(bool open)
        {
            bridgeOpen = open;
            for (int i = 0; i < bridgeCells.Length; i++)
                floor.SetTile(bridgeCells[i], open ? null : bridgeTiles[i]);
            var tileCollider = floor.GetComponent<TilemapCollider2D>();
            if (tileCollider) tileCollider.ProcessTilemapChanges();
            Physics2D.SyncTransforms();
        }

        private bool Near(Transform target, float distance) =>
            Vector2.Distance(playerCollider.bounds.center, target.position) < distance;

        private static void Play(AudioClip clip)
        {
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(clip);
        }
    }
}
