using System.Collections;
using Unity.Netcode;
using UnityEngine;

// Attach to the local Main Camera, alongside PlayerCam and MoveCamera.
[RequireComponent(typeof(Camera))]
public sealed class RepairViewController : MonoBehaviour
{
    public static RepairViewController Local { get; private set; }
    public static bool IsOpen => Local != null && Local.isOpen;

    [SerializeField, Min(0.01f)] private float transitionSeconds = 0.6f;
    [SerializeField, Min(0.1f)] private float clickDistance = 10f;
    [SerializeField] private LayerMask clickLayers = ~0;
    [SerializeField] private PlayerCam look;
    [SerializeField] private MoveCamera follow;
    [Header("Tablet view")]
    [SerializeField] private Vector3 tabletPosition = new(0f, -0.04f, 0.55f);
    [SerializeField] private Vector3 tabletAngles = Vector3.zero;
    [SerializeField, Min(0.1f)] private float tabletScale = 1.7f;

    private Camera viewCamera;
    private PlayerMovement movement;
    private FailureObject target;
    private Coroutine transition;
    private bool isOpen;
    private bool ready;
    private bool lookWasEnabled;
    private bool followWasEnabled;
    private bool movementWasEnabled;
    private bool cursorWasVisible;
    private CursorLockMode cursorLock;
    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private bool draggingWheel;
    private float lastWheelAngle;
    private float wheelDragRemainder;
    private float nextWheelStepTime;
    private CoolingTabletView tabletView;

    private void Awake()
    {
        Local = this;
        viewCamera = GetComponent<Camera>();
        if (look == null) look = GetComponentInParent<PlayerCam>();
        if (follow == null) follow = GetComponentInParent<MoveCamera>();
    }

    public void Open(FailureObject failure, Transform point)
    {
        if (isOpen || failure == null || (point == null && failure is not CoolingFailure))
        {
            if (point == null && failure is not CoolingFailure)
                Debug.LogWarning("Assign a Repair Camera Point on the failure.", failure);
            return;
        }

        if (look == null || follow == null)
        {
            Debug.LogWarning("Assign PlayerCam and MoveCamera on RepairViewController.", this);
            return;
        }

        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null || !manager.IsClient || manager.SpawnManager == null)
            return;

        NetworkObject player = manager.SpawnManager.GetLocalPlayerObject();
        if (player == null)
            return;

        if (failure is CoolingFailure cooling)
        {
            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.TryGetHeldItem(cooling.TabletItemId, out WorldPickup tablet))
            {
                Debug.LogWarning("The diagnostic tablet is not in the local player's hands.", this);
                return;
            }

            DiagnosticTabletScreen anchor = tablet.GetComponentInChildren<DiagnosticTabletScreen>(true);
            if (anchor == null)
            {
                Debug.LogWarning("Add DiagnosticTabletScreen to the tablet prefab.", tablet);
                return;
            }

