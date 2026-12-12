using System;
using UnityEngine;

public class BulletDamageBuddy : MonoBehaviour
{
    [SerializeField] private float _damage = 1.0f;
    [SerializeField] private PlayerMovement_S _player;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        EnemyController enemyController = collision.GetComponentInParent<EnemyController>();
        Debug.Log(enemyController);
        if (enemyController && !enemyController._takingDamage)
        {
            enemyController.TakeDamage(_damage);
            if (_player.enemyCanvas.enabled != true) { _player.enemyCanvas.enabled = true; }
            _player.Enemy = enemyController;
            if (gameObject.GetComponent<SpriteRenderer>())
            {
                Destroy(gameObject.GetComponent<SpriteRenderer>());
            }
            Destroy(this);
        }
    }
}
