using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float cameraSpeed = 5f;

    [SerializeField] private float minX = -100f;
    [SerializeField] private float maxX = 100f;
    [SerializeField] private float minY = -100f;
    [SerializeField] private float maxY = 100f;

    private float shakeTime;
    private float shakeDuration;
    private float shakeStrength;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector2 newPosition = Vector2.Lerp(transform.position, target.position, cameraSpeed * Time.deltaTime);

        float clampX = Mathf.Clamp(newPosition.x, minX, maxX);
        float clampY = Mathf.Clamp(newPosition.y, minY, maxY);

        Vector3 finalPosition = new Vector3(clampX, clampY, -10f);

        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            float strength = shakeStrength * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDuration));
            finalPosition += (Vector3)(Random.insideUnitCircle * strength);
        }

        transform.position = finalPosition;
    }

    public void Shake(float strength, float duration)
    {
        if (strength <= 0f || duration <= 0f) return;
        if (strength >= shakeStrength || shakeTime <= 0f)
        {
            shakeStrength = strength;
            shakeDuration = duration;
            shakeTime = duration;
        }
    }

    public void SetMaxX(float value)
    {
        maxX = value;
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        transform.position = new Vector3(
            Mathf.Clamp(target.position.x, minX, maxX),
            Mathf.Clamp(target.position.y, minY, maxY),
            -10f);
    }

    public void SetBounds(Vector2 minimum, Vector2 maximum)
    {
        minX = minimum.x;
        minY = minimum.y;
        maxX = maximum.x;
        maxY = maximum.y;
    }
}
