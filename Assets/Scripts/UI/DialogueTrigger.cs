using UnityEngine;

// An invisible area that starts a conversation the first time the player walks in.
public class DialogueTrigger : MonoBehaviour
{
    public DialogueManager dialogue;
    bool used = false;

    // Player walked in (first time only): start the dialogue.
    void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        if (!other.CompareTag("Player")) return;

        used = true;
        dialogue.StartDialogue();
    }
}