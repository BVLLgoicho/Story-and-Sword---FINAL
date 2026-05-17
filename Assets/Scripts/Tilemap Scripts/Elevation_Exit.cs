using UnityEngine;

public class Elevation_Exit : MonoBehaviour
{
    public Collider2D[] mountainColliders;
    public Collider2D[] boundaryColliders;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        foreach (Collider2D mountain in mountainColliders)
            mountain.enabled = true;

        foreach (Collider2D boundary in boundaryColliders)
            boundary.enabled = false;

        var sr = collision.gameObject.GetComponentInChildren<SpriteRenderer>();  // SCENE-2: safe if SR is on a child
        if (sr != null) sr.sortingOrder = 1;
    }
}
