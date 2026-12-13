using UnityEngine;

public class CollideWithAttackablePlayer : MonoBehaviour
{
    [SerializeField] private ArcherEnemy enemyController;
    private MainController currentTarget = null;

    private void Update()
    {
        if (currentTarget != null)
        {
            enemyController.player = currentTarget.gameObject.transform;
        }
        else
        {
            enemyController.player = null;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        MainController targetLookingAt = collision.GetComponentInParent<MainController>();
        if (currentTarget == null)
        {
            BuddyController bc = collision.GetComponentInParent<BuddyController>();
            Debug.Log(bc);
            if (bc)
            {
                Debug.Log(bc.buddyState);
                if (bc.buddyState == BuddyController.BuddyState.Traveled || bc.buddyState == BuddyController.BuddyState.Attackable)
                {
                    Debug.Log("Buddy set as current target");
                    currentTarget = targetLookingAt;
                }
            }
            else if (!bc)
            {
                currentTarget = targetLookingAt;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (currentTarget == collision.gameObject.GetComponentInParent<MainController>())
        {
            currentTarget = null;
        }
    }
}