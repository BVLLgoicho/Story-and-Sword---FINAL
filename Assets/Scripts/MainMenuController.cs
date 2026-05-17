using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Button loadButton;
    [SerializeField] private Slider musicSlider;

    void OnEnable()
    {
        if (loadButton != null)
            loadButton.interactable = SaveLoadManager.HasAnySave();
        if (musicSlider != null && AudioManager.Instance != null)
            musicSlider.value = AudioManager.Instance.musicVolume;
    }

    public void OnMusicVolumeChanged(float value)
    {
        AudioManager.Instance?.SetMusicVolume(value);
    }

    public void OnPlayClicked()
    {
        QuestManager.Instance?.ResetAll();
        InventorySystem.Instance?.ResetAll();
        if (GameManager.Instance != null)
            GameManager.Instance.savedCurrentHP = 0f;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Scene 1 (Outside)");
    }

    public void OnLoadClicked()
    {
        GameManager.Instance.SaveSlotPanel.OpenForLoad();
    }

    public void OnExitClicked()
    {
        Application.Quit();
    }
}
