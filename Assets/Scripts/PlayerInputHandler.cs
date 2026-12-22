using UnityEngine;
using UnityEngine.InputSystem;

// Local version of the input snapshot used by the original player controller.
public struct PlayerInputSnapshot
{
    public Vector2 moveInput;
    public Vector2 lookInput;
    public bool sprintInput;
    public bool jumpInput;
    public bool crouchInput;
}

public class PlayerInputHandler : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;

    private InputActionAsset localActions;
    private InputAction m_MoveInput;
    private InputAction m_LookInput;
    private InputAction m_SprintInput;
    private InputAction m_JumpInput;
    private InputAction m_CrouchInput;
    private bool jumpPending;

    private void Awake()
    {
        if (inputActions == null)
        {
            Debug.LogError("Assign an Input Action Asset to PlayerInputHandler.", this);
            enabled = false;
            return;
        }

        localActions = Instantiate(inputActions);
        var player = localActions.FindActionMap("Player", true);
        m_MoveInput = player.FindAction("Move", true);
        m_LookInput = player.FindAction("Look", true);
        m_SprintInput = player.FindAction("Sprint", true);
        m_JumpInput = player.FindAction("Jump", true);
        m_CrouchInput = player.FindAction("Crouch", true);
        m_JumpInput.performed += OnJump;
    }

    private void OnJump(InputAction.CallbackContext context) => jumpPending = true;

    private void OnEnable() => localActions?.Enable();
    private void OnDisable() => localActions?.Disable();

    private void OnDestroy()
    {
        if (localActions == null) return;
        m_JumpInput.performed -= OnJump;
        Destroy(localActions);
    }

    public PlayerInputSnapshot GeneratePlayerInputSnapshot()
    {
        if (localActions == null) return default;

        var snapshot = new PlayerInputSnapshot
        {
            moveInput = m_MoveInput.ReadValue<Vector2>(),
            lookInput = m_LookInput.ReadValue<Vector2>(),
            sprintInput = m_SprintInput.IsPressed(),
            jumpInput = jumpPending || m_JumpInput.IsPressed(),
            crouchInput = m_CrouchInput.IsPressed()
        };
        jumpPending = false;
        return snapshot;
    }
}
