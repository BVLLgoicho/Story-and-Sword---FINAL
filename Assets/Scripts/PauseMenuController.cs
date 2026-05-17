using UnityEngine;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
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

    public void OnResumeClicked()
    {
        GameManager.Instance.ClosePauseMenu();
    }

    public void OnSaveClicked()
    {
        // GM-2: route through GameManager so future panel-hide logic applies automatically
        GameManager.Instance.HidePauseMenuPanel();
        GameManager.Instance.SaveSlotPanel.OpenForSave(fromPause: true);
    }

    public void OnLoadClicked()
    {
        GameManager.Instance.HidePauseMenuPanel();
        GameManager.Instance.SaveSlotPanel.OpenForLoad(fromPause: true);
    }

    public void OnExitToMainClicked()
    {
        GameManager.Instance.ReturnToMainMenu();
    }
}
