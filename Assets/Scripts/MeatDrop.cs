using UnityEngine;

public class MeatDrop : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var inv = InventorySystem.Instance;
        if (inv == null) { Debug.LogWarning("[MeatDrop] InventorySystem not found!"); return; }

        if (inv.AddItem("Meat", InventorySystem.MaxMeatStack))
        {
            GameManager.Instance?.ShowNotification("Meat collected!");
            Destroy(gameObject);
        }
        else
        {
            GameManager.Instance?.ShowNotification("Bag is full!");
        }
    }
}
