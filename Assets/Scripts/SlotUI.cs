using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SlotUI : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI countText;
    public Button button;

    private int slotIndex;

    void Awake()
    {
        button?.onClick.AddListener(OnClick);
        if (icon != null) icon.enabled = false;
        if (countText != null) countText.enabled = false;
    }

    public void SetSlot(string itemId, int count, Sprite sprite, int index)
    {
        slotIndex = index;
        bool hasItem = !string.IsNullOrEmpty(itemId) && count > 0;
        icon.sprite = hasItem ? sprite : null;
        icon.enabled = hasItem;
        countText.text = hasItem ? count.ToString() : "";
        countText.enabled = hasItem;
    }

    void OnClick()
    {
        InventorySystem.Instance?.UseItem(slotIndex);
    }
}
