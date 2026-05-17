using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the player's HP bar.
/// Reconnects to the current scene's Player after scene changes.
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [Tooltip("Image with Image Type = Filled, Fill Method = Horizontal.")]
    public Image fillImage;

    [Tooltip("Optional: Text for showing '85 / 100'.")]
    public TMP_Text label;

    [Tooltip("If empty, it finds the GameObject tagged 'Player'.")]
    public HealthSystem playerHealth;

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        FindPlayerHealth();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnsubscribeFromCurrentPlayer();
    }

    void Start()
    {
        FindPlayerHealth();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindPlayerHealth();
    }

    private void FindPlayerHealth()
    {
        UnsubscribeFromCurrentPlayer();

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
            playerHealth = player.GetComponent<HealthSystem>();

        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += UpdateBar;
            UpdateBar(playerHealth.currentHealth, playerHealth.maxHealth);
        }
        else
        {
            Debug.LogWarning("HealthBarUI: No HealthSystem found. Make sure the Player is tagged as 'Player'.");
        }
    }

    private void UnsubscribeFromCurrentPlayer()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdateBar;
    }

    private void UpdateBar(float current, float max)
    {
        if (fillImage != null)
            fillImage.fillAmount = max <= 0f ? 0f : current / max;

        if (label != null)
            label.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }
}