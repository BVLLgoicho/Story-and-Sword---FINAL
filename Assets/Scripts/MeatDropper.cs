using UnityEngine;

public class MeatDropper : MonoBehaviour
{
    [Header("Drop Settings")]
    public GameObject meatPrefab;
    [Range(0f, 1f)] public float dropChance = 1f;
    public int minDrop = 1;
    public int maxDrop = 1;

    private HealthSystem health;

    void Awake() => health = GetComponent<HealthSystem>();

    void Start()
    {
        if (health != null) health.OnDied += HandleDied;
    }

    void OnDestroy()
    {
        if (health != null) health.OnDied -= HandleDied;
    }

    void HandleDied(HealthSystem _)
    {
        if (meatPrefab == null) return;
        int count = Random.Range(minDrop, maxDrop + 1);
        for (int i = 0; i < count; i++)
        {
            if (Random.value <= dropChance)
                Instantiate(meatPrefab, (Vector2)transform.position + Random.insideUnitCircle * 0.3f, Quaternion.identity);
        }
    }
}
