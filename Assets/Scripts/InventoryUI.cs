using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }

    [Header("UI")]
    public GameObject panel;
    public SlotUI[] slotUIs;

    [Header("Sprites")]
    public Sprite meatSprite;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        panel.SetActive(false);
    }

    void Start()
    {
        if (InventorySystem.Instance != null)
            InventorySystem.Instance.OnInventoryChanged += Refresh;
    }

    void OnDestroy()
    {
        if (InventorySystem.Instance != null)
            InventorySystem.Instance.OnInventoryChanged -= Refresh;
    }

    void Update()
    {
        bool canInput = GameManager.Instance != null && GameManager.Instance.IsPlaying
                        && (DialogueManager.Instance == null || !DialogueManager.Instance.IsOpen);
        if (!canInput) return;

        if (Input.GetKeyDown(KeyCode.B))
            Toggle();

        for (int i = 0; i < InventorySystem.SlotCount; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                InventorySystem.Instance?.UseItem(i);
        }
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        panel.SetActive(IsOpen);
        if (IsOpen) Refresh();
    }

    public void ForceClose()
    {
        IsOpen = false;
        panel.SetActive(false);
    }

    void Refresh()
    {
        var inv = InventorySystem.Instance;
        if (inv == null) return;
        for (int i = 0; i < slotUIs.Length && i < InventorySystem.SlotCount; i++)
        {
            var slot = inv.slots[i];
            slotUIs[i].SetSlot(slot.itemId, slot.count, GetSprite(slot.itemId), i);
        }
    }

    Sprite GetSprite(string id) => id == "Meat" ? meatSprite : null;
}
