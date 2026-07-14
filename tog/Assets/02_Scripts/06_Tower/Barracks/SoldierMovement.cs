using _02_Scripts._05_Enemy;
using UnityEngine;

[DisallowMultipleComponent]
public class SoldierMovement : MonoBehaviour
{
    [SerializeField] private float arriveDistance = 0.05f;

    private Rigidbody2D body;
    private Vector2 lastDirection = Vector2.right;

    public Vector2 LastDirection => lastDirection;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public bool MoveTowards(Vector2 destination, float speed, float deltaTime)
    {
        Vector2 current = transform.position;
        Vector2 offset = destination - current;
        if (offset.sqrMagnitude <= arriveDistance * arriveDistance)
        {
            Stop();
            transform.position = new Vector3(destination.x, destination.y, transform.position.z);
            return true;
        }

        if (offset.sqrMagnitude > 0.0001f)
        {
            lastDirection = offset.normalized;
        }

        Vector2 nextPosition = Vector2.MoveTowards(current, destination, speed * deltaTime);
        if (body != null && body.bodyType == RigidbodyType2D.Kinematic)
        {
            body.MovePosition(nextPosition);
        }
        else
        {
            transform.position = new Vector3(nextPosition.x, nextPosition.y, transform.position.z);
        }

        return false;
    }

    public void Stop()
    {
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }

    public void ResetMotion()
    {
        Stop();
        lastDirection = Vector2.right;
    }
}
