using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // The friendly market cat: bobs gently, looks at the player, and meows when E is pressed nearby.
    public sealed class MarketCat : MonoBehaviour
    {
        // Settings you can change in the Inspector.
        public float interactRange = 1.85f;
        public AudioClip meowClip;
        public string message = "meow";
        public Color barkColor = new Color(1f, 0.84f, 0.58f);
        public float bobHeight = 0.035f;
        public float bobSpeed = 2.1f;

        // What the cat keeps track of.
        private Transform player;
        private PlayerHealth playerHealth;
        private DialogueManager dialogue;
        private EinabHud hud;
        private AudioSource audioSource;
        private SpriteRenderer sprite;
        private Vector3 home;
        private bool inRange;
        private bool hasMeowed;

        // True once the player has made the cat meow.
        public bool HasMeowed => hasMeowed;

        // Before start: find or add a speaker and remember where the cat sits.
        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();
            if (!audioSource)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.volume = 0.85f;
            }
            home = transform.localPosition;
        }

        // At start: find the player, the dialogue system and the HUD.
        private void Start()
        {
            FindPlayer();
            dialogue = FindObjectOfType<DialogueManager>();
            hud = FindObjectOfType<EinabHud>();
            if (!hud) hud = FindObjectOfType<EinabHud>(true);
        }

        // Every frame: bob up and down, show the "Meow" prompt when close, face the player, and meow on E.
        private void Update()
        {
            if (!player) FindPlayer();
            if (!player) return;
            if (!playerHealth) playerHealth = player.GetComponent<PlayerHealth>();

            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.localPosition = home + Vector3.up * bob;

            bool near = !playerHealth || !playerHealth.IsKnockedOut;
            if (near)
                near = Vector2.Distance(transform.position, player.position) <= interactRange;

            if (near != inRange)
            {
                inRange = near;
                if (hud)
                {
                    if (near) hud.ShowInteraction("Meow");
                    else hud.HideInteraction();
                }
            }

            if (sprite && Mathf.Abs(player.position.x - transform.position.x) > 0.01f)
                sprite.flipX = player.position.x < transform.position.x;

            if (inRange && Input.GetKeyDown(KeyCode.E))
                Meow();
        }

        // Plays the meow sound and shows a small speech bubble.
        public void Meow()
        {
            if (audioSource && meowClip) audioSource.PlayOneShot(meowClip);
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
            if (dialogue) dialogue.ShowBark(transform, message, barkColor, 1.6f, compact: true);
            if (hud)
                hud.ShowInteraction("Meow again");
            hasMeowed = true;
        }

        // Finds the player in the scene.
        private void FindPlayer()
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
        }

        // Hide the prompt when the cat is switched off.
        private void OnDisable()
        {
            if (hud) hud.HideInteraction();
        }
    }
}
