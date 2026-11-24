using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    public DialogueManager dialogue;
    bool used = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        if (!other.CompareTag("Player")) return;

        used = true;
        dialogue.StartDialogue();
    }
}