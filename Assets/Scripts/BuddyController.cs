using DG.Tweening;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class BuddyController : MainController
{
    [SerializeField] private Transform player;
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private CircleCollider2D buddyCollider;
    [SerializeField] private GameObject bullet;
    private float bulletTimer = 1.0f;

    public float maxRange = 6f; // the acceptable distance the player can be in

    private NavMeshAgent agent;

    private bool hasArrived = false;

    private Vector3 traveledLocation = new Vector3(0f, 0f, 0f);
    private Vector3 attackLocation = new Vector3(0f, 0f, 0f);

    public Vector3 TraveledLocation { set { traveledLocation = value; } }
    public Vector3 AttackLocation { set { attackLocation = value; } }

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
        buddyState = BuddyState.OnPlayer;
        maxRange = buddyCollider.radius;
        base.Start();
    }

    void Update()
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
            else if (buddyState == BuddyState.Attackable)
            {
                agent.SetDestination(attackLocation);
            }
        }
    }

    void FixedUpdate()
    {
        base.Update();
        agent.nextPosition = rb.position; // keep agent in sync with the real body
        Vector2 desired = agent.desiredVelocity;
        if (!agent.pathPending && agent.hasPath && agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.1f))
        {
            if (!hasArrived)
            {
                hasArrived = true;
                agent.isStopped = true;
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            hasArrived = false;
            agent.isStopped = false;
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desired, acceleration * Time.fixedDeltaTime);
        }
        if (buddyState == BuddyState.Traveled && hasArrived)
        {
            Debug.Log("Attackable now with traveld and hasArrived true");
            buddyState = BuddyState.Attackable;
        }
    }

    public void AttackEnemy(GameObject enemy)
    {
        if (hasArrived)
        {
            Debug.Log("attacking enemy with bullet");
            if (bulletTimer <= 0)
            {
                float dist = Vector2.Distance(transform.position, player.position);
                if (dist > maxRange) { return; }
                Vector3 shootLocation = enemy.transform.position;
                GameObject cloneBullet = Instantiate(bullet, transform.position, Quaternion.identity);
                MeshRenderer sr = cloneBullet.GetComponent<MeshRenderer>();
                cloneBullet.SetActive(true);
                cloneBullet.transform.DOMove(shootLocation, 0.5f).OnComplete(() =>
                {
                    Destroy(sr);
                    BulletWait(3f, cloneBullet);
                });
                bulletTimer = 1.0f;
            }
            else
            {
                bulletTimer -= Time.deltaTime;
            }
        }
    }

    public void MoveToEnemy(GameObject enemy)
    {
        EnemyController enemyController = enemy.GetComponent<EnemyController>();
        if (enemyController)
        {
            Vector3 enemyPos = enemy.transform.position;
            float radius = enemyController.AttackRadius.radius;
            Vector3 dir = (enemy.transform.position - transform.position).normalized;
            Vector3 targetPos = transform.position + dir * radius;
            attackLocation = targetPos;
        }
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage);
        Wait(1);
    }

    IEnumerator BulletWait(float time, GameObject gameObject)
    {
        yield return new WaitForSeconds(time);
        Destroy(gameObject);
    }

    public IEnumerator Wait(float duration)
    {
        yield return new WaitForSeconds(duration);

        // end of function
        cooldown = false;
        isTakingDamage = false;
    }
}
