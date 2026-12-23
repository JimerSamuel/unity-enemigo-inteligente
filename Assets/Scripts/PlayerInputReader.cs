using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;

    private InputActionMap playerActionMap;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;

    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    public bool IsSprintPressed { get; private set; }
    public bool JumpTriggered { get; private set; }

    public event Action OnJumpPerformed;

    public void Configure(InputActionAsset asset)
    {
        inputActions = asset;
    }

    private void Awake()
    {
        BindActions();
    }

    private void OnEnable()
    {
        if (playerActionMap == null)
        {
            BindActions();
        }

        if (playerActionMap == null) return;

        playerActionMap.Enable();
        moveAction.performed += HandleMove;
        moveAction.canceled += HandleMove;
        lookAction.performed += HandleLook;
        lookAction.canceled += HandleLook;
        jumpAction.performed += HandleJump;
        sprintAction.performed += HandleSprint;
        sprintAction.canceled += HandleSprint;
    }

    private void OnDisable()
    {
        if (playerActionMap == null) return;

        moveAction.performed -= HandleMove;
        moveAction.canceled -= HandleMove;
        lookAction.performed -= HandleLook;
        lookAction.canceled -= HandleLook;
        jumpAction.performed -= HandleJump;
        sprintAction.performed -= HandleSprint;
        sprintAction.canceled -= HandleSprint;
        playerActionMap.Disable();
    }

    public bool ConsumeJumpTrigger()
    {
        if (!JumpTriggered) return false;
        JumpTriggered = false;
        return true;
    }

    private void BindActions()
    {
        if (inputActions == null) return;

        playerActionMap = inputActions.FindActionMap("Player", true);
        moveAction = playerActionMap.FindAction("Move", true);
        lookAction = playerActionMap.FindAction("Look", true);
        jumpAction = playerActionMap.FindAction("Jump", true);
        sprintAction = playerActionMap.FindAction("Sprint", true);
    }

    private void HandleMove(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    private void HandleLook(InputAction.CallbackContext context)
    {
        LookInput = context.ReadValue<Vector2>();
    }

    private void HandleJump(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            JumpTriggered = true;
            OnJumpPerformed?.Invoke();
        }
    }

    private void HandleSprint(InputAction.CallbackContext context)
    {
        IsSprintPressed = context.ReadValueAsButton();
    }
}
