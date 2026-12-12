using Unity.Scripting.LifecycleManagement;
using UnityEngine;

public class InRangeOfBoss : MonoBehaviour
{
    [SerializeField] private BossHandler bossController;
    private PlayerMovement_S currentPlayer = null;
    private BuddyController currentBuddy = null;

    private void Update()
    {
        if (currentPlayer != null)
        {
            bossController.SetTargetAttacking = currentPlayer.gameObject;
        }
        else
        {
            bossController.SetTargetAttacking = null;
        }
        if (currentBuddy != null)
        {
            bossController.buddyController = currentBuddy;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        MainController targetLookingAt = collision.gameObject.GetComponentInParent<MainController>();
        if (currentPlayer == null)
        {
            PlayerMovement_S pc = collision.gameObject.GetComponentInParent<PlayerMovement_S>();
            BuddyController bc = collision.gameObject.GetComponentInParent<BuddyController>();
            if (pc)
            {
                currentPlayer = pc;
            }
            if (bc)
            {
                currentBuddy = bc;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (currentPlayer == collision.gameObject.GetComponentInParent<MainController>())
        {
            currentPlayer = null;
        }
    }
}
