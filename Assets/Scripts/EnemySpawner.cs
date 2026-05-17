using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public float respawnDelay = 30f;

    private GameObject currentEnemy;
    private float timer = 0f;
    private bool counting = false;

    // AI-1: reset countdown state so a disable/re-enable cycle doesn't fire instantly
    void OnEnable()
    {
        counting = false;
        timer = 0f;
    }

    void Start()
    {
        Spawn();
    }

    void Update()
    {
        if (counting)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                counting = false;
                Spawn();
            }
        }
        else if (currentEnemy == null)
        {
            counting = true;
            timer = respawnDelay;
        }
    }

    void Spawn()
    {
        currentEnemy = Instantiate(enemyPrefab, transform.position, Quaternion.identity, transform.parent);
    }
}
