using UnityEngine;

[DisallowMultipleComponent]
public sealed class SkillTargetPreview : MonoBehaviour
{
    [SerializeField] private LineRenderer circleRenderer;
    [SerializeField] private GameCursorController cursorController;
    [SerializeField] private Color validColor = new Color(0.2f, 1f, 0.35f, 0.85f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.2f, 0.15f, 0.85f);
    [Min(8)]
    [SerializeField] private int segmentCount = 48;

    private bool visible;
    private bool cursorRequested;
    private float radius;

    private void Awake()
    {
        Hide();
    }

    public void Show(float effectRadius)
    {
        radius = Mathf.Max(0.1f, effectRadius);
        visible = true;
        EnsureRenderer();
        if (circleRenderer != null)
        {
            circleRenderer.gameObject.SetActive(true);
        }

        if (cursorController != null)
        {
            cursorController.RequestCursor(GameCursorType.SkillTargeting, this);
            cursorRequested = true;
        }
    }

    public void SetTarget(Vector3 worldPosition, bool isValid)
    {
        if (visible == false)
        {
            return;
        }

        transform.position = new Vector3(worldPosition.x, worldPosition.y, transform.position.z);
        DrawCircle(isValid ? validColor : invalidColor);
    }

    public void Hide()
    {
        visible = false;
        if (circleRenderer != null)
        {
            circleRenderer.gameObject.SetActive(false);
        }

        if (cursorRequested && cursorController != null)
        {
            cursorController.ClearCursorRequest(this);
        }

        cursorRequested = false;
    }

    private void OnDisable()
    {
        Hide();
    }

    private void DrawCircle(Color color)
    {
        EnsureRenderer();
        if (circleRenderer == null)
        {
            return;
        }

        int points = Mathf.Max(8, segmentCount);
        circleRenderer.positionCount = points + 1;
        circleRenderer.startColor = color;
        circleRenderer.endColor = color;

        for (int i = 0; i <= points; i++)
        {
            float angle = i * Mathf.PI * 2f / points;
            circleRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }
    }

    private void EnsureRenderer()
    {
        if (circleRenderer == null)
        {
            circleRenderer = GetComponent<LineRenderer>();
        }

        if (circleRenderer == null)
        {
            return;
        }

        circleRenderer.useWorldSpace = false;
        circleRenderer.loop = false;
        circleRenderer.widthMultiplier = 0.06f;
        circleRenderer.sortingOrder = 32000;
    }

    private void OnValidate()
    {
        segmentCount = Mathf.Max(8, segmentCount);
    }
}
