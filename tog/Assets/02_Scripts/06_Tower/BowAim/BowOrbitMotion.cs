using UnityEngine;

public sealed class BowOrbitMotion
{
    public float GetTargetAngle(Vector2 direction, float fallbackAngle)
    {
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return fallbackAngle;
        }

        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    public float SmoothAngle(
        float currentAngle,
        float targetAngle,
        ref float angularVelocity,
        float smoothTime,
        float maxAngularSpeed)
    {
        return Mathf.SmoothDampAngle(
            currentAngle,
            targetAngle,
            ref angularVelocity,
            Mathf.Max(0.0001f, smoothTime),
            Mathf.Max(0.01f, maxAngularSpeed),
            Time.deltaTime);
    }

    public bool IsFacingLeft(float angle)
    {
        return Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
    }

    public Vector2 GetOrbitPosition(
        float angle,
        Vector2 centerOffset,
        Vector2 orbitRadii)
    {
        float radians = angle * Mathf.Deg2Rad;
        return centerOffset + new Vector2(
            Mathf.Cos(radians) * Mathf.Max(0f, orbitRadii.x),
            Mathf.Sin(radians) * Mathf.Max(0f, orbitRadii.y));
    }

    public bool ResolveFacingLeft(
        float horizontalDelta,
        float deadZone,
        bool previousFacingLeft)
    {
        float threshold = Mathf.Max(0f, deadZone);
        if (horizontalDelta < -threshold)
        {
            return true;
        }

        if (horizontalDelta > threshold)
        {
            return false;
        }

        return previousFacingLeft;
    }

    public bool ResolveBowInFront(float angle, bool previousInFront)
    {
        float verticalDirection = Mathf.Sin(angle * Mathf.Deg2Rad);
        if (verticalDirection < -0.001f)
        {
            return true;
        }

        if (verticalDirection > 0.001f)
        {
            return false;
        }

        return previousInFront;
    }
}
