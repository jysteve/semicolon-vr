using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Semicolon.Games.BattleArena;

[RequireComponent(typeof(CharacterController))]
public class PCPlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float crouchMoveSpeed = 3f;
    [SerializeField] private float crouchHeight = 1.2f;
    [SerializeField] private float crouchCameraHeight = 1.05f;
    [SerializeField] private float crouchTransitionSpeed = 14f;
    [SerializeField] private float jumpHeight = 1.4f;
    [SerializeField] private float gravity = -20f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 14f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 3f;

    [Header("Mouse Look")]
    [SerializeField] private Transform playerCamera;
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float lookLimit = 80f;

    private CharacterController characterController;
    private float verticalSpeed;
    private float cameraPitch;
    private float dashTimeRemaining;
    private float dashCooldownRemaining;
    private Vector3 dashDirection;
    private bool cursorLocked;
    private bool crouchHeld;
    private float standingHeight;
    private Vector3 standingCenter;
    private float standingCameraHeight;
    private bool roundControlEnabled = true;
    private float moveBonus;
    private BattleArenaAudio audioEffects;
    public Camera ViewCamera => playerCamera ? playerCamera.GetComponent<Camera>() : null;
    public void SetRemotePose(float height, float cooldown)
    {
        characterController.height = height;
        characterController.center = standingCenter + Vector3.up * (height - standingHeight) * .5f;
        dashCooldownRemaining = cooldown;
    }
    public float DashCooldownRemaining => dashCooldownRemaining;
    public float DashCooldownReady => dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(dashCooldownRemaining / dashCooldown);

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        audioEffects = FindAnyObjectByType<BattleArenaAudio>();
        characterController.minMoveDistance = 0f;

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;

        if (playerCamera != null)
        {
            playerCamera.SetParent(transform, false);
            playerCamera.localPosition = new Vector3(0f, characterController.center.y + characterController.height * .5f - .215f, 0f);
            playerCamera.localRotation = Quaternion.identity;
        }

        ArenaCharacterFactory.BuildPc(transform);

        standingHeight = characterController.height;
        standingCenter = characterController.center;
        standingCameraHeight = playerCamera != null ? playerCamera.localPosition.y : 1.6f;
        crouchHeight = Mathf.Clamp(crouchHeight, characterController.radius * 2f, standingHeight);
    }

    private void OnDisable()
    {
        SetCursorLocked(false);
    }

    private void Update()
    {
        if (!roundControlEnabled) return;
        float deltaTime = Time.deltaTime;
        Vector2 moveInput = ReadMoveInput();
        bool jumpPressed = ReadJumpPressed();
        bool dashPressed = ReadDashPressed();
        crouchHeld = ReadCrouchHeld();
        bool escapePressed = ReadEscapePressed();
        bool mousePressed = ReadMousePressed();

        if (escapePressed && cursorLocked)
            SetCursorLocked(false);
        else if (mousePressed && !cursorLocked)
            SetCursorLocked(true);

        if (cursorLocked)
            UpdateMouseLook(ReadMouseDelta());

        UpdateCrouch(deltaTime);

        dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - deltaTime);
        if (dashPressed && !crouchHeld && dashCooldownRemaining <= 0f)
        {
            Vector3 requestedDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
            dashDirection = requestedDirection.sqrMagnitude > 0.01f
                ? requestedDirection.normalized
                : transform.forward;
            dashTimeRemaining = Mathf.Max(0.01f, dashDuration);
            dashCooldownRemaining = Mathf.Max(0f, dashCooldown);
            audioEffects?.PlayDash(transform.position);
        }

        if (characterController.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        if (jumpPressed && characterController.isGrounded)
        {
            verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
            audioEffects?.PlayJump(transform.position);
        }

        verticalSpeed += gravity * deltaTime;

        Vector3 horizontalVelocity;
        if (dashTimeRemaining > 0f)
        {
            horizontalVelocity = dashDirection * dashSpeed;
            dashTimeRemaining -= deltaTime;
        }
        else
        {
            Vector3 desiredDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
            float currentMoveSpeed = (crouchHeld ? crouchMoveSpeed : moveSpeed) + moveBonus;
            horizontalVelocity = desiredDirection.sqrMagnitude > 1f
                ? desiredDirection.normalized * currentMoveSpeed
                : desiredDirection * currentMoveSpeed;
        }

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalSpeed;
        CollisionFlags collisionFlags = characterController.Move(velocity * deltaTime);
        if ((collisionFlags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            verticalSpeed = 0f;
    }

    public void SetRoundControlEnabled(bool enabled) => roundControlEnabled = enabled;
    public void SetSelectionCursorFree() => SetCursorLocked(false);
    public void SetItemDashStats(float cooldown, float durationBonus) { if (cooldown > 0f) dashCooldown = Mathf.Min(dashCooldown, cooldown); dashDuration += durationBonus; }
    public void SetCrouchSpeedBonus(float amount) => crouchMoveSpeed += amount;
    public void SetMoveBonus(float amount) => moveBonus += amount;

    public void ResetForRound(Vector3 position)
    {
        characterController.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.right));
        characterController.enabled = true;
        verticalSpeed = 0f; dashTimeRemaining = 0f; dashCooldownRemaining = 0f;
    }

    private void UpdateCrouch(float deltaTime)
    {
        float targetHeight = crouchHeld ? crouchHeight : standingHeight;
        float targetCenterY = standingCenter.y + (targetHeight - standingHeight) * 0.5f;
        float blend = 1f - Mathf.Exp(-crouchTransitionSpeed * deltaTime);

        characterController.height = Mathf.Lerp(characterController.height, targetHeight, blend);
        Vector3 center = characterController.center;
        center.y = Mathf.Lerp(center.y, targetCenterY, blend);
        characterController.center = center;

        if (playerCamera != null && playerCamera.parent == transform)
        {
            Vector3 cameraPosition = playerCamera.localPosition;
            float targetCameraY = crouchHeld ? standingCenter.y - standingHeight * .5f + crouchCameraHeight : standingCameraHeight;
            cameraPosition.y = Mathf.Lerp(cameraPosition.y, targetCameraY, blend);
            playerCamera.localPosition = cameraPosition;
        }
    }

    private void UpdateMouseLook(Vector2 mouseDelta)
    {
        transform.Rotate(Vector3.up, mouseDelta.x * mouseSensitivity, Space.World);

        if (playerCamera == null || playerCamera.parent != transform)
            return;

        cameraPitch = Mathf.Clamp(cameraPitch - mouseDelta.y * mouseSensitivity, -lookLimit, lookLimit);
        playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void SetCursorLocked(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private static Vector2 ReadMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        Vector2 input = new Vector2(x, y);
        return input.sqrMagnitude > 1f ? input.normalized : input;
#else
        float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        Vector2 input = new Vector2(x, y);
        return input.sqrMagnitude > 1f ? input.normalized : input;
#endif
    }

    private static bool ReadJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private static bool ReadDashPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
#endif
    }

    private static bool ReadCrouchHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.cKey.isPressed;
#else
        return Input.GetKey(KeyCode.C);
#endif
    }

    private static bool ReadEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private static bool ReadMousePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private static Vector2 ReadMouseDelta()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
    }
}
