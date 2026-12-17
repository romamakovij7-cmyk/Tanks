using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    public enum CameraMode
    {
        ThirdPerson,
        GunnerSight
    }

    [Header("Targets")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform turretPivot;
    [SerializeField] private Transform gunnerSightPoint;
    [SerializeField] private Transform firePoint;
    [SerializeField] private LayerMask collisionMask = ~0;

    [Header("Third Person")]
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 2.3f, 0f);
    [SerializeField] private float distance = 7.5f;
    [SerializeField] private float minDistance = 3.5f;
    [SerializeField] private float maxDistance = 15f;
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float sensitivity = 2.2f;
    [SerializeField] private float minPitch = -12f;
    [SerializeField] private float maxPitch = 45f;
    [SerializeField] private float collisionRadius = 0.35f;
    [SerializeField] private float collisionBuffer = 0.25f;

    [Header("Gunner Sight (RMB)")]
    [SerializeField] private float thirdPersonFov = 60f;
    [SerializeField] private float gunnerFov = 22f;
    [SerializeField] private float fovSnapSpeed = 22f;

    [Header("Feel")]
    [SerializeField, Min(0f)] private float lookLagTime = 0.03f;
    [SerializeField] private float collisionPullSpeed = 24f;
    [SerializeField] private float collisionReleaseSpeed = 12f;

    [Header("Keys")]
    [SerializeField] private KeyCode freeLookKey = KeyCode.C;
    [SerializeField] private KeyCode sightToggleKey = KeyCode.Mouse1;

    private Camera cam;
    private CameraMode mode = CameraMode.ThirdPerson;

    private float targetYaw;
    private float targetPitch = 10f;
    private float yaw;
    private float pitch = 10f;
    private float yawVel;
    private float pitchVel;

    private float currentDistance;
    private bool isFreeLooking;

    public Vector3 AimWorldPoint { get; private set; }
    public Vector3 BarrelWorldPoint { get; private set; }
    public bool IsFreeLooking => isFreeLooking;
    public CameraMode Mode => mode;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
            cam = Camera.main;

        currentDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        SetCursorLocked(true);
    }

    private void Start()
    {
        ResolveTurretPivot();

        if (target != null)
        {
            float initialYaw = turretPivot != null ? turretPivot.eulerAngles.y : target.eulerAngles.y;
            targetYaw = yaw = initialYaw;
            targetPitch = pitch = 10f;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        if (turretPivot == null)
            ResolveTurretPivot();

        HandleModeInput();
        HandleLookAndZoom();

        if (mode == CameraMode.GunnerSight && gunnerSightPoint != null)
            UpdateGunnerSight();
        else
            UpdateThirdPerson();

        UpdateAimAndBarrelPoints();
    }

    private void ResolveTurretPivot()
    {
        if (turretPivot != null || target == null)
            return;

        TankController controller = target.GetComponent<TankController>();
        if (controller != null)
            turretPivot = controller.TurretPivot;
    }

    private void HandleModeInput()
    {
        if (Input.GetKeyDown(sightToggleKey))
        {
            mode = mode == CameraMode.ThirdPerson
                ? CameraMode.GunnerSight
                : CameraMode.ThirdPerson;

            if (mode == CameraMode.GunnerSight)
            {
                yaw = targetYaw;
                pitch = targetPitch;
                yawVel = 0f;
                pitchVel = 0f;
            }
        }

        isFreeLooking = Input.GetKey(freeLookKey);

        if (Input.GetKeyDown(KeyCode.Escape))
            SetCursorLocked(false);
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void HandleLookAndZoom()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float sens = mode == CameraMode.GunnerSight ? sensitivity * 0.45f : sensitivity;
            targetYaw += Input.GetAxis("Mouse X") * sens;
            targetPitch -= Input.GetAxis("Mouse Y") * sens;
            targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
        }

        if (mode == CameraMode.GunnerSight || lookLagTime <= 0.0001f)
        {
            yaw = targetYaw;
            pitch = targetPitch;
        }
        else
        {
            yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVel, lookLagTime, Mathf.Infinity, Time.deltaTime);
            pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVel, lookLagTime, Mathf.Infinity, Time.deltaTime);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f && mode == CameraMode.ThirdPerson)
            distance = Mathf.Clamp(distance - scroll * zoomSpeed * 8f, minDistance, maxDistance);

        if (cam != null)
        {
            float targetFov = mode == CameraMode.GunnerSight ? gunnerFov : thirdPersonFov;
            if (!Mathf.Approximately(cam.fieldOfView, targetFov))
            {
                float t = 1f - Mathf.Exp(-fovSnapSpeed * Time.deltaTime);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, t);
            }
        }
    }

    private void UpdateThirdPerson()
    {
        Vector3 pivot = target.position + pivotOffset;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rot * Vector3.back;

        float targetDist = distance;
        if (Physics.SphereCast(
            pivot,
            collisionRadius,
            back,
            out RaycastHit hit,
            distance,
            collisionMask,
            QueryTriggerInteraction.Ignore))
        {
            targetDist = Mathf.Clamp(hit.distance - collisionBuffer, minDistance * 0.6f, distance);
        }

        float speed = targetDist < currentDistance ? collisionPullSpeed : collisionReleaseSpeed;
        float distT = 1f - Mathf.Exp(-speed * Time.deltaTime);
        currentDistance = Mathf.Lerp(currentDistance, targetDist, distT);

        transform.SetPositionAndRotation(pivot + back * currentDistance, rot);
    }

    private void UpdateGunnerSight()
    {
        transform.SetPositionAndRotation(gunnerSightPoint.position, Quaternion.Euler(pitch, yaw, 0f));
    }

    private void UpdateAimAndBarrelPoints()
    {
        Ray camRay = new Ray(transform.position, transform.forward);
        AimWorldPoint = Physics.Raycast(camRay, out RaycastHit aimHit, 500f, collisionMask, QueryTriggerInteraction.Ignore)
            ? aimHit.point
            : camRay.GetPoint(500f);

        if (firePoint != null)
        {
            Ray barrelRay = new Ray(firePoint.position, firePoint.forward);
            BarrelWorldPoint = Physics.Raycast(barrelRay, out RaycastHit barrelHit, 500f, collisionMask, QueryTriggerInteraction.Ignore)
                ? barrelHit.point
                : barrelRay.GetPoint(500f);
        }
    }
}