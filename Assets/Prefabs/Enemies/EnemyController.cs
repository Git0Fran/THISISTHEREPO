using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyController : MonoBehaviour
{
    [Header("Basic Stats")]
    [SerializeField] protected float _health;
    [SerializeField] protected float _maxHealth;
    public bool _takingDamage = false;
    protected float _takeDamageCount = 0.5f;
    //[SerializeField] protected string _name;
    public float Health { get { return _health; } }

    [SerializeField] private CircleCollider2D attackRadius;
    public CircleCollider2D AttackRadius { get { return attackRadius; } }

    protected bool died = false;

    [Header("Player")]
    [SerializeField] protected GameObject _playerAttacking;
    protected PlayerMovement_S _playerM;

    [Header("UI")]
    [SerializeField] protected Slider _healthSlider;
    [SerializeField] protected TMP_Text _healthDisplay;
    [SerializeField] protected Canvas _healthCanvas;

    protected void Awake()
    {
        _playerM = _playerAttacking.GetComponent<PlayerMovement_S>();
        _healthSlider.maxValue = _maxHealth;
        _healthSlider.minValue = 0;
    }

    public void TakeDamage(float damage)
    {
        if (_takingDamage == false) { Debug.Log("Taking damage"); _health -= damage; _takingDamage = true; _takeDamageCount = 0.5f; }
    }

    protected void Update()
    {
        if (_health <= 0)
        {
            Died();
        }
        if (_takeDamageCount <= 0) { _takingDamage = false; }
        else { _takeDamageCount -= Time.deltaTime; }
        _healthSlider.value = _health;
        _healthDisplay.text = $"{_health}/{_maxHealth}";
    }

    protected virtual void Died() { }
}
