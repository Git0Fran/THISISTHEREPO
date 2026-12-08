using Unity.VisualScripting;
using UnityEngine;

public class InRangeOfBuddy : MonoBehaviour
{
    [SerializeField] private BuddyController buddyController;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
        if (enemyController && buddyController.buddyState == BuddyController.BuddyState.Attackable)
        {
            Debug.Log("Found Enemy");
            buddyController.AttackEnemy(collision.gameObject);
        }
    }
}