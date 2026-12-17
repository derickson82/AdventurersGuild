using UnityEngine;
using UnityEngine.InputSystem;

/// Simple first-person controller: WASD move, mouse look, Shift run, Space jump,
/// Esc releases the cursor, click to recapture it.
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The camera (or an empty object holding it). Pitch is applied here.")]
    public Transform cameraPivot;

    [Header("Movement")]
    public float walkSpeed = 5f;
    public float runSpeed = 9f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Look")]
    public float lookSensitivity = 0.1f;
    public float maxPitch = 85f;

    CharacterController _cc;
    InputAction _move, _look, _jump, _run;
    float _pitch;
    float _verticalVelocity;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();

        _move = new InputAction("Move", InputActionType.Value);
        _move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        _look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
        _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        _run = new InputAction("Run", InputActionType.Button, "<Keyboard>/leftShift");
    }

    void OnEnable()
    {
        _move.Enable(); _look.Enable(); _jump.Enable(); _run.Enable();
        SetCursorLocked(true);
    }

    void OnDisable()
    {
        _move.Disable(); _look.Disable(); _jump.Disable(); _run.Disable();
        SetCursorLocked(false);
    }

    void Update()
    {
        HandleCursor();
        if (Cursor.lockState != CursorLockMode.Locked) return;

        HandleLook();
        HandleMove();
    }

    void HandleLook()
    {
        // Mouse delta is already per-frame, so don't scale by deltaTime.
        Vector2 delta = _look.ReadValue<Vector2>() * lookSensitivity;

        transform.Rotate(Vector3.up, delta.x);

        _pitch = Mathf.Clamp(_pitch - delta.y, -maxPitch, maxPitch);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    void HandleMove()
    {
        Vector2 input = _move.ReadValue<Vector2>();
        float speed = _run.IsPressed() ? runSpeed : walkSpeed;
        Vector3 horizontal = (transform.right * input.x + transform.forward * input.y) * speed;

        if (_cc.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f; // small push keeps us stuck to slopes

        if (_cc.isGrounded && _jump.WasPressedThisFrame())
            _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * _verticalVelocity;
        _cc.Move(velocity * Time.deltaTime);
    }

    void HandleCursor()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                 && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}