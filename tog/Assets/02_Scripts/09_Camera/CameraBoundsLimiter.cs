using UnityEngine;

public interface ICameraPositionLimiter
{
    Vector3 ClampPosition(Vector3 desiredPosition, Camera targetCamera);
}

[DisallowMultipleComponent]
public class CameraBoundsLimiter : MonoBehaviour, ICameraPositionLimiter
{
    [Header("Bounds")]
    [Tooltip("When disabled, the camera position is not clamped.")]
    [SerializeField] private bool useCameraBounds = true;

    [Tooltip("Bottom-left world position of the playable camera area.")]
    [SerializeField] private Vector2 minimumPosition = new Vector2(-50f, -50f);

    [Tooltip("Top-right world position of the playable camera area.")]
    [SerializeField] private Vector2 maximumPosition = new Vector2(50f, 50f);

    public bool UseCameraBounds => useCameraBounds;
    public Vector2 MinimumPosition => minimumPosition;
    public Vector2 MaximumPosition => maximumPosition;

    public Vector3 ClampPosition(Vector3 desiredPosition, Camera targetCamera)
    {
        if (useCameraBounds == false || targetCamera == null || targetCamera.orthographic == false)
        {
            return desiredPosition;
        }

        float verticalExtent = targetCamera.orthographicSize;
        float horizontalExtent = verticalExtent * targetCamera.aspect;

        float minX = minimumPosition.x + horizontalExtent;
        float maxX = maximumPosition.x - horizontalExtent;
        float minY = minimumPosition.y + verticalExtent;
        float maxY = maximumPosition.y - verticalExtent;

        float clampedX = ClampAxis(desiredPosition.x, minX, maxX, minimumPosition.x, maximumPosition.x);
        float clampedY = ClampAxis(desiredPosition.y, minY, maxY, minimumPosition.y, maximumPosition.y);

        return new Vector3(clampedX, clampedY, desiredPosition.z);
    }

    private float ClampAxis(float value, float minCenter, float maxCenter, float boundsMin, float boundsMax)
    {
        if (minCenter > maxCenter)
        {
            return (boundsMin + boundsMax) * 0.5f;
        }

        return Mathf.Clamp(value, minCenter, maxCenter);
    }

    private void OnValidate()
    {
        if (minimumPosition.x > maximumPosition.x)
        {
            float previousMinimumX = minimumPosition.x;
            minimumPosition.x = maximumPosition.x;
            maximumPosition.x = previousMinimumX;
        }

        if (minimumPosition.y > maximumPosition.y)
        {
            float previousMinimumY = minimumPosition.y;
            minimumPosition.y = maximumPosition.y;
            maximumPosition.y = previousMinimumY;
        }
    }
}
