using System.Collections;
using UnityEngine;

namespace EinabMan.Level04
{
    // Visual feedback only. The calling gameplay component owns interaction state.
    internal static class WarehouseFeedback
    {
        public static IEnumerator MoveLever(SpriteRenderer renderer, Sprite turning, Sprite destination)
        {
            if (!renderer || !destination) yield break;
            if (turning)
            {
                renderer.sprite = turning;
                yield return new WaitForSeconds(0.1f);
            }
            if (renderer) renderer.sprite = destination;
        }

        public static IEnumerator Pulse(SpriteRenderer renderer)
        {
            Color original = renderer.color;
            for (int i = 0; i < 2; i++)
            {
                if (!renderer) yield break;
                renderer.color = new Color(1f, 0.82f, 0.45f, original.a);
                yield return new WaitForSeconds(0.09f);
                if (!renderer) yield break;
                renderer.color = original;
                yield return new WaitForSeconds(0.09f);
            }
        }
    }
}
