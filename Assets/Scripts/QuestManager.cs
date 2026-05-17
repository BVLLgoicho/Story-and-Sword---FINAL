using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [SerializeField] public List<QuestData> questRegistry = new();

    readonly HashSet<QuestData> active = new();
    readonly HashSet<QuestData> completed = new();
    readonly Dictionary<QuestData, int[]> killCounts = new();

    // Events for external systems to listen to quest state changes
    public event Action<QuestData> OnQuestAccepted;
    public event Action<QuestData> OnQuestCompleted;
    public event Action<QuestData> OnQuestUpdated; // fires when kill counts change

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public QuestData FindByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        // Primary: search registered list
        if (questRegistry != null)
        {
            var q = questRegistry.Find(q => q != null && q.questName == name);
            if (q != null) return q;
        }

        // Fallback: scan all QuestData assets currently in memory.
        // This handles missing questRegistry entries so a save can always be restored.
        foreach (var q in Resources.FindObjectsOfTypeAll<QuestData>())
        {
            if (q != null && q.questName == name)
            {
                Debug.LogWarning($"[QuestManager] '{name}' found via asset scan — add it to questRegistry to remove this warning.");
                return q;
            }
        }

        Debug.LogError($"[QuestManager] FindByName: '{name}' not found anywhere. Save may not restore correctly.");
        return null;
    }

    public void ResetAll()
    {
        active.Clear();
        completed.Clear();
        killCounts.Clear();
    }

    public void GetSaveState(out string[] activeNames, out IntArray[] counts, out string[] completedNames)
    {
        var nameList  = new List<string>();
        var countList = new List<IntArray>();

        foreach (var q in active)
        {
            nameList.Add(q.questName);
            int[] kc = killCounts.TryGetValue(q, out var arr) ? arr : new int[0];
            countList.Add(new IntArray { values = kc });
        }

        activeNames    = nameList.ToArray();
        counts         = countList.ToArray();

        var compList = new List<string>();
        foreach (var q in completed) compList.Add(q.questName);
        completedNames = compList.ToArray();
    }

    public void ApplySaveState(string[] activeNames, IntArray[] counts, string[] completedNames)
    {
        active.Clear();
        completed.Clear();
        killCounts.Clear();

        if (activeNames != null)
        {
            for (int i = 0; i < activeNames.Length; i++)
            {
                var q = FindByName(activeNames[i]);
                if (q == null) continue;
                active.Add(q);
                if (counts != null && i < counts.Length && counts[i] != null)
                    killCounts[q] = counts[i].values ?? new int[0];
            }
        }

        if (completedNames != null)
            foreach (var name in completedNames)
            {
                var q = FindByName(name);
                if (q != null) completed.Add(q);
            }

    }

    public void AcceptQuest(QuestData q)
    {
        if (q == null || active.Contains(q) || completed.Contains(q)) return;

        // QUEST-1: warn at accept-time so the designer catches the misconfiguration early
        if (q.objectives == null || q.objectives.Length == 0)
            Debug.LogWarning($"[QuestManager] Quest '{q.questName}' has no objectives and can never auto-complete.");

        active.Add(q);

        if (q.objectives != null && q.objectives.Length > 0)
            killCounts[q] = new int[q.objectives.Length];

        OnQuestAccepted?.Invoke(q);
        GameManager.Instance?.ShowNotification($"New quest: {q.questName}");
    }

    public bool HasActiveQuest(QuestData q) => active.Contains(q);
    public bool IsCompleted(QuestData q) => completed.Contains(q);

    public IEnumerable<QuestData> ActiveQuests => active;
    public IEnumerable<QuestData> CompletedQuests => completed;

    public int GetObjectiveCount(QuestData q, int objectiveIndex)
    {
        if (!killCounts.TryGetValue(q, out var counts)) return 0;
        if (objectiveIndex < 0 || objectiveIndex >= counts.Length) return 0;

        return counts[objectiveIndex];
    }

    public void RegisterKill(string entityId)
    {
        var toComplete = new List<QuestData>();

        foreach (var q in active)
        {
            if (q.objectives == null) continue;

            for (int i = 0; i < q.objectives.Length; i++)
            {
                var obj = q.objectives[i];

                if (obj.requiredKills <= 0 || obj.targetEntityIds == null) continue;
                if (System.Array.IndexOf(obj.targetEntityIds, entityId) < 0) continue;

                if (!killCounts.ContainsKey(q))
                    killCounts[q] = new int[q.objectives.Length];

                if (killCounts[q][i] >= obj.requiredKills) continue;

                killCounts[q][i]++;

                int cur = killCounts[q][i];

                OnQuestUpdated?.Invoke(q);
                GameManager.Instance?.ShowNotification(
                    $"{q.questName}: {obj.label} {cur}/{obj.requiredKills}"
                );
            }

            if (AllObjectivesMet(q))
                toComplete.Add(q);
        }

        foreach (var q in toComplete)
            CompleteQuest(q);
    }

    public void CompleteQuest(QuestData q)
    {
        if (q == null || !active.Contains(q)) return;

        active.Remove(q);
        completed.Add(q);
        killCounts.Remove(q);

        OnQuestCompleted?.Invoke(q);
        GameManager.Instance?.ShowNotification($"Quest complete: {q.questName}!");
    }

    bool AllObjectivesMet(QuestData q)
    {
        if (q.objectives == null || q.objectives.Length == 0) return false;
        if (!killCounts.TryGetValue(q, out var counts)) return false;

        for (int i = 0; i < q.objectives.Length; i++)
        {
            var obj = q.objectives[i];

            if (obj.requiredKills > 0 && (i >= counts.Length || counts[i] < obj.requiredKills))
                return false;
        }

        return true;
    }
}
