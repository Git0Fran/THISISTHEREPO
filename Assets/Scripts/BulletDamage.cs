using Unity.VisualScripting;
using UnityEngine;

public class BulletDamage : MonoBehaviour
{
    [SerializeField] private float _damage = 15f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        MainController mainController = collision.gameObject.GetComponentInParent<MainController>();
        if (mainController && !mainController.CoolDown)
        {
            mainController.TakeDamage(_damage);
        }
    }
}
