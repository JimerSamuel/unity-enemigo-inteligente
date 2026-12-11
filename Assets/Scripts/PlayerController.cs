using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 5.5f;
    [SerializeField] private float sprintSpeed = 8.5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float arenaLimit = 22f;
    [SerializeField] private EnemyAI enemyReference;

    private Vector3 startPosition;
    private Transform bodyPivot;
    private Transform leftArm;
    private Transform rightArm;
    private Transform leftLeg;
    private Transform rightLeg;
    private float walkCycle;

    public void Configure(EnemyAI enemy)
    {
        enemyReference = enemy;
    }

    private void Start()
    {
        startPosition = transform.position;
        bodyPivot = transform.Find("BodyPivot");
        if (bodyPivot != null)
        {
            leftArm = bodyPivot.Find("LeftArm");
            rightArm = bodyPivot.Find("RightArm");
            leftLeg = bodyPivot.Find("LeftLeg");
            rightLeg = bodyPivot.Find("RightLeg");
        }
    }

    private void Update()
    {
        HandleDemoShortcuts();

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = new Vector3(horizontal, 0f, vertical);

        float currentSpeed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
            ? sprintSpeed
            : walkSpeed;

        if (inputDir.sqrMagnitude > 0.001f)
        {
            Vector3 moveDir = inputDir.normalized;
            Vector3 nextPos = transform.position + moveDir * (currentSpeed * Time.deltaTime);
            nextPos.x = Mathf.Clamp(nextPos.x, -arenaLimit, arenaLimit);
            nextPos.z = Mathf.Clamp(nextPos.z, -arenaLimit, arenaLimit);
            transform.position = nextPos;

            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

            AnimateWalk(currentSpeed / walkSpeed);
        }
        else
        {
            AnimateIdle();
        }
    }

    private void HandleDemoShortcuts()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            transform.position = startPosition;
            if (enemyReference != null)
            {
                enemyReference.ResetState();
            }
        }

        if (enemyReference == null) return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            Vector3 behindPos = enemyReference.transform.position - enemyReference.transform.forward * 4.5f;
            behindPos.y = transform.position.y;
            transform.position = ClampToArena(behindPos);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            Vector3 frontPos = enemyReference.transform.position + enemyReference.transform.forward * 5.0f;
            frontPos.y = transform.position.y;
            transform.position = ClampToArena(frontPos);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            Vector3 farPos = enemyReference.transform.position + new Vector3(0f, 0f, -15f);
            farPos.y = transform.position.y;
            transform.position = ClampToArena(farPos);
        }
    }

    private Vector3 ClampToArena(Vector3 pos)
    {
        pos.x = Mathf.Clamp(pos.x, -arenaLimit, arenaLimit);
        pos.z = Mathf.Clamp(pos.z, -arenaLimit, arenaLimit);
        return pos;
    }

    private void AnimateWalk(float speedFactor)
    {
        walkCycle += Time.deltaTime * 10f * speedFactor;
        float swing = Mathf.Sin(walkCycle) * 28f;

        if (leftArm != null) leftArm.localRotation = Quaternion.Euler(swing, 0f, 0f);
        if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);

        if (bodyPivot != null)
        {
            Vector3 pos = bodyPivot.localPosition;
            pos.y = Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f;
            bodyPivot.localPosition = pos;
        }
    }

    private void AnimateIdle()
    {
        if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);

        if (bodyPivot != null)
        {
            Vector3 pos = bodyPivot.localPosition;
            pos.y = Mathf.Lerp(pos.y, 0f, Time.deltaTime * 8f);
            bodyPivot.localPosition = pos;
        }
    }
}
