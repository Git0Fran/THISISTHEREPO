using UnityEngine;

public class InRangeOfBoss : MonoBehaviour
{
    [SerializeField] private BossHandler bossController;
    private MainController currentTarget = null;

    private void Update()
    {
        if (currentTarget != null)
        {
            bossController.SetTargetAttacking = currentTarget.gameObject;
        }
        else
        {
            bossController.SetTargetAttacking = null;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        MainController targetLookingAt = collision.gameObject.GetComponentInParent<MainController>();
        if (currentTarget == null)
        {
            PlayerMovement_S pc = collision.gameObject.GetComponentInParent<PlayerMovement_S>();
            if (pc)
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
