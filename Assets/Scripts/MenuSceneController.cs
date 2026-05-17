using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuSceneController : MonoBehaviour
{
    [SerializeField] Button loadButton;
    [SerializeField] Slider musicSlider;
    [SerializeField] GameObject saveSlotPanel;
    [SerializeField] TextMeshProUGUI slot1Label;
    [SerializeField] TextMeshProUGUI slot2Label;
    [SerializeField] TextMeshProUGUI slot3Label;

    void OnEnable()
    {
        if (loadButton != null)
            loadButton.interactable = SaveLoadManager.HasAnySave();
        if (musicSlider != null && AudioManager.Instance != null)
            musicSlider.value = AudioManager.Instance.musicVolume;
    }

    public void OnPlayClicked()
    {
        QuestManager.Instance?.ResetAll();
        InventorySystem.Instance?.ResetAll();
        // Force full HP for a new game regardless of previous session state
        if (GameManager.Instance != null)
            GameManager.Instance.savedCurrentHP = 0f;
        SceneManager.LoadScene("Scene 1 (Outside)");
    }
    public void OnLoadClicked()
    {
        RefreshSlotLabels();
        saveSlotPanel?.SetActive(true);
    }

    void RefreshSlotLabels()
    {
        SetSlotLabel(slot1Label, 1);
        SetSlotLabel(slot2Label, 2);
        SetSlotLabel(slot3Label, 3);
    }

    void SetSlotLabel(TextMeshProUGUI label, int slot)
    {
        if (label == null) return;
        if (SaveLoadManager.HasSave(slot))
        {
            SaveData d = SaveLoadManager.Load(slot);
            label.text = $"Slot {slot}  HP {d.currentHP:0}/{d.maxHP:0}  {d.saveDate}";
        }
        else
        {
            label.text = $"Slot {slot}  [Empty]";
        }
    }
    public void OnExitClicked()  => Application.Quit();
    public void OnMusicVolumeChanged(float v) => AudioManager.Instance?.SetMusicVolume(v);

    public void OnLoadSlot1() => LoadSlot(1);
    public void OnLoadSlot2() => LoadSlot(2);
    public void OnLoadSlot3() => LoadSlot(3);
    public void OnCancelLoad() => saveSlotPanel?.SetActive(false);

    void LoadSlot(int slot)
    {
        if (!SaveLoadManager.HasSave(slot)) return;
        SaveData data = SaveLoadManager.Load(slot);

        // Validate save data before loading (same checks as SaveSlotPanel)
        if (data.maxHP <= 0 || string.IsNullOrEmpty(data.sceneName))
        {
            GameManager.Instance?.ShowNotification("Save data is corrupted!");
            return;
        }

        SaveLoadManager.pendingLoad = data;
        SaveLoadManager.hasPendingLoad = true;
        SceneManager.LoadScene(data.sceneName);
    }
}
