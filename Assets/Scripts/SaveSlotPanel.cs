using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SaveSlotPanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI slot1Label;
    [SerializeField] private TextMeshProUGUI slot2Label;
    [SerializeField] private TextMeshProUGUI slot3Label;
    [SerializeField] private Image deleteButtonImage;

    private static readonly Color DeleteNormal    = new Color(0.18f, 0.18f, 0.18f);
    private static readonly Color DeleteActive    = new Color(0.85f, 0.25f, 0.15f);

    private bool isSaveMode;
    private bool openedFromPause;
    private bool isDeleteMode;

    public void OpenForSave(bool fromPause = false)
    {
        isSaveMode = true;
        openedFromPause = fromPause;
        isDeleteMode = false;
        SetDeleteHighlight(false);
        RefreshLabels();
        gameObject.SetActive(true);
    }

    public void OpenForLoad(bool fromPause = false)
    {
        isSaveMode = false;
        openedFromPause = fromPause;
        isDeleteMode = false;
        SetDeleteHighlight(false);
        RefreshLabels();
        gameObject.SetActive(true);
    }

    void RefreshLabels()
    {
        SetLabel(slot1Label, 1);
        SetLabel(slot2Label, 2);
        SetLabel(slot3Label, 3);
    }

    // SAVE-3: treat corrupt saves (maxHP<=0 or empty sceneName) as [Corrupted]
    void SetLabel(TextMeshProUGUI label, int slot)
    {
        if (label == null) return;
        if (SaveLoadManager.HasSave(slot))
        {
            SaveData d = SaveLoadManager.Load(slot);
            if (d.maxHP <= 0 || string.IsNullOrEmpty(d.sceneName))
                label.text = $"Slot {slot}  [Corrupted]";
            else
                label.text = $"Slot {slot}  HP {d.currentHP:0}/{d.maxHP:0}  {d.saveDate}";
        }
        else
        {
            label.text = $"Slot {slot}  [Empty]";
        }
    }

    public void OnSlot1Clicked() => SelectSlot(1);
    public void OnSlot2Clicked() => SelectSlot(2);
    public void OnSlot3Clicked() => SelectSlot(3);

    public void OnDeleteClicked()
    {
        isDeleteMode = !isDeleteMode;
        SetDeleteHighlight(isDeleteMode);
    }

    void SelectSlot(int slot)
    {
        if (isDeleteMode)
        {
            if (SaveLoadManager.HasSave(slot))
                File.Delete(Application.persistentDataPath + $"/savegame_{slot}.json");
            isDeleteMode = false;
            SetDeleteHighlight(false);
            RefreshLabels();
            return;
        }

        if (isSaveMode)
        {
            // SAVE-4: null-guard GameManager references before saving
            var pm = GameManager.Instance?.PlayerMovement;
            var hs = GameManager.Instance?.PlayerHealth;
            if (pm == null || hs == null) return;
            SaveLoadManager.Save(pm, hs, slot);
            GameManager.Instance.ShowNotification($"Saved to Slot {slot}!");
        }
        else
        {
            if (!SaveLoadManager.HasSave(slot)) return;
            SaveData data = SaveLoadManager.Load(slot);

            // SAVE-3: refuse to load a corrupt save
            if (data.maxHP <= 0 || string.IsNullOrEmpty(data.sceneName))
            {
                GameManager.Instance?.ShowNotification("Save data is corrupted!");
                return;
            }

            if (data.sceneName != SceneManager.GetActiveScene().name)
            {
                // SAVE-5: validate scene exists before committing the pending-load flag
                if (!SceneExistsInBuild(data.sceneName))
                {
                    GameManager.Instance?.ShowNotification("Save references a missing scene!");
                    return;
                }
                SaveLoadManager.pendingLoad = data;
                SaveLoadManager.hasPendingLoad = true;
                gameObject.SetActive(false);
                SceneManager.LoadScene(data.sceneName);
                return;
            }
            PlayerMovement pm = GameManager.Instance?.PlayerMovement;
            HealthSystem hs = GameManager.Instance?.PlayerHealth;
            if (pm == null || hs == null) return;
            pm.transform.position = new Vector3(data.posX, data.posY, 0f);
            hs.maxHealth = data.maxHP;
            hs.SetHealth(data.currentHP);
            hs.SetInvulnerable(false);  // SAVE-2: match the cross-scene load path
            // Handle execution order race condition: if QuestManager hasn't Awoken yet, find it
            var qm = QuestManager.Instance ?? FindObjectOfType<QuestManager>();
            qm?.ApplySaveState(data.activeQuestNames, data.questKillCounts, data.completedQuestNames);
            InventorySystem.Instance?.ApplySaveState(data.inventoryIds, data.inventoryCounts);
            InventoryUI.Instance?.ForceClose();
            DialogueManager.Instance?.ForceClose();
            GameManager.Instance.StartGame();
            GameManager.Instance.ShowNotification($"Loaded Slot {slot}!");
        }
        gameObject.SetActive(false);
        if (isSaveMode && openedFromPause) GameManager.Instance.OpenPauseMenu();
    }

    // SAVE-5: check scene exists in build settings by name
    static bool SceneExistsInBuild(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            if (Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == sceneName)
                return true;
        return false;
    }

    void SetDeleteHighlight(bool on)
    {
        if (deleteButtonImage != null)
            deleteButtonImage.color = on ? DeleteActive : DeleteNormal;
    }

    public void OnResumeClicked()
    {
        isDeleteMode = false;
        SetDeleteHighlight(false);
        gameObject.SetActive(false);
        GameManager.Instance.ClosePauseMenu();
    }

    public void OnCancelClicked()
    {
        isDeleteMode = false;
        SetDeleteHighlight(false);
        gameObject.SetActive(false);
        if (openedFromPause) GameManager.Instance.OpenPauseMenu();
    }
}
