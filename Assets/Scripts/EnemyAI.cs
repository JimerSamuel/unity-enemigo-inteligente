using UnityEngine;

public enum EnemyState
{
    Patrol,
    Chase,
    Return
}

public class EnemyAI : MonoBehaviour
{
    [Header("Referencias de Escena")]
    [SerializeField] private Transform posA;
    [SerializeField] private Transform posB;
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private Animator animator;

    [Header("Movimiento")]
    [SerializeField] private float speed = 3.5f;
    [SerializeField] private float chaseSpeed = 5.0f;
    [SerializeField] private float returnSpeed = 4.2f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float minDistance = 2.0f;

    [Header("Deteccion Visual")]
    [SerializeField] [Range(10f, 180f)] private float viewAngle = 90f;
    [SerializeField] private float detectionRange = 8.5f;

    [Header("Condiciones de Abandono")]
    [SerializeField] private bool useSegmentLeash = true;
    [SerializeField] private float maxChaseDistanceToSegment = 9.0f;
    [SerializeField] private bool usePlayerDistanceLeash = true;
    [SerializeField] private float maxChaseDistanceToPlayer = 12.0f;

    private Vector3 target;
    private Vector3 returnPoint;
    private EnemyState currentState = EnemyState.Patrol;
    private float lastDotProduct;
    private float distanceToPlayer;
    private float distanceToPatrolSegment;
    private Vector3 closestPatrolPoint;
    private bool isMovingThisFrame;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int IsChasingHash = Animator.StringToHash("isChasing");

