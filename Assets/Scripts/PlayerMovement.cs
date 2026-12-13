using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEditor.PlayerSettings;

public class PlayerMovement_S : MainController
{
    // PAUSE GAME
    public bool _isPaused = false;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    private bool canMove = true;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 30f;
    [SerializeField] private float dashDuration = 0.5f;
    [SerializeField] private float dashCooldown = 0.5f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("UI")]
    [SerializeField] private TMP_Text healthDisplay;
    [SerializeField] private Slider staminaSlider;

    [Header("Enemy UI")]
    public Canvas enemyCanvas;
    [SerializeField] private Slider enemyHealthSlider;
    [SerializeField] private TMP_Text enemyName;


    [Header("Buddy")]
    [SerializeField] private BuddyController buddy;

    private Vector2 moveInput;
    private Vector2 lastDirection = Vector2.down;

    private Animator animator;

    private bool isDashing = false;
    private Vector2 dashDirection;
    private float dashEndTime;
    private float attackTimer;
    private float nextDashTime;
    private bool waitFinished = false;
    private bool isStunned = false;

    public bool IsStunned { get { return isStunned; } }

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100.0f;
    [SerializeField] private float currentStamina = 100.0f;
    public float MaxStamina { get { return maxStamina; } }
    private float staminaTimer = 0.1f;

    [Header("Attack")]
    private bool canFire = false;
    private bool inRange = false;
    private bool parried = false;
    public bool InRange { set { inRange = value; } }
    public bool Parried { get { return parried; } }
    [SerializeField] private GameObject slashWave;

    [Header("Enemy Control")]
    private EnemyController enemy;
    public EnemyController Enemy { set { enemy = value; } }

    [SerializeField] Camera playerCamera;
    [SerializeField] UnityEngine.UI.Image takeDamageScreen;

    void Start()
    {
        animator = GetComponent<Animator>();
        base.Start();
        attack = 10.0f;
        defense = 2.0f;
        staminaSlider.value = maxStamina;
        staminaSlider.minValue = 0;
        staminaSlider.maxValue = maxStamina;
    }

    void Update()
    {
        if (isStunned)
        {
            StunnedSpriteAnim();
        }
        base.Update();
        if (currentStamina < maxStamina && staminaTimer <= 0)
        {
            currentStamina++;
            staminaTimer = 0.1f;
        }
        else if (staminaTimer > 0)
        {
            staminaTimer -= Time.deltaTime;
        }
        staminaSlider.value = currentStamina;
        healthDisplay.text = $"{currentHealth}/{maxHealth}";
        if (enemy && enemy.GetDied) { enemyCanvas.enabled = false; }
        if (enemyCanvas.enabled == true)
        {
            enemyHealthSlider.minValue = 0;
            enemyHealthSlider.maxValue = enemy.MaxHealth;
            enemyHealthSlider.value = enemy.Health;
            enemyName.text = enemy.name;
        }
        else
        {
            enemyCanvas.enabled = false;
        }
    }

    void FixedUpdate()
    {
        if (_isPaused) { return; }
        if (isDashing && !isStunned)
        {
            if (Time.time >= dashEndTime)
            {
                isDashing = false;
                animator.SetBool("IsDashing", false);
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
            animator.SetBool("IsAttacking", false);
        }

        if (!canMove)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveInput * moveSpeed;
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage);
        StartCoroutine(DamageAnim());
    }

    public IEnumerator DamageAnim()
    {
        UnityEngine.Color orgScreenColor = takeDamageScreen.color;
        Vector3 orgPosCam = playerCamera.transform.position;

        // disables being damaged
        DamagedSpriteAnim();

        // lambda function to turn off color
        System.Action<UnityEngine.Color> turnOffScreen = (pos) =>
        {
            takeDamageScreen.color = orgScreenColor;
        };
        playerCamera.transform.DOShakePosition(0.05f, new Vector3(1.0f, 0f, 0f), 1);
        StartCoroutine(Wait<UnityEngine.Color>(0.2f, turnOffScreen, orgScreenColor));

        // start the wait
        yield return new WaitForSeconds(1);

        // end of function
        cooldown = false;
        isTakingDamage = false;
        playerCamera.transform.position = orgPosCam;
    }

    public override void Died()
    {
        base.Died();
    }

    public void Stunned(float damage, float duration)
    {
        if (cooldown) { return; }
        float finalDamage = damage - defense;
        if (finalDamage <= 0) { finalDamage = 0; }
        if (currentHealth <= finalDamage) { currentHealth = 0; Died(); }
        else { currentHealth -= finalDamage; }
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
        yield return new WaitForSeconds(duration);
        action(value);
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

        animator.SetBool("isWalking", moveInput != Vector2.zero);

        animator.SetFloat("InputX", moveInput.x);
        animator.SetFloat("InputY", moveInput.y);

        // Only update the last facing direction while moving
        if (moveInput != Vector2.zero)
        {
            lastDirection = moveInput.normalized;

            animator.SetFloat("LatestInputX", lastDirection.x);
            animator.SetFloat("LatestInputY", lastDirection.y);
        }
    }

    public void Dash(InputAction.CallbackContext context)
    {
        // Input actions fire several phases (started, performed, canceled).
        // Only react to "performed" so one key press = one dash.
        if (!context.performed) return;

        // Block the dash if we're already dashing, or the cooldown hasn't finished
        if (isDashing || Time.time < nextDashTime) return;

        if (currentStamina < 10f) { return; }

        // if the player is pressing a direction, use it; otherwise use the last direction they faced.
        // (condition ? valueIfTrue : valueIfFalse is a one-line if/else)
        currentStamina -= 10f;
        dashDirection = moveInput != Vector2.zero ? moveInput.normalized : lastDirection;
        animator.SetBool("IsDashing", true);
        isDashing = true;
        dashEndTime = Time.time + dashDuration;
        nextDashTime = Time.time + dashCooldown;
    }

    public void Fire(InputAction.CallbackContext context)
    {
        if (canFire && !isStunned)
        {
            if (currentStamina < 10f) { return; }
            currentStamina -= 10f;
            Debug.Log(moveInput.x);
            // set can fire to false and wait the attack timer
            canFire = !canFire;
            attackTimer = 1.0f;
            animator.SetBool("IsAttacking", true);
            // play animation here
            System.Action enemyTakeDamage = () =>
            {
                if (inRange)
                {
                    enemy.TakeDamage(attack);
                    if (!enemyCanvas.enabled) { enemyCanvas.enabled = true; }
                    Debug.Log("hit enemy");
                }
            };
            StartCoroutine(Wait(0.5f, enemyTakeDamage));
        }
    }

    public void SetAllStats(float _attack, float _defense, float _stamina)
    {
        _isPaused = false;
        attack = _attack;
        defense = _defense;
        maxStamina = _stamina;
    }

    public void ReviveBuddy(InputAction.CallbackContext context)
    {
        if (buddy && !isStunned && buddy.ReviveCanvas.enabled == true)
        {
            buddy.SetGetHealth = 10;
        }
    }

    public void Slash(InputAction.CallbackContext context)
    {
        if (canFire && !isStunned)
        {
            if (currentStamina < 15f) { return; }
            currentStamina -= 15f;
            // set can fire to false and wait the attack timer
            canFire = !canFire;
            attackTimer = .5f;
            // play animation here
            GameObject cloneSlash = Instantiate(slashWave, transform.position, Quaternion.identity);
            cloneSlash.SetActive(true);
            Rigidbody2D rbSlash = cloneSlash.GetComponent<Rigidbody2D>();
            rbSlash.linearVelocity = lastDirection * 10f;
            // destory object in this script or in the collider script?
            //StartCoroutine(Wait(1, destroyObject));
        }
    }

    public void Parry(InputAction.CallbackContext context)
    {
        if (canFire && !isStunned)
        {
            // set can fire to false and wait the attack timer
            canFire = !canFire;
            attackTimer = .7f;
            //ParryAttack(0.2f);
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
        Vector3 pos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        pos.z = 0.0f;
        buddy.TraveledLocation = pos;
        buddy.buddyState = BuddyController.BuddyState.Traveled;
    }

    public IEnumerator ParryAttack(float duration)
    {
        parried = true;
        yield return new WaitForSeconds(duration);
        parried = false;
    }
}