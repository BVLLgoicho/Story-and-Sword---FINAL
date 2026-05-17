using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ShamanProjectile : MonoBehaviour
{
    [Header("Stats")]
    public float triggerRadius = 0.4f;
    public float explosionRadius = 0.6f;
    public float explosionDuration = 0.5f;
    public float lifetime = 6f;

    [Header("References")]
    public Animator animator;

    private float damage;
    private float speed;
    private LayerMask targetLayer;
    private AudioClip hitSound;
    private Vector2 direction;
    private Rigidbody2D rb;
    private bool hasHit;
    private Transform playerTarget;

    public void Initialize(Vector2 dir, float dmg, float spd, LayerMask targets, AudioClip hitSfx, Transform player)
    {
        direction = dir.normalized;
        damage = dmg;
        speed = spd;
        targetLayer = targets;
        hitSound = hitSfx;
        playerTarget = player;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = dir.x < 0;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        if (animator == null) animator = GetComponent<Animator>();
    }

    void Start()
    {
        rb.linearVelocity = direction * speed;
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (hasHit || playerTarget == null) return;
        if (Vector2.Distance(transform.position, playerTarget.position) <= triggerRadius)
        {
            hasHit = true;
            StartCoroutine(ExplodeAndDestroy());
        }
    }

    // Called by animation event on the Explosion clip at the impact frame
    public void DealDamage()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius, targetLayer);
        foreach (var hit in hits)
        {
            var hp = hit.GetComponent<HealthSystem>();
            if (hp != null && hp.isPlayer)
                hp.TakeDamage(damage);
        }
        AudioManager.Instance?.PlaySFX(hitSound);
    }

    IEnumerator ExplodeAndDestroy()
    {
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        if (playerTarget != null)
            transform.position = playerTarget.position;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.sortingOrder = 100;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (animator != null)
            animator.SetTrigger("Explode");

        yield return new WaitForSeconds(explosionDuration);
        Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, triggerRadius);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
