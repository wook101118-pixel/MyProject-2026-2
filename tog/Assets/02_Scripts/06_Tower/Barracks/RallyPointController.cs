using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class RallyPointController : MonoBehaviour
{
    [SerializeField] private Transform markerRoot;
    [SerializeField] private Collider2D markerCollider;
    [SerializeField] private Camera targetCamera;

    private BarracksTower owner;
    private bool visible;
    private bool dragging;

    private void Awake()
    {
        ResolveReferences();
        SetVisible(false);
    }

    private void Update()
    {
        if (visible == false || owner == null || owner.IsSelected == false)
        {
            CancelDrag();
            return;
        }

        if (Time.timeScale <= 0f)
        {
            CancelDrag();
            return;
        }

        if (Mouse.current == null)
        {
            return;
        }

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector2 worldPosition = ScreenToWorld(screenPosition);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (IsPointerOverUI() == false &&
                markerCollider != null &&
                markerCollider.enabled &&
                markerCollider.OverlapPoint(worldPosition))
            {
                dragging = true;
            }
        }

        if (dragging && Mouse.current.leftButton.isPressed && IsPointerOverUI() == false)
        {
            owner.SetRallyPoint(worldPosition);
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame ||
            dragging && Mouse.current.leftButton.isPressed == false)
        {
            CancelDrag();
        }
    }

    public void Initialize(BarracksTower barracksOwner)
    {
        owner = barracksOwner;
        ResolveReferences();
        UpdateMarkerPosition();
        SetVisible(false);
    }

    public void SetVisible(bool isVisible)
    {
        visible = isVisible;
        ResolveReferences();
        if (markerRoot != null)
        {
            markerRoot.gameObject.SetActive(isVisible);
        }

        if (isVisible == false)
        {
            CancelDrag();
        }
        else
        {
            UpdateMarkerPosition();
        }
    }

    public void UpdateMarkerPosition()
    {
        if (owner == null || markerRoot == null)
        {
            return;
        }

        Vector2 position = owner.RallyPoint;
        markerRoot.position = new Vector3(position.x, position.y, markerRoot.position.z);

        if (dragging == false && markerCollider != null && markerCollider.enabled)
        {
            Physics2D.SyncTransforms();
        }
    }

    public void CancelDrag()
    {
        bool wasDragging = dragging;
        dragging = false;

        if (wasDragging &&
            markerCollider != null &&
            markerCollider.enabled &&
            markerCollider.gameObject.activeInHierarchy)
        {
            Physics2D.SyncTransforms();
        }
    }

    private void OnDisable()
    {
        CancelDrag();
    }

    private void ResolveReferences()
    {
        if (markerRoot == null)
        {
            Transform child = transform.Find("RallyPoint");
            markerRoot = child != null ? child : transform;
        }

        if (markerCollider == null && markerRoot != null)
        {
            markerCollider = markerRoot.GetComponent<Collider2D>();
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private Vector2 ScreenToWorld(Vector2 screenPosition)
    {
        ResolveReferences();
        if (targetCamera == null)
        {
            return Vector2.zero;
        }

        float distanceToWorldPlane = 0f - targetCamera.transform.position.z;
        Vector3 world = targetCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, distanceToWorldPlane));
        return world;
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
