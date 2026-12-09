using Unity.VisualScripting;
using UnityEngine;

public class InRangeOfBuddy : MonoBehaviour
{
    [SerializeField] private BuddyController buddyController;
    [SerializeField] private CircleCollider2D trigger;
    private EnemyController currentEnemy = null;

    private void Update()
    {
        if (buddyController.buddyState == BuddyController.BuddyState.Traveled || buddyController.buddyState == BuddyController.BuddyState.OnPlayer)
        {
            trigger.enabled = false;
            currentEnemy = null;
            buddyController.AttackLocation = gameObject.transform.position;
        }
        else if (buddyController.buddyState == BuddyController.BuddyState.Attackable)
        {
            trigger.enabled = true;
            if (currentEnemy != null)
            {
                buddyController.AttackEnemy(currentEnemy.gameObject);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (buddyController.buddyState == BuddyController.BuddyState.Attackable)
        {
            EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
            if (currentEnemy == null)
            {
                currentEnemy = enemyController;
                buddyController.MoveToEnemy(collision.gameObject);
            }
            else if (currentEnemy == enemyController)
            {
                buddyController.MoveToEnemy(collision.gameObject);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
        if (buddyController.buddyState == BuddyController.BuddyState.Attackable)
        {
            if (currentEnemy == enemyController)
            {
                buddyController.MoveToEnemy(collision.gameObject);
            }
        }
    }
}