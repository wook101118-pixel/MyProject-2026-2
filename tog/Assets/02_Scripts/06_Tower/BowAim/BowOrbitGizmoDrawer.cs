using UnityEngine;

public static class BowOrbitGizmoDrawer
{
    public static void Draw(Vector3 center, float orbitRadiusX, float orbitRadiusY, float attackRange, Transform target)
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, 0.035f);
        DrawWireEllipse(center, orbitRadiusX, orbitRadiusY);

        Gizmos.color = Color.yellow;
        DrawWireEllipse(center, attackRange, attackRange);

        if (target == null)
        {
            return;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawLine(center, target.position);
    }

    private static void DrawWireEllipse(Vector3 center, float radiusX, float radiusY)
    {
        const int segmentCount = 64;

        if (radiusX <= 0f || radiusY <= 0f)
        {
            return;
        }

        Vector3 previousPoint = center + new Vector3(radiusX, 0f, 0f);

        for (int i = 1; i <= segmentCount; i++)
        {
            float angle = i / (float)segmentCount * Mathf.PI * 2f;
            Vector3 nextPoint = center + new Vector3(
                Mathf.Cos(angle) * radiusX,
                Mathf.Sin(angle) * radiusY,
                0f
            );

            Gizmos.DrawLine(previousPoint, nextPoint);
            previousPoint = nextPoint;
        }
    }
}
