using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement_S : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.5f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 lastDirection = Vector2.down;

    private bool isDashing;
    private Vector2 dashDirection;
    private float dashEndTime;
    private float nextDashTime;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

    }

    void FixedUpdate()
    {
        if (isDashing)
        {
            if (Time.time >= dashEndTime)
            {
                isDashing = false;
            }
            else
            {
                rb.linearVelocity = dashDirection * dashSpeed;
                return; // skip normal movement while dashing
            }
        }

        rb.linearVelocity = moveInput * moveSpeed;
    }

    public void Move(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();

        if (moveInput != Vector2.zero)
        {
            lastDirection = moveInput.normalized;
        }

    }

    public void Dash(InputAction.CallbackContext context)
    {
        // Input actions fire several phases (started, performed, canceled).
        // Only react to "performed" so one key press = one dash.
        if (!context.performed) return;

        // Block the dash if we're already dashing, or the cooldown hasn't finished
        if (isDashing || Time.time < nextDashTime) return;

        // if the player is pressing a direction, use it; otherwise use the last direction they faced.
        // (condition ? valueIfTrue : valueIfFalse is a one-line if/else)
        dashDirection = moveInput != Vector2.zero ? moveInput.normalized : lastDirection;
        isDashing = true;
        dashEndTime = Time.time + dashDuration;
        nextDashTime = Time.time + dashCooldown;
    }
}