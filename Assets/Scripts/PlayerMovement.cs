using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5;
    public int facingDirection = 1;
    public Rigidbody2D rb;
    public Animator anim;

    [Header("Audio")]
    public AudioClip footstepSound;
    public float footstepInterval = 0.35f;

    public bool MovementLocked { get; set; }

    private float footstepTimer;

    void FixedUpdate()
    {
        if (MovementLocked)
        {
            rb.linearVelocity = Vector2.zero;
            anim.SetFloat("horizontal", 0f);
            anim.SetFloat("vertical", 0f);
            footstepTimer = 0f;
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical   = Input.GetAxisRaw("Vertical");

        if (horizontal != 0) vertical   = 0;
        else if (vertical != 0) horizontal = 0;

        if (horizontal > 0 && transform.localScale.x < 0 ||
            horizontal < 0 && transform.localScale.x > 0)
        {
            Flip();
        }

        anim.SetFloat("horizontal", Mathf.Abs(horizontal));
        anim.SetFloat("vertical",   Mathf.Abs(vertical));
        rb.linearVelocity = new Vector2(horizontal, vertical) * speed;

        bool isMoving = horizontal != 0 || vertical != 0;
        if (isMoving)
        {
            footstepTimer -= Time.fixedDeltaTime;
            if (footstepTimer <= 0f)
            {
                AudioManager.Instance?.PlaySFX(footstepSound);
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            footstepTimer = 0f;
        }
    }

    void Flip()
    {
        facingDirection *= -1;
        transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);
    }
}
