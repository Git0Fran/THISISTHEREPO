using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;
using System.Collections;

public class SlashDamage : MonoBehaviour
{
    [SerializeField] private PlayerMovement_S _player;
    private BoxCollider2D _thisCollider;
    private float _timer = 5.0f;

    void Awake()
    {
        _thisCollider = GetComponent<BoxCollider2D>();
    }

    void Update()
    {
        if (_timer <= 0f)
        {
            Destroy(gameObject);
        }
        else
        {
            _timer -= Time.deltaTime;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
        if (enemyController)
        {
            enemyController.TakeDamage(_player.atk);
            Destroy(gameObject);
        }
    }
}