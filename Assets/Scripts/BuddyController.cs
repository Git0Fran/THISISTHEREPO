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
    [SerializeField] private SpriteRenderer buddySprite;
    private float bulletTimer = 0.1f;

    public float maxRange = 6f; // the acceptable distance the player can be in

    private NavMeshAgent agent;

    private bool hasArrived = false;

    private float healthTimer = 0.0f;

    private Vector3 traveledLocation = new Vector3(0f, 0f, 0f);
    private Vector3 attackLocation = new Vector3(0f, 0f, 0f);

    public Vector3 TraveledLocation { set { traveledLocation = value; } }
    public Vector3 AttackLocation { set { attackLocation = value; } }

    public Canvas ReviveCanvas;

    public float SetGetHealth { set { currentHealth = value; } get { return currentHealth; } }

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
        base.Start();
    }

    void Update()
    {
        if (currentHealth <= 0) { return; }
        if (player != null && agent.isOnNavMesh)
        {
            if (buddyState == BuddyState.OnPlayer)
            {
                Vector3 targetPos = player.position + new Vector3(-2f, 1.7f, 0f);
                agent.SetDestination(targetPos);
            }
            else if (buddyState == BuddyState.Traveled)
            {
                //Debug.Log("traveling to location " + traveledLocation + "\ncurrent location " + gameObject.transform.position);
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
        if (currentHealth <= 0) { buddySprite.color = new Color(0.5f,0.5f,0.5f,1f); rb.linearVelocity = Vector2.zero; return; }
        else { ReviveCanvas.enabled = false; buddySprite.color = new Color(1f, 1f, 1f, 1f); }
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
            buddyState = BuddyState.Attackable;
            Debug.Log("Buddy is now attacking");
        }
        if (currentHealth < maxHealth && healthTimer <= 0)
        {
            currentHealth++;
            healthTimer = 0.1f;
        }
        else if (healthTimer > 0)
        {
            healthTimer -= Time.deltaTime;
        }
    }

    public void AttackEnemy(GameObject enemy)
    {
        if (bulletTimer <= 0)
        {
            CircleCollider2D col = enemy.GetComponent<CircleCollider2D>();
            Vector2 closestPoint = new Vector2(0,0);
            if (col)
            {
                closestPoint = col.ClosestPoint(transform.position);
            }
            else
            {
                BoxCollider2D boxCol = enemy.GetComponent<BoxCollider2D>();
                if (boxCol)
                {
                    closestPoint = boxCol.ClosestPoint(transform.position);
                }
            }
            float dist = Vector2.Distance(transform.position, closestPoint);
            Vector3 direction = ((Vector3)closestPoint - transform.position).normalized;
            if (dist > maxRange) { return; }
            float overshootDistance = 1f;
            Vector3 shootLocation = (Vector3)closestPoint + direction * overshootDistance;
            GameObject cloneBullet = Instantiate(bullet, transform.position, Quaternion.identity);
            SpriteRenderer sr = cloneBullet.GetComponent<SpriteRenderer>();
            cloneBullet.SetActive(true);
            cloneBullet.transform.DOMove(shootLocation, 0.5f).OnComplete(() =>
            {
                Destroy(cloneBullet);
                //Destroy(sr);
                //BulletWait(3f, cloneBullet);
            });
            bulletTimer = 0.1f;
        }
        else
        {
            bulletTimer -= Time.deltaTime;
        }
    }

    public void MoveToEnemy(GameObject enemy)
    {
        EnemyController enemyController = enemy.GetComponent<EnemyController>();
        EnemyController enemyControllerInParent = enemy.GetComponentInParent<EnemyController>();
        float radius = 0;
        if (enemyController) { radius = enemyController.AttackRadius.radius; }
        else if (enemyControllerInParent) { radius = enemyControllerInParent.AttackRadius.radius; }
        else { return; }
        Vector3 enemyPos = enemy.transform.position;
        Vector3 dir = (enemy.transform.position - transform.position).normalized;
        Vector3 offset = new Vector3(0f, 1.7f, 0f);
        Vector3 targetPos = transform.position + (dir * radius) + offset;
        attackLocation = targetPos;
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage);
        StartCoroutine(Wait(1));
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
