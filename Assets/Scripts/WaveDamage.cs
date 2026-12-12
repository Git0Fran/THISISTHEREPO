using UnityEngine;

public class WaveDamage : MonoBehaviour
{
    private void OnTriggerStay2D(Collider2D collision)
    {
        MainController targetLookingAt = collision.gameObject.GetComponentInParent<MainController>();
        if (targetLookingAt != null)
        {
            BuddyController bc = collision.gameObject.GetComponentInParent<BuddyController>();
            PlayerMovement_S pc = collision.gameObject.GetComponentInParent<PlayerMovement_S>();
            if (bc)
            {
                bc.TakeDamage(15);
            }
            if (pc)
            {
                pc.Stunned(15,2);
            }
        }
    }
}
