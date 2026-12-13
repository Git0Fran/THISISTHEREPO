using DG.Tweening;
using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class ArcherEnemy : EnemyController
{
    public Transform player;
    public List<Transform> waypoints;
    [SerializeField] private GameObject bullet;

    private Animator animator;

    public float detectRadius = 20f;
    public float loseRadius = 20f;
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3.5f;
    public float waitAtWaypoint = 1.5f;
    public float minRange = 3f;
    public float maxRange = 10f; // the acceptable distance the player can be in
    float stopDistance = 5f; // change according to how far you want the enemy to be against the player
    private float attackTimer = 3.0f;
    private float bulletTimer = 1.0f;

    enum State { Patrol, Chase, Attack }
    State state = State.Patrol;

    NavMeshAgent agent;
    private Rigidbody2D rb;
    List<Vector3> patrolPoints = new List<Vector3>();
    int index;
    float waitTimer;
    //-------------------------------------------------------------------------
    //-------------------------------------------------------------------------
    //-------------------------------------------------------------------------

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.speed = patrolSpeed;
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        name = "Bug #1";

        //if (player == null)
        //{
        //    GameObject ply = GameObject.FindWithTag("Player");
        //    if (ply != null) player = ply.transform;
        //}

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
        if (!agent.isOnNavMesh || died) return;
        base.Update();

        if (_health <= 0) { return; }

        Vector2 velocity = agent.velocity;
        float speed = velocity.sqrMagnitude;

        if (speed > 0)
        {
            animator.SetBool("IsMoving", true);
        }
        else
        {
            animator.SetBool("IsMoving", false);
        }

        if (state == State.Patrol && player == null)
        {
            Patrol();
        }
        if (player)
        {
            _targetAttacking = player.gameObject;
            float dist = Vector2.Distance(transform.position, player.position);
            Vector3 dir = (transform.position - player.position).normalized;
            Vector3 targetPos = player.position + dir * stopDistance;
            if (state == State.Patrol)
            {
                if (dist <= detectRadius)
                {
                    state = State.Chase;
                    agent.speed = chaseSpeed;
                    AttackPlayer();
                }
                else
                {
                    Patrol();
                }
            }
            else if (state == State.Chase) // CHASE PART
            {
                if (dist > loseRadius)
                {
                    state = State.Patrol;
                    agent.speed = patrolSpeed;
                    GoToWaypoint();
                }
                else
                {
                    agent.SetDestination(targetPos);
                    state = State.Attack;
                }
            }
            else if (state == State.Attack)
            {
                if (attackTimer <= 0)
                {
                    if (dist < minRange)
                    {
                        // too close
                        state = State.Chase;
                    }
                    else if (dist > maxRange)
                    {
                        // too far
                        state = State.Chase;
                    }
                    else
                    {
                        // perfect range
                        AttackPlayer();
                    }
                    attackTimer = 3.0f;
                }
                else
                {
                    attackTimer -= Time.deltaTime;
                    AttackPlayer();
                }
            }
        }
        else
        {
            Patrol();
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

    void AttackPlayer()
    {
        if (bulletTimer <= 0)
        {
            float dist = Vector2.Distance(transform.position, player.position);
            if (dist > maxRange) { return; }
            Vector3 shootLocation = _targetAttacking.transform.position;
            GameObject cloneBullet = Instantiate(bullet, transform.position, Quaternion.identity);
            MeshRenderer sr = cloneBullet.GetComponent<MeshRenderer>();
            cloneBullet.SetActive(true);
            cloneBullet.transform.DOMove(shootLocation, 0.7f).OnComplete(() =>
            {
                Destroy(cloneBullet);
                //Destroy(sr);
                //Wait(3f, cloneBullet);
            });
            bulletTimer = 1.0f;
        }
        else
        {
            bulletTimer -= Time.deltaTime;
        }
    }

    IEnumerator Wait(float time, GameObject gameObject)
    {
        yield return new WaitForSeconds(time);
        died = true;
        yield return new WaitForSeconds(Time.deltaTime);
        Destroy(gameObject);
    }

    protected override void Died()
    {
        StartCoroutine(Wait(3f, gameObject));
    }
}
