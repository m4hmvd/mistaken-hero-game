using UnityEngine;

// Makes the camera smoothly follow the player, stay inside level limits, and shake on big hits.
public class CameraFollow : MonoBehaviour
{
    // Who to follow, how smooth the movement is, and how far ahead of the player to look.
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.16f;
    [SerializeField] private float horizontalOffset = 0f;

    // The camera never moves past these edges of the level.
    [SerializeField] private float minX = -100f;
    [SerializeField] private float maxX = 100f;
    [SerializeField] private float minY = -100f;
    [SerializeField] private float maxY = 100f;

    // Internal values used for smoothing and shaking.
    private Vector2 followVelocity;
    private float shakeTime;
    private float shakeDuration;
    private float shakeStrength;

    // Every frame (after everything has moved): slide toward the player, clamp to the level edges, then add shake.
    private void LateUpdate()
    {
        if (target == null) return;

        Vector2 goal = new Vector2(
            Mathf.Clamp(target.position.x + horizontalOffset, minX, maxX),
            Mathf.Clamp(target.position.y, minY, maxY));

        Vector2 newPosition = Vector2.SmoothDamp(
            transform.position, goal, ref followVelocity, smoothTime,
            Mathf.Infinity, Time.deltaTime);

        Vector3 finalPosition = new Vector3(newPosition.x, newPosition.y, -10f);

        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            float strength = shakeStrength * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDuration));
            finalPosition += (Vector3)(Random.insideUnitCircle * strength);
        }

        transform.position = finalPosition;
    }

    // Shakes the camera. A stronger shake replaces a weaker one that is already running.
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

    // Changes only the right-hand limit of the camera (used to unlock the next area).
    public void SetMaxX(float value)
    {
        maxX = value;
    }

    // Changes how far in front of the player the camera looks.
    public void SetHorizontalOffset(float value)
    {
        horizontalOffset = value;
    }

    // Jumps the camera straight to the player with no smoothing (used after teleports and respawns).
    public void SnapToTarget()
    {
        if (target == null) return;

        followVelocity = Vector2.zero;
        transform.position = new Vector3(
            Mathf.Clamp(target.position.x + horizontalOffset, minX, maxX),
            Mathf.Clamp(target.position.y, minY, maxY),
            -10f);
    }

    // Sets all four camera limits at once.
    public void SetBounds(Vector2 minimum, Vector2 maximum)
    {
        minX = minimum.x;
        minY = minimum.y;
        maxX = maximum.x;
        maxY = maximum.y;
    }
}
