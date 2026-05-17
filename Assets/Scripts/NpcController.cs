using UnityEngine;

[System.Serializable]
public class NpcDialogueEntry
{
    [Tooltip("This entry is only eligible after this quest is completed. Leave null for the first entry.")]
    public QuestData unlockedAfter;
    [Tooltip("Dialogue shown when this entry is selected (usually gives a quest).")]
    public DialogueData dialogue;
    [Tooltip("Optional: shown while dialogue.questToGive is currently active (in-progress reminder).")]
    public DialogueData inProgressDialogue;
}

public class NpcController : MonoBehaviour
{
    [Header("Dialogue Chain")]
    public NpcDialogueEntry[] entries;

    [Header("Refs")]
    [SerializeField] GameObject interactPrompt;

    bool playerNearby;
    int lastDialogueOpenFrame = -1;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNearby = true;
        interactPrompt?.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNearby = false;
        interactPrompt?.SetActive(false);
    }

    void Update()
    {
        if (!playerNearby) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;  // DIALOG-2: no dialogue while paused
        if (!Input.GetKeyDown(KeyCode.E)) return;
        if (DialogueManager.Instance == null || DialogueManager.Instance.IsOpen) return;
        if (Time.frameCount == lastDialogueOpenFrame) return;
        if (DialogueManager.Instance.LastEndFrame == Time.frameCount) return;  // DIALOG-1: E press that closed dialogue can't reopen it

        var d = GetCurrentDialogue();
        if (d == null) return;

        lastDialogueOpenFrame = Time.frameCount;
        DialogueManager.Instance.StartDialogue(d);
        interactPrompt?.SetActive(false);
    }

    DialogueData GetCurrentDialogue()
    {
        if (entries == null || entries.Length == 0) return null;
        var qm = QuestManager.Instance;

        // Walk from last to first, pick the deepest entry whose unlock condition is met
        for (int i = entries.Length - 1; i >= 0; i--)
        {
            var e = entries[i];

            if (e.unlockedAfter != null && (qm == null || !qm.IsCompleted(e.unlockedAfter)))
                continue;

            // If this entry's quest is active, show the in-progress reminder instead
            if (e.dialogue != null && e.dialogue.questToGive != null &&
                qm != null && qm.HasActiveQuest(e.dialogue.questToGive))
                return e.inProgressDialogue != null ? e.inProgressDialogue : e.dialogue;

            return e.dialogue;
        }
        return null;
    }
}
