using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneZoneTrigger : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;
    [SerializeField] private string spawnPointId;

    // SCENE-1: static flag prevents double-firing if player straddles the boundary
    private static bool loadInFlight = false;

    // Reset flag when a new scene's triggers enable (runs after any scene load)
    private void OnEnable() => loadInFlight = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (loadInFlight) return;
        if (other.CompareTag("Player"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SavePlayerState();

                if (!string.IsNullOrEmpty(spawnPointId))
                    GameManager.Instance.SetNextSpawnPoint(spawnPointId);
            }

            loadInFlight = true;
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}
