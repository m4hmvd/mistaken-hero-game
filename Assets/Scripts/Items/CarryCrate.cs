using EinabMan.UI;
using System;
using EinabMan.Core;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class CarryCrate : MonoBehaviour
    {
        public Transform player;
        public PlayerController controller;
        public PlayerAbilities abilities;
        public SpriteRenderer spriteRenderer;
        public BoxCollider2D body;
        public GameObject prompt;
        public GameObject placementMarker;
        public Transform placementTarget;
        public EinabHud hud;
        public string pickupPrompt = "E  -  CARRY CRATE";
        public float pickupRange = 1.6f;
        public float placementMinX = 15.31f;
        public float placementMaxX = 16.88f;
        public bool canPickUp;
        public AudioClip pickupClip;
        public AudioClip placeClip;

        public event Action Placed;

        private bool carried;
        private bool placed;
        private bool showingPrompt;
        private float markerPulse;

        public bool IsCarried => carried;
        public bool IsPlaced => placed;

        private void Awake()
        {
            if (!player)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found) player = found.transform;
            }
            if (player)
            {
                if (!controller) controller = player.GetComponent<PlayerController>();
                if (!abilities) abilities = player.GetComponent<PlayerAbilities>();
            }
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
            if (!body) body = GetComponent<BoxCollider2D>();
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (!hud) hud = FindObjectOfType<EinabHud>(true);
            if (!placementMarker) CreateMarker();
            if (placementMarker) placementMarker.SetActive(false);
            if (prompt) prompt.SetActive(false);
        }

        private void CreateMarker()
        {
            placementMarker = new GameObject("Crate Placement Marker");
            placementMarker.transform.SetParent(null, false);
            if (placementTarget)
            {
                placementMarker.transform.position = placementTarget.position + Vector3.up * 0.02f;
                placementMarker.transform.localScale = new Vector3(1.2f, 0.08f, 1f);
            }
            else
            {
                placementMarker.transform.position = new Vector3((placementMinX + placementMaxX) * 0.5f, 0.02f, 0f);
                placementMarker.transform.localScale = new Vector3(placementMaxX - placementMinX, 0.08f, 1f);
            }

            SpriteRenderer renderer = placementMarker.AddComponent<SpriteRenderer>();
            renderer.sprite = CombatJuice.SquareSprite();
            renderer.color = new Color(1f, 0.78f, 0.22f, 0.35f);
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 31;
        }

        private bool IsInPlacementZone()
        {
            if (!player) return false;
            if (placementTarget)
                return Vector2.Distance(player.position, placementTarget.position) <= 1.45f;
            return player.position.x >= placementMinX && player.position.x <= placementMaxX;
        }

        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (!player || placed) return;

            if (!carried)
            {
                bool near = Vector2.Distance(transform.position, player.position) <= pickupRange;
                if (hud)
                {
                    if (canPickUp && near)
                    {
                        hud.ShowInteraction(pickupPrompt);
                        showingPrompt = true;
                    }
                    else if (showingPrompt)
                    {
                        hud.HideInteraction();
                        showingPrompt = false;
                    }
                }
                if (prompt) prompt.SetActive(canPickUp && near);
                if (canPickUp && near && Input.GetKeyDown(KeyCode.E))
                    PickUp();
                return;
            }

            Vector3 follow = player.position + new Vector3(0f, 0.75f, 0f);
            transform.position = follow;
            if (prompt) prompt.SetActive(false);

            bool inZone = IsInPlacementZone();
            if (hud)
            {
                hud.ShowInteraction(inZone ? "E  -  PLACE CRATE" : "E  -  DROP CRATE");
                showingPrompt = true;
            }
            if (placementMarker)
            {
                placementMarker.SetActive(inZone);
                if (inZone)
                {
                    markerPulse += Time.deltaTime * 5f;
                    Color color = placementMarker.GetComponent<SpriteRenderer>().color;
                    color.a = 0.22f + Mathf.PingPong(markerPulse, 0.25f);
                    placementMarker.GetComponent<SpriteRenderer>().color = color;
                }
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (inZone) Place();
                else Drop();
            }
        }

        private void PickUp()
        {
            carried = true;
            placed = false;
            if (body) body.enabled = false;
            if (prompt) prompt.SetActive(false);
            if (hud) hud.HideInteraction();
            showingPrompt = false;
            if (controller) controller.blockJump = true;
            if (abilities) abilities.blockPunch = true;
            if (pickupClip && AudioManager.Instance) AudioManager.Instance.PlaySFX(pickupClip);
        }

        private void Place()
        {
            carried = false;
            placed = true;
            if (placementTarget)
            {
                transform.position = placementTarget.position;
            }
            else
            {
                float x = placementMinX + 0.4f;
                float bottom = spriteRenderer ? -spriteRenderer.bounds.min.y : 0f;
                transform.position = new Vector3(x, bottom, 0f);
            }
            if (body) body.enabled = true;
            if (placementMarker) placementMarker.SetActive(false);
            if (hud) hud.HideInteraction();
            showingPrompt = false;
            if (controller) controller.blockJump = false;
            if (abilities) abilities.blockPunch = false;
            if (placeClip && AudioManager.Instance) AudioManager.Instance.PlaySFX(placeClip);
            Placed?.Invoke();
        }

        private void Drop()
        {
            carried = false;
            float bottom = spriteRenderer ? -spriteRenderer.bounds.min.y : 0f;
            float side = transform.position.x >= player.position.x ? 0.7f : -0.7f;
            transform.position = new Vector3(player.position.x + side, bottom, 0f);
            if (body) body.enabled = true;
            if (placementMarker) placementMarker.SetActive(false);
            if (hud) hud.HideInteraction();
            showingPrompt = false;
            if (controller) controller.blockJump = false;
            if (abilities) abilities.blockPunch = false;
        }

        private void OnDisable()
        {
            if (hud && showingPrompt) hud.HideInteraction();
            showingPrompt = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.7f);
            Gizmos.DrawLine(new Vector3(placementMinX, 0f, 0f), new Vector3(placementMaxX, 0f, 0f));
        }
    }
}
