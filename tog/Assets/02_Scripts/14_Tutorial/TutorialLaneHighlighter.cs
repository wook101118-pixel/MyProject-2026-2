using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TutorialLaneHighlighter : MonoBehaviour
{
    [SerializeField] private LineRenderer laneRenderer;
    [SerializeField] private LineRenderer areaRenderer;
    [SerializeField] private Color laneColor = new Color(1f, 0.82f, 0.1f, 0.9f);
    [SerializeField] private Color areaColor = new Color(0.2f, 1f, 0.45f, 0.9f);
    [SerializeField] private float pulseSpeed = 3f;

    private void Update()
    {
        float pulse = 0.09f + (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.025f;
        if (laneRenderer != null) laneRenderer.widthMultiplier = pulse;
        if (areaRenderer != null) areaRenderer.widthMultiplier = pulse;
    }

    public void ShowLane(IReadOnlyList<Transform> points)
    {
        HideArea();
        if (laneRenderer == null || points == null || points.Count < 2)
        {
            HideLane();
            return;
        }

        laneRenderer.gameObject.SetActive(true);
        laneRenderer.positionCount = points.Count;
        laneRenderer.startColor = laneColor;
        laneRenderer.endColor = laneColor;
        for (int i = 0; i < points.Count; i++)
        {
            laneRenderer.SetPosition(i, points[i].position);
        }
    }

    public void ShowArea(Collider2D area)
    {
        if (area == null || areaRenderer == null)
        {
            HideArea();
            return;
        }

        Bounds bounds = area.bounds;
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3[] points =
        {
            new Vector3(min.x, min.y), new Vector3(max.x, min.y),
            new Vector3(max.x, max.y), new Vector3(min.x, max.y), new Vector3(min.x, min.y)
        };
        areaRenderer.gameObject.SetActive(true);
        areaRenderer.positionCount = points.Length;
        areaRenderer.startColor = areaColor;
        areaRenderer.endColor = areaColor;
        areaRenderer.SetPositions(points);
    }

    public void ShowTile(Tile tile)
    {
        ShowArea(tile != null ? tile.GetComponent<Collider2D>() : null);
    }

    public void HideAll()
    {
        HideLane();
        HideArea();
    }

    public void HideLane()
    {
        if (laneRenderer != null) laneRenderer.gameObject.SetActive(false);
    }

    public void HideArea()
    {
        if (areaRenderer != null) areaRenderer.gameObject.SetActive(false);
    }
}
