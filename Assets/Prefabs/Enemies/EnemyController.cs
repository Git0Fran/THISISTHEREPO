using System.Reflection.Metadata.Ecma335;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyController : MonoBehaviour
{
    [Header("Basic Stats")]
    [SerializeField] protected float _health;
    [SerializeField] protected float _maxHealth;
    public bool _takingDamage = false;
    public bool _isImmuneToDamage = false;
    protected float _takeDamageCount = 0.1f;
    //[SerializeField] protected string _name;
    public float Health { get { return _health; } }
    public float MaxHealth { get { return _maxHealth; } }

    [SerializeField] private CircleCollider2D attackRadius;
    public CircleCollider2D AttackRadius { get { return attackRadius; } }

    protected bool died = false;

    public bool GetDied { get { return died; } }

    [Header("Player")]
    protected GameObject _targetAttacking = null;
    protected MainController _mController;

    public GameObject SetTargetAttacking { set { _targetAttacking = value; } }

    public void TakeDamage(float damage)
    {
        if (_takingDamage == false && _isImmuneToDamage == false) { _health -= damage; _takingDamage = true; _takeDamageCount = 0.1f; }
    }

    protected void Update()
    {
        if (_targetAttacking != null)
        {
            _mController = _targetAttacking.GetComponent<MainController>();
        }
        if (_health <= 0)
        {
            Died();
        }
        if (_takeDamageCount <= 0) { _takingDamage = false; }
        else { _takeDamageCount -= Time.deltaTime; }
    }

    protected virtual void Died() { }
}
