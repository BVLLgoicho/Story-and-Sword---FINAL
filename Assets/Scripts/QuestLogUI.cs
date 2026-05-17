using UnityEngine;
using TMPro;

public class QuestLogUI : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] TextMeshProUGUI activeText;
    [SerializeField] TextMeshProUGUI completedText;

    bool isOpen;

    void OnEnable()
    {
        var qm = QuestManager.Instance;
        if (qm == null) return;
        qm.OnQuestAccepted += OnQuestChanged;
        qm.OnQuestCompleted += OnQuestChanged;
        qm.OnQuestUpdated += OnQuestChanged;
    }

    void OnDisable()
    {
        var qm = QuestManager.Instance;
        if (qm == null) return;
        qm.OnQuestAccepted -= OnQuestChanged;
        qm.OnQuestCompleted -= OnQuestChanged;
        qm.OnQuestUpdated -= OnQuestChanged;
    }

    void OnQuestChanged(QuestData _) { if (isOpen) Refresh(); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
            Toggle();
    }

    void Toggle()
    {
        if (panel == null) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) return;

        isOpen = !isOpen;
        panel.SetActive(isOpen);
        if (isOpen) Refresh();
    }

    void Refresh()
    {
        var qm = QuestManager.Instance;
        if (qm == null) return;

        var sb = new System.Text.StringBuilder();
        foreach (var q in qm.ActiveQuests)
        {
            sb.AppendLine($"<b>{q.questName}</b>");
            if (!string.IsNullOrEmpty(q.description))
                sb.AppendLine(q.description);

            if (q.objectives != null)
            {
                for (int i = 0; i < q.objectives.Length; i++)
                {
                    var obj = q.objectives[i];
                    if (obj.requiredKills <= 0) continue;
                    int current = qm.GetObjectiveCount(q, i);
                    bool done = current >= obj.requiredKills;
                    string color = done ? "#66DD66" : "#F0C040";
                    string check = done ? "[x]" : "[ ]";
                    sb.AppendLine($"<color={color}>  {check} {obj.label}: {current}/{obj.requiredKills}</color>");
                }
            }
            sb.AppendLine();
        }
        activeText.text = sb.Length > 0 ? sb.ToString() : "<color=#888888>No active quests.</color>";

        sb.Clear();
        foreach (var q in qm.CompletedQuests)
            sb.AppendLine($"<color=#66DD66>[Done] {q.questName}</color>");
        completedText.text = sb.Length > 0 ? sb.ToString() : "<color=#888888>None yet.</color>";
    }
}
