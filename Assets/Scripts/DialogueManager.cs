using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }
    public bool IsOpen { get; private set; }
    // DIALOG-1: frame on which EndDialogue last ran; NpcController checks this to prevent same-frame reopen
    public int LastEndFrame { get; private set; } = -1;

    [Header("UI")]
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] TextMeshProUGUI speakerNameText;
    [SerializeField] TextMeshProUGUI dialogueText;
    [SerializeField] TextMeshProUGUI promptText;

    DialogueData current;
    int lineIndex;
    int lastStartFrame = -1;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);  // DIALOG-3: null guard
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsOpen) return;

        // Guard: don't advance on the same frame the dialogue opened. If NpcController.Update
        // runs before DialogueManager.Update, both would process the same E press — the
        // NpcController would open the dialogue AND DialogueManager would immediately advance
        // past line 0 in the same frame, silently skipping it.
        if (Time.frameCount != lastStartFrame && Input.GetKeyDown(KeyCode.E))
            Advance();

        // Safety valve: Escape force-closes a stuck dialogue so the player is never permanently frozen.
        if (Input.GetKeyDown(KeyCode.Escape))
            ForceClose();
    }

    public void StartDialogue(DialogueData data)
    {
        if (data == null || data.lines.Length == 0) return;
        current = data;
        lineIndex = 0;
        IsOpen = true;
        lastStartFrame = Time.frameCount;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        GameManager.Instance?.LockPlayerForDialogue(true);
        ShowLine();
    }

    void Advance()
    {
        lineIndex++;
        if (lineIndex >= current.lines.Length) { EndDialogue(); return; }
        ShowLine();
    }

    void ShowLine()
    {
        if (speakerNameText != null) speakerNameText.text = current.speakerName;  // DIALOG-3
        if (dialogueText != null) dialogueText.text = current.lines[lineIndex];   // DIALOG-3
        if (promptText != null)                                                    // DIALOG-3
        {
            bool isLast = lineIndex == current.lines.Length - 1;
            promptText.text = isLast ? "[ E ] Close" : "[ E ] Continue";
        }
    }

    void EndDialogue()
    {
        LastEndFrame = Time.frameCount;  // DIALOG-1: record close frame before NpcController.Update runs
        IsOpen = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        GameManager.Instance?.LockPlayerForDialogue(false);
        if (current.questToGive != null)
            QuestManager.Instance?.AcceptQuest(current.questToGive);
        string sceneToLoad = current.loadSceneOnEnd;
        current = null;
        if (!string.IsNullOrEmpty(sceneToLoad))
            SceneManager.LoadScene(sceneToLoad);
    }

    public void ForceClose()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        GameManager.Instance?.LockPlayerForDialogue(false);  // DIALOG-4: symmetric unlock
        current = null;
    }
}
