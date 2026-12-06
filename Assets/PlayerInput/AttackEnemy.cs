using Unity.VisualScripting;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class AttackEnemy : MonoBehaviour
{
    [SerializeField] private PlayerMovement_S _player;
    private EnemyController _currentEnemyController;

    private void Awake()
    {
        _currentEnemyController = GetComponent<EnemyController>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyController enemyController = collision.gameObject.GetComponent<EnemyController>();
        if (enemyController)
        {
            _player.InRange = true;
            if (enemyController != _currentEnemyController)
            {
                _player.Enemy = enemyController;
            }
            return;
        }
        //if (collision.GetComponent<>(Bullet) && _player.Parried)
        //{
        //  Destroy(collision.gameObject);
        //}
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        _player.InRange = false;
    }
}
