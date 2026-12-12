using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class PatrolChase : MonoBehaviour
{
    public Transform player;
    public List<Transform> waypoints;

    public float detectRadius = 5f;
    public float loseRadius = 8f;
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3.5f;
    public float waitAtWaypoint = 1.5f;



    enum State { Patrol, Chase }
    State state = State.Patrol;





    NavMeshAgent agent;
    List<Vector3> patrolPoints = new List<Vector3>();
    int index;
    float waitTimer;
    //-------------------------------------------------------------------------
    //-------------------------------------------------------------------------
    //-------------------------------------------------------------------------



    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.speed = patrolSpeed;

        if (player == null)
        {
            GameObject ply = GameObject.FindWithTag("Player");
            if (ply != null) player = ply.transform;
        }

        // Save the waypoint positions as coordinates so it doesn't matter that the waypoints are children of this object.
        foreach (Transform wp in waypoints)
        {
            Vector3 point = wp.position;

            // Snap to the nearest valid NavMesh spot
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                point = hit.position;
            }


            patrolPoints.Add(point);
        }

        GoToWaypoint();
    }



    //-------------------------------------------------------------------------
    void Update()
    {
        if (!agent.isOnNavMesh || player == null) return;

        float dist = Vector2.Distance(transform.position, player.position);

        if (state == State.Patrol)
        {
            if (dist <= detectRadius)
            {
                state = State.Chase;
                agent.speed = chaseSpeed;
            }
            else
            {
                Patrol();
            }
        }
        else // CHASE PART
        {
            if (dist > loseRadius)
            {
                state = State.Patrol;
                agent.speed = patrolSpeed;
                GoToWaypoint();
            }
            else
            {
                agent.SetDestination(player.position);
            }
        }
    }

    //-------------------------------------------------------------------------
    void Patrol()
    {
        if (patrolPoints.Count == 0) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {


            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                index = (index + 1) % patrolPoints.Count;
                GoToWaypoint();
            }
        }
    }
    //-------------------------------------------------------------------------
    void GoToWaypoint()
    {
        if (patrolPoints.Count == 0) return;

        agent.SetDestination(patrolPoints[index]);

        waitTimer = waitAtWaypoint;
    }


    //-------------------------------------------------------------------------


    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseRadius);
    }
}