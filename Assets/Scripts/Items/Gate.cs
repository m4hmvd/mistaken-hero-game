using UnityEngine;

public class Gate : MonoBehaviour
{
    public Sprite openSprite;        // optional - leave empty if you don't have one
    public float openHeight = 3f;    // how far it slides up (if no open sprite)
    public float openSpeed = 2f;

    bool isOpening = false;
    Vector3 openPosition;
    Collider2D blocker;
    SpriteRenderer sr;

    void Start()
    {
        blocker = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        openPosition = transform.position + new Vector3(0, openHeight, 0);
    }

    public void Open()
    {
        if (blocker) blocker.enabled = false;     // the wall disappears - Einab Man can pass

        if (openSprite != null && sr)
        {
            sr.sprite = openSprite;  // swap to the open picture
        }
        else
        {
            isOpening = true;        // start sliding up
        }
    }

    void Update()
    {
        if (isOpening)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, openPosition, openSpeed * Time.deltaTime);
        }
    }
}