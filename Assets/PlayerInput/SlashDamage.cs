using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;
using System.Collections;

public class SlashDamage : MonoBehaviour
{
    [SerializeField] private PlayerMovement_S _player;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
        if (enemyController)
        {
            enemyController.TakeDamage(_player.atk);
        }
    }
}
