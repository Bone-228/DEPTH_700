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

    private Camera viewCamera;
    private PlayerMovement movement;
    private PumpFailure target;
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

    private void Awake()
    {
        Local = this;
        viewCamera = GetComponent<Camera>();
        if (look == null) look = GetComponentInParent<PlayerCam>();
        if (follow == null) follow = GetComponentInParent<MoveCamera>();
    }

    public void Open(PumpFailure pump, Transform point)
    {
        if (isOpen || pump == null || point == null)
        {
            if (point == null)
                Debug.LogWarning("Assign Repair Camera Point on the pump.", pump);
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

        target = pump;
        isOpen = true;
        ready = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        transition = StartCoroutine(MoveTo(point.position, point.rotation));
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

        if (!ready || !Input.GetMouseButtonDown(0))
            return;

        Ray ray = viewCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, clickDistance, clickLayers, QueryTriggerInteraction.Ignore))
            return;

        PumpRepairPart part = hit.collider.GetComponentInParent<PumpRepairPart>();
        if (part != null && part.BelongsTo(target))
            part.RequestRepair();
    }

    private void Close()
    {
        if (!isOpen)
            return;

        if (transition != null)
            StopCoroutine(transition);
        transition = null;
        transform.SetPositionAndRotation(previousPosition, previousRotation);
        if (look != null) look.enabled = lookWasEnabled;
        if (follow != null) follow.enabled = followWasEnabled;
        if (movement != null) movement.enabled = movementWasEnabled;
        Cursor.lockState = cursorLock;
        Cursor.visible = cursorWasVisible;
        target = null;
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
