using UnityEngine;
using UnityEngine.AI;

public class AiFollowBehavior : MonoBehaviour
{
    public Transform player;
    public float acceleration = 20f;

    NavMeshAgent agent;
    Rigidbody2D rb;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody2D>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.updatePosition = false; // Rigidbody moves body
        InvokeRepeating(nameof(UpdateDestination), 0f, 0.2f);
    }

    void UpdateDestination()
    {
        if (player != null && agent.isOnNavMesh)
            agent.SetDestination(player.position);
    }

    void FixedUpdate()
    {
        agent.nextPosition = rb.position; // keep agent in sync with the real body
        Vector2 desired = agent.desiredVelocity;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desired, acceleration * Time.fixedDeltaTime);
    }
}