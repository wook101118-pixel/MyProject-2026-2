using UnityEngine;

[DisallowMultipleComponent]
public class RangeIndicator2D : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private int segmentCount = 96;
    [SerializeField] private float lineWidth = 0.08f;
    [SerializeField] private Color color = new Color(1f, 0f, 0f, 0.45f);

    private float currentRadius;

    private void Awake()
    {
        EnsureLineRenderer();
        Hide();
    }

    public void Show(Transform target, float radius)
    {
        if (target == null)
        {
            Hide();
            return;
        }

        transform.position = target.position;
        Show(radius);
    }

    public void Show(float radius)
    {
        EnsureLineRenderer();
        currentRadius = Mathf.Max(0f, radius);
        lineRenderer.enabled = true;
        DrawCircle();
    }

    public void Hide()
    {
        if (lineRenderer == null)
        {
            return;
        }

        lineRenderer.enabled = false;
    }

    public void SetColor(Color newColor)
    {
        color = newColor;

        if (lineRenderer == null)
        {
            return;
        }

        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
    }

    public void SetLineWidth(float width)
    {
        lineWidth = Mathf.Max(0.001f, width);
        EnsureLineRenderer();
        lineRenderer.widthMultiplier = lineWidth;
    }

    private void OnValidate()
    {
        segmentCount = Mathf.Max(12, segmentCount);
        lineWidth = Mathf.Max(0.001f, lineWidth);

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = segmentCount;
            lineRenderer.widthMultiplier = lineWidth;
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }
    }

    private void EnsureLineRenderer()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        segmentCount = Mathf.Max(12, segmentCount);
        lineRenderer.useWorldSpace = false;
        lineRenderer.loop = true;
        lineRenderer.positionCount = segmentCount;
        lineRenderer.widthMultiplier = lineWidth;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
        lineRenderer.sortingOrder = 5;

        if (lineRenderer.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                lineRenderer.sharedMaterial = new Material(shader);
            }
        }
    }

    private void DrawCircle()
    {
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i / (float)segmentCount * Mathf.PI * 2f;
            lineRenderer.SetPosition(
                i,
                new Vector3(Mathf.Cos(angle) * currentRadius, Mathf.Sin(angle) * currentRadius, 0f)
            );
        }
    }
}
