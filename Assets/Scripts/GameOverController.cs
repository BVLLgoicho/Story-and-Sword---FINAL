using UnityEngine;
using UnityEngine.UI;

public class GameOverController : MonoBehaviour
{
    [SerializeField] private Button loadButton;

    void OnEnable()
    {
        if (loadButton != null)
            loadButton.interactable = SaveLoadManager.HasAnySave();
    }

    public void OnLoadClicked()
    {
        if (!SaveLoadManager.HasAnySave()) return;
        GameManager.Instance?.SaveSlotPanel.OpenForLoad();
    }

    public void OnMainMenuClicked()
    {
        GameManager.Instance?.ReturnToMainMenu();
    }
}