            if (tablet.GetComponentInChildren<CoolingTabletCanvas>(true) == null)
            {
                Debug.LogWarning("Add CoolingTabletCanvas to the existing tablet Canvas.", tablet);
                return;
            }
            tabletView = new CoolingTabletView(viewCamera, tablet, anchor, cooling,
                tabletPosition, tabletAngles, tabletScale);
        }

        movement = player.GetComponent<PlayerMovement>();
        previousPosition = transform.position;
        previousRotation = transform.rotation;
        cursorWasVisible = Cursor.visible;
        cursorLock = Cursor.lockState;
        lookWasEnabled = look != null && look.enabled;
        followWasEnabled = follow != null && follow.enabled;
        movementWasEnabled = movement != null && movement.enabled;

        if (look != null) look.enabled = false;
        if (follow != null) follow.enabled = false;
        if (movement != null) movement.enabled = false;
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null && !body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        target = failure;
        isOpen = true;
        ready = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        transition = tabletView != null
            ? StartCoroutine(RaiseTablet())
            : StartCoroutine(MoveTo(point.position, point.rotation));
    }

    private IEnumerator RaiseTablet()
    {
        float elapsed = 0f;
        while (elapsed < transitionSeconds && tabletView != null)
        {
            elapsed += Time.unscaledDeltaTime;
            tabletView.SetProgress(elapsed / transitionSeconds);
            yield return null;
        }

        if (tabletView != null)
        {
            tabletView.SetProgress(1f);
            ready = true;
        }
        transition = null;
    }

    private IEnumerator MoveTo(Vector3 position, Quaternion rotation)
    {
        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;
        float elapsed = 0f;
        while (elapsed < transitionSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / transitionSeconds));
            transform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, position, t),
                Quaternion.Slerp(startRotation, rotation, t));
            yield return null;
        }

        transform.SetPositionAndRotation(position, rotation);
        ready = true;
        transition = null;
    }

    private void Update()
    {
        if (!isOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Escape) || target == null || !target.IsSpawned || !target.IsBroken)
        {
            Close();
            return;
        }

        if (target is CoolingFailure)
        {
            if (tabletView == null || !tabletView.IsValid)
            {
                Close();
                return;
            }
            if (ready)
                tabletView.Refresh();
            return;
        }

        if (!ready)
            return;

        if (target is PressureValveFailure valve)
        {
            UpdateWheelDrag(valve);
            return;
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        Ray ray = viewCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, clickDistance, clickLayers, QueryTriggerInteraction.Ignore))
            return;

        PumpRepairPart part = hit.collider.GetComponentInParent<PumpRepairPart>();
        if (part != null && part.BelongsTo(target as PumpFailure))
            part.RequestRepair();
    }

    private void OnGUI()
    {
        if (!isOpen || !ready || target is not PressureValveFailure valve)
            return;

        string instruction =
            $"Pressure {Mathf.RoundToInt(valve.Pressure * 100f)}%  |  Hold LMB and drag around wheel  |  Esc: exit";
        GUI.Box(new Rect(15f, 15f, 560f, 32f), instruction);
    }

    private void UpdateWheelDrag(PressureValveFailure valve)
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = viewCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, clickDistance, clickLayers, QueryTriggerInteraction.Ignore) &&
                valve.IsWheelHit(hit.collider.transform) && TryGetWheelAngle(valve, out lastWheelAngle))
            {
                draggingWheel = true;
                wheelDragRemainder = 0f;
                nextWheelStepTime = 0f;
            }
        }

        if (!Input.GetMouseButton(0))
        {
            draggingWheel = false;
            wheelDragRemainder = 0f;
        }

        if (!draggingWheel || !TryGetWheelAngle(valve, out float angle))
            return;

        wheelDragRemainder += Mathf.DeltaAngle(lastWheelAngle, angle);
        lastWheelAngle = angle;
        if (Time.unscaledTime < nextWheelStepTime || Mathf.Abs(wheelDragRemainder) < valve.DegreesPerStep)
            return;

        int direction = wheelDragRemainder > 0f ? 1 : -1;
        wheelDragRemainder -= direction * valve.DegreesPerStep;
        valve.RequestAdjustment(valve.InvertWheelDrag ? -direction : direction);
        nextWheelStepTime = Time.unscaledTime + 0.1f;
    }

    private bool TryGetWheelAngle(PressureValveFailure valve, out float angle)
    {
        angle = 0f;
        if (valve.WheelTransform == null)
            return false;

        Vector3 center = viewCamera.WorldToScreenPoint(valve.WheelTransform.position);
        Vector2 offset = (Vector2)Input.mousePosition - new Vector2(center.x, center.y);
        if (center.z <= 0f || offset.sqrMagnitude < 100f)
            return false;

        angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
        return true;
    }

    private void Close()
    {
        if (!isOpen)
            return;

        if (transition != null)
            StopCoroutine(transition);
        transition = null;
        tabletView?.Dispose();
        tabletView = null;
        transform.SetPositionAndRotation(previousPosition, previousRotation);
        if (look != null) look.enabled = lookWasEnabled;
        if (follow != null) follow.enabled = followWasEnabled;
        if (movement != null) movement.enabled = movementWasEnabled;
        Cursor.lockState = cursorLock;
        Cursor.visible = cursorWasVisible;
        target = null;
        draggingWheel = false;
        wheelDragRemainder = 0f;
        ready = false;
        isOpen = false;
    }

    private void OnDestroy()
    {
        Close();
        if (Local == this)
            Local = null;
    }
}

