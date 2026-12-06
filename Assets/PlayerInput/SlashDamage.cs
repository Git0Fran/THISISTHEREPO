using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class SlashDamage : MonoBehaviour
{
    [SerializeField] private PlayerMovement_S _player;
    private EnemyController _currentEnemyController;
    private bool damaged = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
        if (enemyController)
        {
            if (enemyController != _currentEnemyController && damaged == false)
            {
                _currentEnemyController = enemyController;
                damaged = false;
            }
            if (damaged == false)
            {
                enemyController.TakeDamage(_player.atk);
                damaged = true;
            }
        }
    }
}
