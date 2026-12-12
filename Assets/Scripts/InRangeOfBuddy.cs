using Unity.VisualScripting;
using UnityEngine;

public class InRangeOfBuddy : MonoBehaviour
{
    [SerializeField] private BuddyController buddyController;
    [SerializeField] private CircleCollider2D trigger;
    private EnemyController currentEnemy = null;
    private GameObject currentTarget = null;

    private void Update()
    {
        if (buddyController.buddyState == BuddyController.BuddyState.Traveled || buddyController.buddyState == BuddyController.BuddyState.OnPlayer)
        {
            currentEnemy = null;
            buddyController.AttackLocation = gameObject.transform.position;
        }
        else if (buddyController.buddyState == BuddyController.BuddyState.Attackable)
        {
            if (currentEnemy != null)
            {
                buddyController.AttackEnemy(currentTarget);
            }
        }
    }
    
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (buddyController.buddyState == BuddyController.BuddyState.Attackable)
        {
            Debug.Log("colliding with " + collision);
            EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
            //Debug.Log("Current Enemy: " + currentEnemy);
            //Debug.Log("Enemy Controller: " + enemyController);
            //Debug.Log("What its touching: " + collision);
            if (currentEnemy == null && enemyController != null)
            {
                currentEnemy = enemyController;
                currentTarget = collision.gameObject;
                buddyController.MoveToEnemy(collision.gameObject);
            }
        }
        PlayerMovement_S playerController = collision.GetComponentInParent<PlayerMovement_S>();
        if (playerController && buddyController.SetGetHealth <= 0)
        {
            buddyController.ReviveCanvas.enabled = true;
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
        PlayerMovement_S playerController = collision.GetComponentInParent<PlayerMovement_S>();
        if (playerController)
        {
            buddyController.ReviveCanvas.enabled = false;
        }
    }
}