using UnityEngine;

[DisallowMultipleComponent]
public class BowOrbitAim : MonoBehaviour
{
    [Header("Orbit References")]
    [SerializeField] private Transform bow;
    [SerializeField] private Transform orbitCenter;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private Transform target;

    [Header("Renderers")]
    [SerializeField] private SpriteRenderer characterRenderer;
    [SerializeField] private SpriteRenderer bowRenderer;

    [Header("Orbit")]
    [SerializeField] private Vector2 orbitRadii = new Vector2(0.3f, 0.3f);
    [SerializeField] private Vector2 orbitCenterOffset;

    [Header("Aim")]
    [SerializeField] private float idleAngle;
    [SerializeField] private float rotationSmoothTime = 0.08f;
    [SerializeField] private float maxAngularSpeed = 720f;
    [SerializeField] private float bowSpriteRotationOffset = -180f;
    [SerializeField] private float projectileDirectionOffset;

    [Header("Facing")]
    [SerializeField] private bool flipCharacterXWhenFacingLeft = true;
    [SerializeField] private float horizontalFacingDeadZone = 0.08f;

    [Header("Bow Sorting")]
    [SerializeField] private int frontSortingOrder = 5;
    [SerializeField] private int backSortingOrder = 2;

    private readonly BowOrbitMotion orbitMotion = new BowOrbitMotion();
    private readonly BowTransformApplier transformApplier = new BowTransformApplier();

    private float currentAngle;
    private float currentAngularVelocity;
    private bool characterFacesLeft;
    private bool bowInFront;
    private bool initialized;

    public Transform Bow => bow;
    public Transform OrbitCenter => orbitCenter;
    public Transform ProjectileSpawnPoint => projectileSpawnPoint;
    public Transform Target => target;
    public SpriteRenderer CharacterRenderer => characterRenderer;
    public SpriteRenderer BowRenderer => bowRenderer;
    public Vector2 OrbitRadii => orbitRadii;
    public Vector2 OrbitCenterOffset => orbitCenterOffset;
    public float BowSpriteRotationOffset => bowSpriteRotationOffset;
    public float HorizontalFacingDeadZone => horizontalFacingDeadZone;
    public int FrontSortingOrder => frontSortingOrder;
    public int BackSortingOrder => backSortingOrder;
    public bool CharacterFacesLeft => characterFacesLeft;
    public bool BowInFront => bowInFront;
    public float IdleAngle => idleAngle;
    public float CurrentAimAngle => currentAngle;
    public float OrbitDistance => bow != null && orbitCenter != null
        ? Vector2.Distance(bow.position, orbitCenter.position)
        : 0f;
    public Vector2 BowFiringDirection
    {
        get
        {
            if (bow == null)
            {
                return Vector2.zero;
            }

            return Quaternion.Euler(0f, 0f, -bowSpriteRotationOffset) * bow.right;
        }
    }
    public Vector2 ProjectileFiringDirection => projectileSpawnPoint != null
        ? projectileSpawnPoint.right
        : Vector2.zero;

    public void SetTarget(Transform newTarget)
    {
        if (newTarget == null)
        {
            ClearTarget();
            return;
        }

        target = newTarget;
    }

    public void ClearTarget()
    {
        target = null;
    }

    public void ResetPose()
    {
        if (ValidateReferences(false) == false)
        {
            return;
        }

        currentAngle = idleAngle;
        currentAngularVelocity = 0f;
        bowInFront = true;
        characterFacesLeft = orbitMotion.ResolveFacingLeft(
            Mathf.Cos(idleAngle * Mathf.Deg2Rad),
            horizontalFacingDeadZone,
            false);
        ApplyBowTransform(currentAngle, characterFacesLeft);
    }

    public void RefreshVisualState()
    {
        if (ValidateReferences(false))
        {
            ApplyBowTransform(currentAngle, characterFacesLeft);
        }
    }

    private void Awake()
    {
        initialized = ValidateReferences(true);
        if (initialized == false)
        {
            enabled = false;
            return;
        }

        ResetPose();
    }

    private void OnEnable()
    {
        if (initialized)
        {
            ResetPose();
        }
    }

    private void LateUpdate()
    {
        bool hasTarget = target != null && target.gameObject.activeInHierarchy;
        Vector2 direction = Vector2.zero;
        float targetAngle = idleAngle;

        if (hasTarget)
        {
            direction = target.position - orbitCenter.position;
            targetAngle = orbitMotion.GetTargetAngle(direction, currentAngle);
            characterFacesLeft = orbitMotion.ResolveFacingLeft(
                direction.x,
                horizontalFacingDeadZone,
                characterFacesLeft);
        }
        else
        {
            target = null;
        }

        currentAngle = orbitMotion.SmoothAngle(
            currentAngle,
            targetAngle,
            ref currentAngularVelocity,
            rotationSmoothTime,
            maxAngularSpeed);

        ApplyBowTransform(currentAngle, characterFacesLeft);
    }

    private void ApplyBowTransform(float aimAngle, bool facingLeft)
    {
        Vector2 orbitPosition = orbitMotion.GetOrbitPosition(
            aimAngle,
            orbitCenterOffset,
            orbitRadii);
        bowInFront = orbitMotion.ResolveBowInFront(aimAngle, bowInFront);

        transformApplier.Apply(
            bow,
            projectileSpawnPoint,
            orbitPosition,
            aimAngle,
            bowSpriteRotationOffset,
            projectileDirectionOffset,
            characterRenderer,
            bowRenderer,
            facingLeft,
            flipCharacterXWhenFacingLeft,
            bowInFront,
            frontSortingOrder,
            backSortingOrder);
    }

    private bool ValidateReferences(bool logWarnings)
    {
        bool valid = bow != null &&
                     orbitCenter != null &&
                     projectileSpawnPoint != null &&
                     bow.parent == orbitCenter &&
                     projectileSpawnPoint.IsChildOf(bow);
        if (valid || logWarnings == false)
        {
            return valid;
        }

        Debug.LogWarning(
            $"{nameof(BowOrbitAim)} on {name} needs serialized bow, orbitCenter, and projectileSpawnPoint " +
            "references. Bow must be a direct child of OrbitCenter and ProjectileSpawnPoint must remain under Bow.",
            this);
        return false;
    }

    private void OnDisable()
    {
        target = null;
        ResetPose();
    }

    private void OnValidate()
    {
        orbitRadii.x = Mathf.Max(0f, orbitRadii.x);
        orbitRadii.y = Mathf.Max(0f, orbitRadii.y);
        rotationSmoothTime = Mathf.Max(0.0001f, rotationSmoothTime);
        maxAngularSpeed = Mathf.Max(0.01f, maxAngularSpeed);
        horizontalFacingDeadZone = Mathf.Max(0f, horizontalFacingDeadZone);
    }

    private void OnDrawGizmosSelected()
    {
        if (orbitCenter == null)
        {
            return;
        }

        BowOrbitGizmoDrawer.Draw(
            orbitCenter.TransformPoint(orbitCenterOffset),
            orbitRadii.x,
            orbitRadii.y,
            0f,
            target);

        if (projectileSpawnPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(
                projectileSpawnPoint.position,
                projectileSpawnPoint.position + (Vector3)ProjectileFiringDirection * 0.4f);
        }
    }
}
