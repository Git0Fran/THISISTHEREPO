using UnityEngine;
using UnityEngine.AI;

public class BuddyController : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float acceleration = 50f;

    private NavMeshAgent agent;
    private Rigidbody2D rb;

    private Vector3 traveledLocation = new Vector3(0f,0f,0f);
    private Vector3 attackLocation = new Vector3(0f,0f,0f);

    public Vector3 TraveledLocation { set { traveledLocation = value; } }

    public enum BuddyState
    {
        OnPlayer,
        Traveled,
        Attackable,
    }

    public BuddyState buddyState;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        rb = GetComponent<Rigidbody2D>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.updatePosition = false; // Rigidbody moves body
        InvokeRepeating(nameof(UpdateDestination), 0f, 0.2f);
        buddyState = BuddyState.Attackable;
    }

    void UpdateDestination()
    {
        if (player != null && agent.isOnNavMesh)
        {
            if (buddyState == BuddyState.OnPlayer)
            {
                Vector3 targetPos = player.position + new Vector3(-2f, 1.7f, 0f);
                agent.SetDestination(targetPos);
            }
            else if (buddyState == BuddyState.Traveled)
            {
                agent.SetDestination(traveledLocation);
            }
        }
    }

    void FixedUpdate()
    {
        agent.nextPosition = rb.position; // keep agent in sync with the real body
        Vector2 desired = agent.desiredVelocity;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desired, acceleration * Time.fixedDeltaTime);
        if (buddyState == BuddyState.Traveled && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            buddyState = BuddyState.Attackable;
        }
    }

    public void AttackEnemy(GameObject enemy)
    {
        EnemyController enemyController = enemy.GetComponent<EnemyController>();
        if (enemyController)
        {
            Debug.Log("attacking enemy");
            Vector3 enemyPos = enemy.transform.position;
            float radius = enemyController.AttackRadius.radius;
            Vector3 dir = (enemy.transform.position - transform.position).normalized;
            Vector3 targetPos = transform.position + dir * radius;
            attackLocation = targetPos;
            agent.SetDestination(attackLocation);
        }
    }
}
