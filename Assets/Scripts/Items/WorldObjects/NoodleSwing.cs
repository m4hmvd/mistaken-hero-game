using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    // A noodle hanging from the warehouse ceiling that swings back and forth. The player can grab its grip.
    public sealed class NoodleSwing : MonoBehaviour
    {
        // How long one swing takes, where in the swing it starts, how far it swings, and the grab point.
        [SerializeField] private float period = 2.6f;
        [SerializeField] private float phase;
        [SerializeField] private float angle = 48f;
        [SerializeField] private Transform grip;

        // Where the player's hand should go, and how much the noodle is tilted right now.
        public Vector2 Grip => grip.position;
        public float Tilt => Mathf.DeltaAngle(0f, transform.localEulerAngles.z);

        // Every physics step: swing using a smooth back-and-forth (sine) motion.
        private void FixedUpdate()
        {
            float swing = Mathf.Sin(Time.fixedTime * Mathf.PI * 2f / period + phase);
            transform.localRotation = Quaternion.Euler(0f, 0f, swing * angle);
        }

    }
}
