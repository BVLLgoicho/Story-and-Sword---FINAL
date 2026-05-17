using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [Header("Refs")]
    public Transform attackPoint;
    public Animator anim;
    public PlayerMovement movement;

    [Header("Attack 1 (Z)")]
    public float attackDamage = 25f;
    public float attackRadius = 0.6f;
    public float attackCooldown = 0.5f;
    public float knockbackForce = 5f;
    public AudioClip attackSwingSound;
    public AudioClip hitSound;

    [Header("Attack 2 (X)")]
    public float attack2Damage = 40f;
    public float attack2Radius = 0.9f;
    public float attack2Cooldown = 1.2f;
    public float attack2KnockbackForce = 8f;
    public AudioClip attackSwingSound2;
    public AudioClip hitSound2;

    [Header("Settings")]
    [Tooltip("Layer dei nemici. Imposta su 'Enemy'.")]
    public LayerMask enemyLayer;

    public bool IsAttacking { get; private set; }

    private float lastAttack1Time = -999f;
    private float lastAttack2Time = -999f;

    void Reset()
    {
        anim = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
    }

    void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (movement == null) movement = GetComponent<PlayerMovement>();
    }

    void OnEnable()
    {
        // If EndAttack() animation event fired while this component was disabled (e.g. during
        // dialogue), the Animator bools were cleared but IsAttacking may still be true. Sync up.
        if (IsAttacking && anim != null &&
            !anim.GetBool("isAttacking") && !anim.GetBool("isAttacking2"))
        {
            IsAttacking = false;
        }
    }

    void Update()
    {
        // Only drive MovementLocked from attack state when the game is actively playing and
        // no external system (dialogue, pause) is already controlling the lock.
        bool externallyLocked = (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen)
                              || (GameManager.Instance != null && !GameManager.Instance.IsPlaying);
        if (movement != null && !externallyLocked)
            movement.MovementLocked = IsAttacking;
        if (IsAttacking) return;

        bool inventoryOpen = InventoryUI.Instance != null && InventoryUI.Instance.IsOpen;
        // COMBAT-1: gate keyboard shortcuts the same as mouse buttons
        bool tryAttack1 = !inventoryOpen && (Input.GetKeyDown(KeyCode.Z) || Input.GetMouseButtonDown(0));
        bool tryAttack2 = !inventoryOpen && (Input.GetKeyDown(KeyCode.X) || Input.GetMouseButtonDown(1));

        if (tryAttack1 && Time.time - lastAttack1Time >= attackCooldown)
            StartAttack(1);
        else if (tryAttack2 && Time.time - lastAttack2Time >= attack2Cooldown)
            StartAttack(2);
    }

    void StartAttack(int index)
    {
        IsAttacking = true;

        if (index == 1)
        {
            lastAttack1Time = Time.time;
            anim?.SetBool("isAttacking", true);
            AudioManager.Instance?.PlaySFX(attackSwingSound);
        }
        else
        {
            lastAttack2Time = Time.time;
            anim?.SetBool("isAttacking2", true);
            AudioManager.Instance?.PlaySFX(attackSwingSound2);
        }
    }

    // Called by animation event on Attack1 clip
    public void DealDamage() =>
        ApplyMeleeHit(attackDamage, attackRadius, knockbackForce, hitSound);

    // Called by animation event on Attack2 clip
    public void DealDamage2() =>
        ApplyMeleeHit(attack2Damage, attack2Radius, attack2KnockbackForce, hitSound2);

    Vector2 GetAttackOrigin()
    {
        if (attackPoint == null) return transform.position;
        if (movement == null) return (Vector2)transform.position + (Vector2)attackPoint.localPosition;  // COMBAT-2
        Vector3 local = attackPoint.localPosition;
        return (Vector2)transform.position + new Vector2(Mathf.Abs(local.x) * movement.facingDirection, local.y);
    }

    void ApplyMeleeHit(float damage, float radius, float kbForce, AudioClip sfx)
    {
        if (attackPoint == null)
        {
            Debug.LogWarning("PlayerCombat: AttackPoint non assegnato!");
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(GetAttackOrigin(), radius, enemyLayer);

        if (hits.Length > 0)
            AudioManager.Instance?.PlaySFX(sfx);

        foreach (var hit in hits)
        {
            var hp = hit.GetComponent<HealthSystem>();
            if (hp != null) hp.TakeDamage(damage);

            var rb = hit.attachedRigidbody;
            if (rb != null)
            {
                Vector2 dir = ((Vector2)hit.transform.position - (Vector2)transform.position).normalized;
                rb.AddForce(dir * kbForce, ForceMode2D.Impulse);
            }
        }
    }

    // Called by animation event on the LAST frame of both attack clips
    public void EndAttack()
    {
        IsAttacking = false;
        anim?.SetBool("isAttacking", false);
        anim?.SetBool("isAttacking2", false);
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Vector2 origin = GetAttackOrigin();
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin, attackRadius);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(origin, attack2Radius);
    }
}
