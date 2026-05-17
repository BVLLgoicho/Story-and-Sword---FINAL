using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class IntArray { public int[] values; }

[Serializable]
public struct SaveData
{
    public float posX, posY;
    public float currentHP, maxHP;
    public string saveDate;
    public string sceneName;
    public string[] activeQuestNames;
    public IntArray[] questKillCounts;
    public string[] completedQuestNames;
    public string[] inventoryIds;
    public int[]    inventoryCounts;
}

public static class SaveLoadManager
{
    public static SaveData pendingLoad;
    public static bool hasPendingLoad = false;

    static string SlotPath(int slot) =>
        Application.persistentDataPath + $"/savegame_{slot}.json";

    public static void Save(PlayerMovement pm, HealthSystem hs, int slot)
    {
        var data = new SaveData
        {
            posX      = pm.transform.position.x,
            posY      = pm.transform.position.y,
            currentHP = hs.currentHealth,
            maxHP     = hs.maxHealth,
            saveDate  = DateTime.Now.ToString("MM/dd HH:mm"),
            sceneName = SceneManager.GetActiveScene().name
        };

        if (QuestManager.Instance != null)
            QuestManager.Instance.GetSaveState(
                out data.activeQuestNames,
                out data.questKillCounts,
                out data.completedQuestNames);
        else
            Debug.LogError("[SaveLoadManager] QuestManager.Instance is null at save time — quest data will NOT be saved!");

        if (InventorySystem.Instance != null)
            InventorySystem.Instance.GetSaveState(out data.inventoryIds, out data.inventoryCounts);

        string tmp = SlotPath(slot) + ".tmp";
        string target = SlotPath(slot);
        try
        {
            File.WriteAllText(tmp, JsonUtility.ToJson(data));
            if (File.Exists(target)) File.Delete(target);
            File.Move(tmp, target);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveLoadManager] Failed to save slot {slot}: {e.Message}");
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        }
    }

    public static SaveData Load(int slot)
    {
        try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(SlotPath(slot))); }
        catch (Exception e) { Debug.LogError($"[SaveLoadManager] Failed to load slot {slot}: {e.Message}"); return default; }
    }

    public static bool HasSave(int slot) => File.Exists(SlotPath(slot));

    public static bool HasAnySave()
    {
        for (int i = 1; i <= 3; i++)
            if (HasSave(i)) return true;
        return false;
    }
}
