using UnityEngine;

namespace EinabMan.Level04
{
    // Visual-only sprite sequence. Never adds a collider or changes combat state.
    internal sealed class WarehouseSpriteEffect : MonoBehaviour
    {
        private SpriteRenderer visual;
        private Sprite[] frames;
        private float started, duration;

        public static WarehouseSpriteEffect Play(Sprite[] frames, Vector3 position,
            SpriteRenderer source, float duration, bool flipX, Transform parent = null)
        {
            if (frames == null || frames.Length == 0 || !source) return null;
            var go = new GameObject("Warehouse Magic FX");
            go.transform.position = position;
            if (parent) go.transform.SetParent(parent, true);
            var effect = go.AddComponent<WarehouseSpriteEffect>();
            effect.frames = frames;
            effect.duration = Mathf.Max(.01f, duration);
            effect.started = Time.time;
            effect.visual = go.AddComponent<SpriteRenderer>();
            effect.visual.sprite = frames[0];
            effect.visual.sortingLayerID = source.sortingLayerID;
            effect.visual.sortingOrder = source.sortingOrder + 3;
            effect.visual.flipX = flipX;
            return effect;
        }

        public void Stop()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Update()
        {
            float progress = (Time.time - started) / duration;
            if (progress >= 1f) { Stop(); return; }
            visual.sprite = frames[Mathf.Min((int)(progress * frames.Length), frames.Length - 1)];
        }
    }
}
