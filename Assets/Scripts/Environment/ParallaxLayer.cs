using UnityEngine;

namespace EinabMan.Environment
{
    // Infinite horizontal parallax: tiles the sprite and re-centres it on the camera every frame.
    // Runs after default LateUpdate so it follows a camera-follow script without jitter.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        // Settings you can change in the Inspector.
        [SerializeField] private Camera cam;
        [Tooltip("0 = moves with the world (foreground), 1 = locked to the camera (far sky).")]
        [SerializeField, Range(0f, 1f)] private float parallaxX = 0.5f;
        [SerializeField, Range(0f, 1f)] private float parallaxY = 1f;
        [Tooltip("Constant drift in units per second, e.g. clouds. Negative scrolls left.")]
        [SerializeField] private float autoScrollSpeed;

        // Remembered starting positions and sizes.
        private Vector3 startPos, camStart;
        private float tileWidth, centreOffset, drift;

        // At start: measure the picture and stretch it into enough repeated copies to fill the screen.
        private void Awake()
        {
            if (cam == null) cam = Camera.main;
            var sr = GetComponent<SpriteRenderer>();
            if (cam == null || sr.sprite == null)
            {
                Debug.LogWarning($"{name}: ParallaxLayer needs a camera and a sprite.", this);
                enabled = false;
                return;
            }

            Vector2 spriteSize = sr.sprite.bounds.size;
            float height = sr.drawMode == SpriteDrawMode.Tiled ? sr.size.y : spriteSize.y;
            tileWidth = spriteSize.x * Mathf.Abs(transform.lossyScale.x);

            // Enough copies to cover the view plus one spare on each side (and one for wider windows).
            float viewWidth = cam.orthographicSize * 2f * cam.aspect;
            int tiles = Mathf.CeilToInt(viewWidth / tileWidth) + 3;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(spriteSize.x * tiles, height);

            startPos = transform.position;
            camStart = cam.transform.position;
            centreOffset = sr.bounds.center.x - transform.position.x;
        }

        // Every frame: move the layer a fraction of the camera's movement, then keep it centred on the camera.
        private void LateUpdate()
        {
            Vector3 camPos = cam.transform.position;
            drift += autoScrollSpeed * Time.deltaTime;

            float x = startPos.x + (camPos.x - camStart.x) * parallaxX + drift;
            float y = startPos.y + (camPos.y - camStart.y) * parallaxY;
            x = Wrap(x + centreOffset, camPos.x, tileWidth) - centreOffset;

            transform.position = new Vector3(x, y, startPos.z);
        }

        // Shifts a layer centre by whole tiles so it sits within half a tile of the camera.
        public static float Wrap(float layerCentre, float cameraX, float tileWidth) =>
            layerCentre + Mathf.Round((cameraX - layerCentre) / tileWidth) * tileWidth;
    }
}
