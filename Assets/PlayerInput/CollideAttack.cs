using System.Runtime.CompilerServices;
using UnityEngine;

public class CollideAttack : MonoBehaviour
{

    public void OnCollisionEnter2D(Collision2D collision)
    {
        GameObject player = collision.gameObject;
        PlayerMovement_S playerM = player.GetComponent<PlayerMovement_S>();
        if (playerM)
        {
            playerM.Stunned(15, 2.0f);
        }
    }
}
