using UnityEngine;
using UnityEngine.AI;

public class Wanderer : MonoBehaviour
{
    [SerializeField] public float wanderRadius = 8f;
    [SerializeField] public float minWait = 1f;
    [SerializeField] public float maxWait = 4f;

    NavMeshAgent agent;
    float waitTimer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        PickNewDestination();
    }

    void Update()
    {
        if (!agent.isOnNavMesh) return;

        // Arrived?
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
                PickNewDestination();
        }
    }

    void PickNewDestination()
    {
        Vector3 randomPoint = transform.position + (Vector3)(Random.insideUnitCircle * wanderRadius);

        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);

        waitTimer = Random.Range(minWait, maxWait);
    }
}