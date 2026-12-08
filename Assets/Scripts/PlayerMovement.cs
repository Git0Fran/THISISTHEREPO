using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEditor.PlayerSettings;

public class PlayerMovement_S : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    private bool canMove = true;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 15f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.5f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Player Health")]
    [SerializeField] private float maxHealth = 100.0f;
    [SerializeField] private float currentHealth = 100.0f;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text healthDisplay;


    [Header("Buddy")]
    [SerializeField] private BuddyController buddy;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 lastDirection = Vector2.down;

    private bool isDashing = false;
    private Vector2 dashDirection;
    private float dashEndTime;
    private float attackTimer;
    private float nextDashTime;
    private bool waitFinished = false;
    private bool isTakingDamage = false;
    private bool isStunned = false;

    public bool IsTakingDamage { get { return isTakingDamage; } }
    public bool IsStunned { get { return isStunned; } }

    [Header("Attack")]
    private bool canFire = false;
    private bool inRange = false;
    private bool parried = false;
    public bool InRange { set { inRange = value; } }
    public bool Parried { get { return parried; } }
    public float atk = 10.0f;
    [SerializeField] private GameObject slashWave;

    [Header("Enemy Control")]
    private EnemyController enemy;
    public EnemyController Enemy { set { enemy = value; } }

    private bool cooldown = false;

    public bool CoolDown {  get { return cooldown; } }

    [SerializeField] Camera playerCamera;
    [SerializeField] UnityEngine.UI.Image takeDamageScreen;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        healthSlider.value = maxHealth;
        healthSlider.minValue = 0;
        healthSlider.maxValue = maxHealth;
    }

    void Update()
    {
        if (isStunned)
        {
            StunnedSpriteAnim();
        }
        healthSlider.value = currentHealth;
        healthDisplay.text = $"{currentHealth}/{maxHealth}";
    }

    void FixedUpdate()
    {
        if (isDashing && !isStunned)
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

        //if (canFire && !isStunned)
        //{
        //}
        if (attackTimer > 0)
        {
            attackTimer -= Time.deltaTime;
        }
        if (!canFire && attackTimer <= 0)
        {
            canFire = true;
        }

        if (!canMove)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveInput * moveSpeed;
    }

    public IEnumerator TakeDamage(float damage)
    {
        if (currentHealth <= damage) { currentHealth = 0; PlayerDied(); }
        else { currentHealth -= damage; }
        UnityEngine.Color orgScreenColor = takeDamageScreen.color;
        Vector3 orgPosCam = playerCamera.transform.position;

        // disables being damaged
        cooldown = true;
        isTakingDamage = true;
        DamagedSpriteAnim();

        // lambda function to turn off color
        System.Action<UnityEngine.Color> turnOffScreen = (pos) =>
        {
            takeDamageScreen.color = orgScreenColor;
        };
        playerCamera.transform.DOShakePosition(0.05f, new Vector3(1.0f, 0f, 0f), 1);
        StartCoroutine(Wait<UnityEngine.Color>(0.2f, turnOffScreen, orgScreenColor));

        // start the wait
        Debug.Log("Started the real wait");
        yield return new WaitForSeconds(1);
        Debug.Log("Ended the real wait");

        // end of function
        Debug.Log("Can take damage now");
        cooldown = false;
        isTakingDamage = false;
        playerCamera.transform.position = orgPosCam;
    }

    public void PlayerDied()
    {

    }

    public void Stunned(float damage, float duration)
    {
        if (cooldown) { return; }
        if (currentHealth <= damage) { currentHealth = 0; PlayerDied(); }
        else { currentHealth -= damage; }
        canMove = false;
        cooldown = true;
        UnityEngine.Color orgColor = new UnityEngine.Color(1f, 1f, 1f, 1f);
        isStunned = true;
        bool canTakeDamage = true;
        System.Action coolDownAction = () =>
        {
            cooldown = false;
        };
        System.Action<UnityEngine.Color> enableMovement = (UnityEngine.Color color) =>
        {
            canMove = true;
            isStunned = false;
            spriteRenderer.color = color;
            StartCoroutine(Wait(1, coolDownAction));
        };
        StartCoroutine(Wait<UnityEngine.Color>(1.0f, enableMovement, orgColor));
    }

    public IEnumerator Wait<T>(float duration, System.Action<T> action, T value)
    {
        Debug.Log("Started wait");
        yield return new WaitForSeconds(duration);
        action(value);
        Debug.Log("Ended wait");
    }

    public IEnumerator Wait(float duration, System.Action action)
    {
        yield return new WaitForSeconds(duration);
        action();
    }

    public void DamagedSpriteAnim()
    {
        UnityEngine.Color color = new UnityEngine.Color(1f, 0f, 0f, 0f);

        color.a = Mathf.PingPong(Time.time * 5f, 0.6f);

        takeDamageScreen.color = color;
    }
    public void StunnedSpriteAnim()
    {
        UnityEngine.Color color = spriteRenderer.color;

        color.a = Mathf.PingPong(Time.time * 10f, 1f);

        spriteRenderer.color = color;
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

    public void Fire(InputAction.CallbackContext context)
    {
        if (canFire && !isStunned)
        {
            // set can fire to false and wait the attack timer
            canFire = !canFire;
            attackTimer = .5f;
            // play animation here
            if (inRange) { enemy.TakeDamage(atk); }
        }
    }

    public void Slash(InputAction.CallbackContext context)
    {
        if (canFire && !isStunned)
        {
            // set can fire to false and wait the attack timer
            canFire = !canFire;
            attackTimer = .5f;
            // play animation here
            GameObject cloneSlash = Instantiate(slashWave, transform.position, Quaternion.identity);
            cloneSlash.SetActive(true);
            Rigidbody2D rbSlash = cloneSlash.GetComponent<Rigidbody2D>();
            rbSlash.linearVelocity = lastDirection * 10f;
        }
    }

    public void Parry(InputAction.CallbackContext context)
    {
        if (canFire)
        {
            // set can fire to false and wait the attack timer
            canFire = !canFire;
            attackTimer = .7f;
            Parry(0.2f);
            // same animation as basic attack
            // code to see bullets are inside the player.
        }
    }

    public void CallBuddy(InputAction.CallbackContext context)
    {
        buddy.TraveledLocation = new Vector3(0f, 0f, 0f);
        buddy.buddyState = BuddyController.BuddyState.OnPlayer;
    }

    public void SendBuddy(InputAction.CallbackContext context)
    {
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        buddy.TraveledLocation = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        buddy.buddyState = BuddyController.BuddyState.Traveled;
    }

    public IEnumerator Parry(float duration)
    {
        parried = true;
        yield return new WaitForSeconds(duration);
        parried = false;
    }
}