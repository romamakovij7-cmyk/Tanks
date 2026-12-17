using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TankController : MonoBehaviour
{
    public Transform TurretPivot => turretPivot;

    [Header("References")]
    [SerializeField] private CameraFollow cameraFollow;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float reverseSpeedMultiplier = 0.65f;
    [SerializeField] private float rotationSpeed = 100f;

    [Header("Acceleration")]
    [SerializeField] private float acceleration = 4f;
    [SerializeField] private float deceleration = 6f;
    [SerializeField] private float turnAcceleration = 8f;

    [Header("Turret")]
    [SerializeField] private Transform turretPivot;
    [SerializeField] private bool followCameraYaw = true;
    [SerializeField] private float turretKeyboardRotationSpeed = 90f;
    [SerializeField, Min(0f)] private float turretMouseSensitivity = 2.0f;
    [SerializeField, Min(1f)] private float turretMaxTurnSpeed = 240f;
    [SerializeField] private bool rotateTurretWithMouse = true;
    [SerializeField] private bool invertTurretMouse = false;

    private Rigidbody tankRigidbody;

    private float targetMoveInput;
    private float targetTurnInput;
    private float currentMoveInput;
    private float currentTurnInput;

    private float manualYawOffset;
    private float targetTurretYaw;
    private Vector3 previousMousePosition;
    private bool turretInitialized;
    private bool loggedMissingTurret;

    private void Awake()
    {
        tankRigidbody = GetComponent<Rigidbody>();
        tankRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        tankRigidbody.constraints =
            RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (cameraFollow == null && Camera.main != null)
            cameraFollow = Camera.main.GetComponent<CameraFollow>();
    }

    private void OnEnable()
    {
        previousMousePosition = Input.mousePosition;
        SyncTurretYawFromTransform();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            return;

        previousMousePosition = Input.mousePosition;
        SyncTurretYawFromTransform();
    }

    private void Update()
    {
        if (cameraFollow == null && Camera.main != null)
            cameraFollow = Camera.main.GetComponent<CameraFollow>();

        ReadMovementInput();
        UpdateTurretTargetYaw();
        ApplyTurretRotation();
    }

    private void FixedUpdate()
    {
        SmoothInput();
        MoveAndRotate();
    }

    private void SyncTurretYawFromTransform()
    {
        if (turretPivot == null)
            return;

        targetTurretYaw = turretPivot.localEulerAngles.y;
        turretInitialized = true;
    }

    private void ReadMovementInput()
    {
        float forward = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) forward += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) forward -= 1f;

        float turn = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) turn += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) turn -= 1f;

        targetMoveInput = Mathf.Clamp(forward, -1f, 1f);
        targetTurnInput = Mathf.Clamp(turn, -1f, 1f);
    }

    private void SmoothInput()
    {
        float moveRate = Mathf.Abs(targetMoveInput) < 0.01f ? deceleration : acceleration;
        currentMoveInput = Mathf.MoveTowards(currentMoveInput, targetMoveInput, moveRate * Time.fixedDeltaTime);
        currentTurnInput = Mathf.MoveTowards(currentTurnInput, targetTurnInput, turnAcceleration * Time.fixedDeltaTime);
    }

    private void MoveAndRotate()
    {
        float turnDeg = currentTurnInput * rotationSpeed * Time.fixedDeltaTime;
        Quaternion nextRot = tankRigidbody.rotation * Quaternion.Euler(0f, turnDeg, 0f);
        tankRigidbody.MoveRotation(nextRot);

        float speed = currentMoveInput < 0f ? moveSpeed * reverseSpeedMultiplier : moveSpeed;
        Vector3 moveDir = nextRot * Vector3.forward;
        Vector3 deltaPos = moveDir * (currentMoveInput * speed * Time.fixedDeltaTime);

        tankRigidbody.MovePosition(tankRigidbody.position + deltaPos);
    }

    private void UpdateTurretTargetYaw()
    {
        if (turretPivot == null)
        {
            if (!loggedMissingTurret)
            {
                loggedMissingTurret = true;
                Debug.LogWarning("[TankController] TurretPivot не призначений в Inspector.", this);
            }
            return;
        }

        if (!turretInitialized)
            SyncTurretYawFromTransform();

        float keyboardInput = 0f;
        if (Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.E)) keyboardInput += 1f;
        if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.Q)) keyboardInput -= 1f;

        manualYawOffset = Mathf.Repeat(
            manualYawOffset + keyboardInput * turretKeyboardRotationSpeed * Time.deltaTime,
            360f
        );

        if (followCameraYaw && cameraFollow != null)
        {
            if (cameraFollow.IsFreeLooking)
                return;

            float cameraWorldYaw = cameraFollow.transform.eulerAngles.y;
            Transform parent = turretPivot.parent != null ? turretPivot.parent : transform;
            Quaternion localTargetRot =
                Quaternion.Inverse(parent.rotation) * Quaternion.Euler(0f, cameraWorldYaw, 0f);

            targetTurretYaw = Mathf.Repeat(localTargetRot.eulerAngles.y + manualYawOffset, 360f);
            return;
        }

        float mouseYaw = 0f;
        if (rotateTurretWithMouse)
        {
            float sign = invertTurretMouse ? -1f : 1f;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                mouseYaw = Input.GetAxisRaw("Mouse X") * turretMouseSensitivity * sign;
            }
            else
            {
                Vector3 mousePos = Input.mousePosition;
                float deltaX = mousePos.x - previousMousePosition.x;
                previousMousePosition = mousePos;
                mouseYaw = deltaX * turretMouseSensitivity * 0.1f * sign;
            }
        }

        targetTurretYaw = Mathf.Repeat(targetTurretYaw + mouseYaw + manualYawOffset, 360f);
        manualYawOffset = 0f;
    }

    private void ApplyTurretRotation()
    {
        if (turretPivot == null || !turretInitialized)
            return;

        float currentYaw = turretPivot.localEulerAngles.y;
        float nextYaw = Mathf.MoveTowardsAngle(
            currentYaw,
            targetTurretYaw,
            turretMaxTurnSpeed * Time.deltaTime
        );

        Vector3 euler = turretPivot.localEulerAngles;
        turretPivot.localRotation = Quaternion.Euler(euler.x, nextYaw, euler.z);
    }
}