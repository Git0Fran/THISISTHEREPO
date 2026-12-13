using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;
using System.Collections;

public class SlashDamage : MonoBehaviour
{
    [SerializeField] private PlayerMovement_S _player;
    private float _timer = 5.0f;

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
            if (_player.enemyCanvas.enabled == false) { _player.enemyCanvas.enabled = true; }
            _player.Enemy = enemyController;
            enemyController.TakeDamage(_player.Attack);
            Destroy(gameObject);
        }
    }
}