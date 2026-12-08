using Unity.VisualScripting;
using UnityEngine;

public class BulletDamage : MonoBehaviour
{
    [SerializeField] private float _damage = 15f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerMovement_S playerController = collision.GetComponentInParent<PlayerMovement_S>();
        if (playerController && !playerController.CoolDown)
        {
            Debug.Log("Ran damage");
            StartCoroutine(playerController.TakeDamage(_damage));
        }
    }
}
