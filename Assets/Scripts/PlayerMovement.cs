using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyAI enemyReference;

    [Header("Velocidades")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float sprintSpeed = 8.0f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Salto y Gravedad")]
    [SerializeField] private float jumpHeight = 1.8f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private bool requireGroundCheck = true;

    [Header("Limites de Arena")]
    [SerializeField] private float arenaLimit = 22f;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int IsRunningHash = Animator.StringToHash("isRunning");
    private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    private CharacterController characterController;
    private PlayerInputReader inputReader;
    private Vector3 startPosition;
    private float verticalVelocity;
    private float currentSpeed;
    private bool isGrounded;
    private bool isWalking;
    private bool isRunning;

    public bool IsGrounded => isGrounded;
    public bool IsWalking => isWalking;
    public bool IsRunning => isRunning;
    public float CurrentSpeed => currentSpeed;
    public bool RequireGroundCheck => requireGroundCheck;

    public void Configure(Transform camTransform, Animator targetAnimator, EnemyAI enemy)
    {
        cameraTransform = camTransform;
        animator = targetAnimator;
        enemyReference = enemy;
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        inputReader = GetComponent<PlayerInputReader>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        startPosition = transform.position;
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        currentSpeed = walkSpeed;
    }

    private void Update()
    {
        HandleDemoShortcuts();
        UpdateGroundState();
        Sprint();
        Jump();
        ApplyMovement();
        UpdateAnimatorParameters();
    }

    private void UpdateGroundState()
    {
        isGrounded = characterController.isGrounded;
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
    }

    private void Sprint()
    {
        bool hasMoveInput = inputReader.MoveInput.sqrMagnitude > 0.01f;
        isRunning = hasMoveInput && inputReader.IsSprintPressed;
        isWalking = hasMoveInput && !isRunning;
        currentSpeed = isRunning ? sprintSpeed : walkSpeed;
    }

    private void Jump()
    {
        bool jumpRequested = inputReader.ConsumeJumpTrigger();
        bool canJump = requireGroundCheck ? isGrounded : true;

        if (jumpRequested && canJump)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (animator != null)
            {
                animator.SetTrigger(JumpHash);
            }
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    private void ApplyMovement()
    {
        Vector2 input = Vector2.ClampMagnitude(inputReader.MoveInput, 1f);
        Vector3 moveDirection = CalculateCameraRelativeDirection(input);

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        Vector3 horizontalMove = moveDirection * currentSpeed;
        Vector3 finalVelocity = new Vector3(horizontalMove.x, verticalVelocity, horizontalMove.z);
        characterController.Move(finalVelocity * Time.deltaTime);

        Vector3 clamped = transform.position;
        clamped.x = Mathf.Clamp(clamped.x, -arenaLimit, arenaLimit);
        clamped.z = Mathf.Clamp(clamped.z, -arenaLimit, arenaLimit);
        if (clamped.x != transform.position.x || clamped.z != transform.position.z)
        {
            characterController.enabled = false;
            transform.position = clamped;
            characterController.enabled = true;
        }
    }

    private Vector3 CalculateCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude <= 0.001f) return Vector3.zero;

        Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 direction = camForward * input.y + camRight * input.x;
        return Vector3.ClampMagnitude(direction, 1f);
    }

    private void UpdateAnimatorParameters()
    {
        if (animator == null) return;

        animator.SetBool(IsWalkingHash, isWalking);
        animator.SetBool(IsRunningHash, isRunning);
        animator.SetBool(IsGroundedHash, isGrounded);
    }

    private void HandleDemoShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.rKey.wasPressedThisFrame)
        {
            TeleportPlayer(startPosition);
            if (enemyReference != null)
            {
                enemyReference.ResetState();
            }
        }

        if (enemyReference == null) return;

        if (kb.digit1Key.wasPressedThisFrame)
        {
            Vector3 behindPos = enemyReference.transform.position - enemyReference.transform.forward * 4.5f;
            behindPos.y = startPosition.y;
            TeleportPlayer(behindPos);
        }
        else if (kb.digit2Key.wasPressedThisFrame)
        {
            Vector3 frontPos = enemyReference.transform.position + enemyReference.transform.forward * 5.0f;
            frontPos.y = startPosition.y;
            TeleportPlayer(frontPos);
        }
        else if (kb.digit3Key.wasPressedThisFrame)
        {
            Vector3 farPos = enemyReference.transform.position + new Vector3(0f, 0f, -15f);
            farPos.y = startPosition.y;
            TeleportPlayer(farPos);
        }
    }

    private void TeleportPlayer(Vector3 targetPos)
    {
        targetPos.x = Mathf.Clamp(targetPos.x, -arenaLimit, arenaLimit);
        targetPos.z = Mathf.Clamp(targetPos.z, -arenaLimit, arenaLimit);
        verticalVelocity = 0f;
        characterController.enabled = false;
        transform.position = targetPos;
        characterController.enabled = true;
    }
}
