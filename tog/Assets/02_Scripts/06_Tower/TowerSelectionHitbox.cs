using UnityEngine;

[DisallowMultipleComponent]
public class TowerSelectionHitbox : MonoBehaviour
{
    private const string HitboxObjectName = "SelectionHitbox";
    private const string SelectionLayerName = "TowerSelectionHitbox";

    [SerializeField] private BoxCollider2D selectionCollider;
    [SerializeField] private Vector2 sizePadding = new Vector2(0.35f, 0.35f);
    [SerializeField] private Vector2 offset;
    [SerializeField] private Vector2 explicitSize;
    [SerializeField] private bool useSpriteBounds = true;

    private ISelectableTower selectableTower;

    public TowerWeapon TowerWeapon
    {
        get
        {
            return SelectionTarget as TowerWeapon;
        }
    }

    public ISelectableTower SelectionTarget
    {
        get
        {
            if (selectableTower == null)
            {
                selectableTower = ResolveSelectionTarget();
            }

            return selectableTower;
        }
    }

    public Collider2D Collider
    {
        get
        {
            EnsureCollider();
            return selectionCollider;
        }
    }

    private void Awake()
    {
        EnsureCollider();
        ApplySettings();
    }

    private void OnValidate()
    {
        sizePadding.x = Mathf.Max(0f, sizePadding.x);
        sizePadding.y = Mathf.Max(0f, sizePadding.y);
        explicitSize.x = Mathf.Max(0f, explicitSize.x);
        explicitSize.y = Mathf.Max(0f, explicitSize.y);

        if (Application.isPlaying && gameObject.scene.IsValid())
        {
            EnsureCollider();
            ApplySettings();
        }
    }

    public void ApplySettings()
    {
        EnsureCollider();

        if (selectionCollider == null)
        {
            return;
        }

        selectionCollider.isTrigger = true;
        selectionCollider.offset = offset;
        selectionCollider.size = GetTargetSize();

        int selectionLayer = LayerMask.NameToLayer(SelectionLayerName);
        if (selectionLayer >= 0)
        {
            selectionCollider.gameObject.layer = selectionLayer;
        }

        Physics2D.SyncTransforms();
    }

    private Vector2 GetTargetSize()
    {
        if (explicitSize.x > 0f && explicitSize.y > 0f)
        {
            return explicitSize;
        }

        if (useSpriteBounds)
        {
            SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                Vector2 spriteSize = spriteRenderer.bounds.size;
                Vector3 rootScale = transform.lossyScale;
                float scaleX = Mathf.Approximately(rootScale.x, 0f) ? 1f : Mathf.Abs(rootScale.x);
                float scaleY = Mathf.Approximately(rootScale.y, 0f) ? 1f : Mathf.Abs(rootScale.y);

                return new Vector2(
                    spriteSize.x / scaleX + sizePadding.x,
                    spriteSize.y / scaleY + sizePadding.y
                );
            }
        }

        return new Vector2(1.8f + sizePadding.x, 2.1f + sizePadding.y);
    }

    private void EnsureCollider()
    {
        if (selectionCollider != null)
        {
            return;
        }

        Transform hitboxTransform = transform.Find(HitboxObjectName);
        if (hitboxTransform == null)
        {
            GameObject hitboxObject = new GameObject(HitboxObjectName);
            hitboxObject.transform.SetParent(transform, false);
            hitboxTransform = hitboxObject.transform;
        }

        selectionCollider = hitboxTransform.GetComponent<BoxCollider2D>();
        if (selectionCollider == null)
        {
            selectionCollider = hitboxTransform.gameObject.AddComponent<BoxCollider2D>();
        }
    }

    private ISelectableTower ResolveSelectionTarget()
    {
        MonoBehaviour[] behaviours = GetComponentsInParent<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ISelectableTower target)
            {
                return target;
            }
        }

        return null;
    }

    private void OnDisable()
    {
        if (selectionCollider != null)
        {
            selectionCollider.enabled = false;
        }
    }

    private void OnEnable()
    {
        if (selectionCollider != null)
        {
            selectionCollider.enabled = true;
        }
    }
}
