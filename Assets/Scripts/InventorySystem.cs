using System;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance { get; private set; }

    public const int SlotCount = 8;
    public const int MaxMeatStack = 5;

    [Serializable]
    public class Slot
    {
        public string itemId = "";
        public int count = 0;
        public bool IsEmpty => string.IsNullOrEmpty(itemId) || count <= 0;
    }

    public Slot[] slots = new Slot[SlotCount];
    public event Action OnInventoryChanged;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] == null)
                slots[i] = new Slot();
        }
    }

    public bool AddItem(string itemId, int maxStack)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (!slots[i].IsEmpty && slots[i].itemId == itemId && slots[i].count < maxStack)
            {
                slots[i].count++;
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i].IsEmpty)
            {
                slots[i].itemId = itemId;
                slots[i].count = 1;
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        return false;
    }

    public bool UseItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SlotCount) return false;

        var slot = slots[slotIndex];

        if (slot.IsEmpty) return false;

        if (slot.itemId == "Meat")
        {
            var hp = GameManager.Instance?.PlayerHealth;

            if (hp == null || hp.IsDead) return false;

            if (hp.currentHealth >= hp.maxHealth)
            {
                GameManager.Instance?.ShowNotification("Already at full health!");
                return false;
            }

            hp.Heal(20f);

            if (GameManager.Instance != null)
                GameManager.Instance.SavePlayerState();

            slot.count--;

            if (slot.count <= 0)
            {
                slot.itemId = "";
                slot.count = 0;
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        return false;
    }

    public void ResetAll()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            slots[i].itemId = "";
            slots[i].count  = 0;
        }
        OnInventoryChanged?.Invoke();
    }

    public void GetSaveState(out string[] ids, out int[] counts)
    {
        ids    = new string[SlotCount];
        counts = new int[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            ids[i]    = slots[i].itemId ?? "";
            counts[i] = slots[i].count;
        }
    }

    public void ApplySaveState(string[] ids, int[] counts)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            slots[i].itemId = (ids    != null && i < ids.Length)    ? ids[i] ?? ""  : "";
            slots[i].count  = (counts != null && i < counts.Length) ? counts[i]     : 0;
        }
        OnInventoryChanged?.Invoke();
    }

    public void RefreshInventoryUI()
    {
        OnInventoryChanged?.Invoke();
    }
}