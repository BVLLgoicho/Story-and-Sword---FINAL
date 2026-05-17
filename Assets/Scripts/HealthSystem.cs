using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Componente HP usato sia dal Player che dai nemici.
/// Funzioni:
/// - TakeDamage / Heal con eventi (UI si auto-aggiorna)
/// - Hit-flash (sprite lampeggia rosso quando colpito)
/// - Invulnerabilità breve dopo un colpo (i-frames)
/// - Morte: se isPlayer, segnala game over; altrimenti distrugge il GameObject
/// </summary>
public class HealthSystem : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Feedback")]
    public Color hitFlashColor = Color.red;
    public float hitFlashDuration = 0.12f;
    [Tooltip("Finestra di invulnerabilità dopo un colpo subito.")]
    public float invulnDuration = 0.3f;

    [Header("Audio")]
    public AudioClip hurtSound;
    public AudioClip deathSound;

    [Header("Identity")]
    [Tooltip("Es: 'Player', 'Goblin', 'Slime'. Usato per quest tipo 'uccidi N goblin'.")]
    public string entityId = "Entity";
    [Tooltip("Se true: morte = game over (non distrugge il GameObject).")]
    public bool isPlayer = false;
    [Tooltip("Se true: non distrugge il GameObject alla morte. Il componente owner gestisce la distruzione (es. boss con animazione di morte).")]
    public bool doNotDestroyOnDeath = false;

    public bool IsDead { get; private set; }
    public bool IsInvulnerable { get; private set; }

    public void SetInvulnerable(bool value) => IsInvulnerable = value;

    // Eventi a cui la UI (HealthBarUI) si iscrive
    public event Action<float, float> OnHealthChanged; // (current, max)
    public event Action<HealthSystem> OnDied;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
    }

    void Start()
    {
        // Notifica iniziale così la UI parte sincronizzata
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || IsInvulnerable) return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
        else
        {
            AudioManager.Instance?.PlaySFX(hurtSound);
            StartCoroutine(FlashRoutine(hitFlashColor, hitFlashDuration));
            StartCoroutine(InvulnRoutine());
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void SetHealth(float amount)
    {
        IsDead = false;
        currentHealth = Mathf.Clamp(amount, 0f, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        StopAllCoroutines();
        AudioManager.Instance?.PlaySFX(deathSound);
        OnDied?.Invoke(this);

        if (!isPlayer && !doNotDestroyOnDeath)
        {
            QuestManager.Instance?.RegisterKill(entityId);
            Destroy(gameObject);
        }
    }

    private IEnumerator FlashRoutine(Color flashColor, float duration)
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(duration);
        spriteRenderer.color = originalColor;
    }

    private IEnumerator InvulnRoutine()
    {
        IsInvulnerable = true;
        yield return new WaitForSeconds(invulnDuration);
        IsInvulnerable = false;
    }
}