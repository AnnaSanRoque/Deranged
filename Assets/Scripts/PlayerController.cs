using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float crouchSpeed = 2.5f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float jumpHeight = 1.5f; 

    [Header("Height Settings (Crouch)")]
    [SerializeField] private float standingHeight = 2f;
    [SerializeField] private float crouchingHeight = 1f;
    [SerializeField] private float heightChangeSpeed = 12f;

    [Header("Camera Reference")]
    [SerializeField] private GameObject thirdPersonCam;    // Drag CM_ThirdPerson here

    [Header("Input Action References")]
    [SerializeField] private InputActionReference moveAction;   // Drag Player/Move here
    [SerializeField] private InputActionReference jumpAction;   // Drag Player/Jump here

    private CharacterController characterController;
    private Vector3 velocity;
    private float currentSpeed;
    private bool isCrouching = false;

    void OnEnable()
    {
        if (moveAction != null) moveAction.action.Enable();
        if (jumpAction != null) jumpAction.action.Enable();
    }

    void OnDisable()
    {
        if (moveAction != null) moveAction.action.Disable();
        if (jumpAction != null) jumpAction.action.Disable();
    }

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        currentSpeed = walkSpeed;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        HandleCrouchToggle();
        HandleHeightScale();
        HandleRotationAndMovement();
    }

    private void HandleCrouchToggle()
    {
        // --- FOOLPROOF HARDWARE READ FOR CROUCH ---
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            isCrouching = !isCrouching;
        }
    }

    private void HandleHeightScale()
    {
    // 1. Smoothly scale the physical collision bubble height
    float targetHeight = isCrouching ? crouchingHeight : standingHeight;
    characterController.height = Mathf.Lerp(characterController.height, targetHeight, heightChangeSpeed * Time.deltaTime);
    
    // 2. Dynamic collision center offset so feet stay glued to the floor
    Vector3 center = characterController.center;
    center.y = characterController.height / 2f;
    characterController.center = center;

    // --- VISUAL CROUCH ADDITION ---
    // 3. Physically squash the player's visual mesh graphics to match the crouch state
    // When standing, Y scale is 1. When crouching (half height), Y scale becomes 0.5.
    float targetVisualYScale = isCrouching ? (crouchingHeight / standingHeight) : 1f;
    
    Vector3 currentScale = transform.localScale;
    currentScale.y = Mathf.Lerp(currentScale.y, targetVisualYScale, heightChangeSpeed * Time.deltaTime);
    transform.localScale = currentScale;
    }

    private void HandleRotationAndMovement()
    {
        // Ground safety check
        if (characterController.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; 
        }

        // --- 1. MINECRAFT BODY ROTATION ---
        if (thirdPersonCam != null)
        {
            float cameraYRotation = thirdPersonCam.transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, cameraYRotation, 0f);
        }

        // --- 2. FOOLPROOF HARDWARE READ FOR SPRINT ---
        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else
        {
            // Checks direct hardware state of the Left Shift key
            bool isHoldingShift = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            currentSpeed = isHoldingShift ? sprintSpeed : walkSpeed;
        }

        // --- 3. WASD MOVEMENT ---
        Vector2 inputVector = moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;
        Vector3 moveDirection = (transform.forward * inputVector.y) + (transform.right * inputVector.x);

        characterController.Move(moveDirection.normalized * currentSpeed * Time.deltaTime);

        // --- 4. JUMPING MECHANIC (Blocked while crouching) ---
        bool wantToJump = false;
        if (jumpAction != null && jumpAction.action.WasPressedThisFrame()) wantToJump = true;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) wantToJump = true;

        if (wantToJump && !isCrouching && (characterController.isGrounded || (velocity.y >= -2.1f && velocity.y <= -1.9f)))
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // Apply gravity drop
        velocity.y += gravity * Time.deltaTime;
        characterController.Move(velocity * Time.deltaTime);
    }
}