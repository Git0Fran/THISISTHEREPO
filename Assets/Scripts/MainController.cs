using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using Unity.VisualScripting;

public class MainController : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] protected float maxHealth = 100.0f;
    [SerializeField] protected float currentHealth = 100.0f;
    [SerializeField] protected Slider healthSlider;

    [SerializeField] protected float damage = 0.0f;

    protected Rigidbody2D rb;
    protected bool cooldown = false;
    public bool CoolDown { get { return cooldown; } }

    protected bool isTakingDamage = false;
    public bool IsTakingDamage { get { return isTakingDamage; } }

    public virtual void Died()
    {
    }

    public virtual void TakeDamage(float damage)
    {
        if (currentHealth <= damage) { Debug.Log("Buddy Take damage"); currentHealth = 0; Died(); }
        else { currentHealth -= damage; }

        cooldown = true;
        isTakingDamage = true;
    }

    protected void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        healthSlider.value = maxHealth;
        healthSlider.minValue = 0;
        healthSlider.maxValue = maxHealth;
    }

    protected void Update()
    {
        healthSlider.value = currentHealth;
    }
}
