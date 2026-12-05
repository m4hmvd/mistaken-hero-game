using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class NoodleSwing : MonoBehaviour
    {
        [SerializeField] private float period = 2.6f;
        [SerializeField] private float phase;
        [SerializeField] private float angle = 48f;
        [SerializeField] private Transform grip;

        public Vector2 Grip => grip.position;
        public float Tilt => Mathf.DeltaAngle(0f, transform.localEulerAngles.z);

        private void FixedUpdate()
        {
            float swing = Mathf.Sin(Time.fixedTime * Mathf.PI * 2f / period + phase);
            transform.localRotation = Quaternion.Euler(0f, 0f, swing * angle);
        }

    }
}