    public EnemyState CurrentState => currentState;
    public float LastDotProduct => lastDotProduct;
    public float DotThreshold => Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);
    public float DistanceToPlayer => distanceToPlayer;
    public float DistanceToPatrolSegment => distanceToPatrolSegment;
    public Vector3 ClosestPatrolPoint => closestPatrolPoint;
    public float DetectionRange => detectionRange;
    public float ViewAngle => viewAngle;
    public float MinDistance => minDistance;
    public float MaxChaseDistanceToSegment => maxChaseDistanceToSegment;
    public float MaxChaseDistanceToPlayer => maxChaseDistanceToPlayer;
    public bool UseSegmentLeash => useSegmentLeash;
    public bool UsePlayerDistanceLeash => usePlayerDistanceLeash;
    public Transform PosA => posA;
    public Transform PosB => posB;
    public Transform TargetCharacter => targetCharacter;
    public Vector3 CurrentTarget => target;

    public void ConfigureReferences(Transform pointA, Transform pointB, Transform character)
    {
        posA = pointA;
        posB = pointB;
        targetCharacter = character;
    }

    public void ResetState()
    {
        if (posA != null)
        {
            transform.position = posA.position;
        }
        if (posB != null)
        {
            target = posB.position;
            Vector3 initialDir = target - transform.position;
            initialDir.y = 0f;
            if (initialDir.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(initialDir.normalized);
            }
        }
        currentState = EnemyState.Patrol;
    }

    private void Start()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        if (posB != null)
        {
            target = posB.position;
        }
        else
        {
            target = transform.position;
        }
    }

    private void Update()
    {
        UpdateTelemetry();
        isMovingThisFrame = false;

        switch (currentState)
        {
            case EnemyState.Patrol:
                if (Looking())
                {
                    currentState = EnemyState.Chase;
                }
                else
                {
                    PingPong();
                }
                break;

            case EnemyState.Chase:
                if (ShouldAbandonChase())
                {
                    BeginReturn();
                }
                else
                {
                    Follower();
                }
                break;

            case EnemyState.Return:
                ReturnToPatrol();
                break;
        }

        UpdateAnimatorParameters();
    }

    private void PingPong()
    {
        if (posA == null || posB == null) return;

        Vector3 moveDirection = target - transform.position;
        RotateTowards(moveDirection);

        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            speed * Time.deltaTime
        );
        isMovingThisFrame = true;

        Vector3 goals = target - transform.position;
        if (goals.sqrMagnitude < 0.001f)
        {
            target = (target == posB.position) ? posA.position : posB.position;
        }
    }

    private void Follower()
    {
        if (targetCharacter == null) return;

        Vector3 direction = targetCharacter.position - transform.position;
        direction.y = 0f;
        RotateTowards(direction);

        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            Vector3 goalPosition = new Vector3(
                targetCharacter.position.x,
                transform.position.y,
                targetCharacter.position.z
            );

            transform.position = Vector3.MoveTowards(
                transform.position,
                goalPosition,
                chaseSpeed * Time.deltaTime
            );
            isMovingThisFrame = true;
        }
    }

    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toTarget = targetCharacter.position - transform.position;
        toTarget.y = 0f;

        float sqrDistance = toTarget.sqrMagnitude;
        if (sqrDistance <= 0.0001f)
        {
            lastDotProduct = 1f;
            return true;
        }

        if (sqrDistance > detectionRange * detectionRange)
        {
            Vector3 farDir = toTarget / Mathf.Sqrt(sqrDistance);
            lastDotProduct = Vector3.Dot(transform.forward, farDir);
            return false;
        }

        Vector3 directionToTarget = toTarget / Mathf.Sqrt(sqrDistance);
        float dot = Vector3.Dot(transform.forward, directionToTarget);
        lastDotProduct = dot;

        float threshold = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);
        return dot >= threshold;
    }

    private bool ShouldAbandonChase()
    {
        if (targetCharacter == null) return true;

        if (useSegmentLeash && posA != null && posB != null)
        {
            Vector3 closest = ClosestPointOnSegment(transform.position, posA.position, posB.position);
            Vector3 offsetFromSegment = transform.position - closest;
            offsetFromSegment.y = 0f;
            if (offsetFromSegment.sqrMagnitude > maxChaseDistanceToSegment * maxChaseDistanceToSegment)
            {
                return true;
            }
        }

        if (usePlayerDistanceLeash)
        {
            Vector3 offsetToPlayer = targetCharacter.position - transform.position;
            offsetToPlayer.y = 0f;
            if (offsetToPlayer.sqrMagnitude > maxChaseDistanceToPlayer * maxChaseDistanceToPlayer)
            {
                return true;
            }
        }

        return false;
    }

    private void BeginReturn()
    {
        currentState = EnemyState.Return;
        if (posA != null && posB != null)
        {
            returnPoint = ClosestPointOnSegment(transform.position, posA.position, posB.position);
            returnPoint.y = transform.position.y;
        }
        else
        {
            returnPoint = target;
        }
    }

    private void ReturnToPatrol()
    {
        Vector3 direction = returnPoint - transform.position;
        RotateTowards(direction);

        transform.position = Vector3.MoveTowards(
            transform.position,
            returnPoint,
            returnSpeed * Time.deltaTime
        );
        isMovingThisFrame = true;

        Vector3 remaining = returnPoint - transform.position;
        if (remaining.sqrMagnitude < 0.001f)
        {
            if (posA != null && posB != null)
            {
                float sqrDistA = (posA.position - transform.position).sqrMagnitude;
                float sqrDistB = (posB.position - transform.position).sqrMagnitude;
                target = (sqrDistB >= sqrDistA) ? posB.position : posA.position;
            }
            currentState = EnemyState.Patrol;
        }
    }

    private void UpdateAnimatorParameters()
    {
        if (animator == null) return;

        bool chasing = currentState == EnemyState.Chase && isMovingThisFrame;
        bool walking = isMovingThisFrame && !chasing;
        animator.SetBool(IsWalkingHash, walking);
        animator.SetBool(IsChasingHash, chasing);
    }

    private void RotateTowards(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.0001f) return;

        Quaternion desiredRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void UpdateTelemetry()
    {
        if (posA != null && posB != null)
        {
            closestPatrolPoint = ClosestPointOnSegment(transform.position, posA.position, posB.position);
            Vector3 segOffset = transform.position - closestPatrolPoint;
            segOffset.y = 0f;
            distanceToPatrolSegment = segOffset.magnitude;
        }

        if (targetCharacter != null)
        {
            Vector3 toTarget = targetCharacter.position - transform.position;
            toTarget.y = 0f;
            distanceToPlayer = toTarget.magnitude;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                lastDotProduct = Vector3.Dot(transform.forward, toTarget.normalized);
            }
            else
            {
                lastDotProduct = 1f;
            }
        }
    }

    public static Vector3 ClosestPointOnSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float abSqr = ab.sqrMagnitude;
        if (abSqr <= 0.0001f) return a;

        float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / abSqr);
        return a + ab * t;
    }

    private void OnDrawGizmos()
    {
        if (posA != null && posB != null)
        {
            Gizmos.color = new Color(0.15f, 0.85f, 1f, 0.9f);
            Gizmos.DrawLine(posA.position, posB.position);
            Gizmos.DrawSphere(posA.position, 0.25f);
            Gizmos.DrawSphere(posB.position, 0.25f);
        }

        Color coneColor = currentState == EnemyState.Chase
            ? Color.red
            : (currentState == EnemyState.Return ? Color.yellow : Color.cyan);

        Gizmos.color = coneColor;
        Vector3 leftDir = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.DrawRay(transform.position, leftDir * detectionRange);
        Gizmos.DrawRay(transform.position, rightDir * detectionRange);
        Gizmos.DrawWireSphere(transform.position, minDistance);
    }
}
