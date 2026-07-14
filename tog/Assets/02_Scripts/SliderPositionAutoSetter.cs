using UnityEngine;

public class SliderPositionAutoSetter : MonoBehaviour
{
    [SerializeField] private Vector3 distance = Vector3.down * 20f;
    [SerializeField, Min(0f)] private float spriteTopGapPixels = 10f;

    private FollowMode followMode;
    private Transform targetTransform;
    private SpriteRenderer targetSpriteRenderer;
    private RectTransform rectTransform;
    private Camera targetCamera;
    private bool warnedAboutUnavailableSpriteRenderer;

    public bool UsesSpriteBounds => followMode == FollowMode.SpriteBounds;
    public bool IsFollowingSpriteBounds => UsesSpriteBounds;
    public SpriteRenderer TargetSpriteRenderer => targetSpriteRenderer;
    public float SpriteTopGapPixels => spriteTopGapPixels;
    public float SpriteBoundsScreenGap => spriteTopGapPixels;

    public void Setup(Transform target, Camera camera)
    {
        followMode = FollowMode.TransformOffset;
        targetTransform = target;
        targetSpriteRenderer = null;
        targetCamera = camera;
        rectTransform = GetComponent<RectTransform>();
        warnedAboutUnavailableSpriteRenderer = false;
        RefreshPosition();
    }

    public void Setup(Transform target, Camera camera, Vector3 screenOffset)
    {
        distance = screenOffset;
        Setup(target, camera);
    }

    public void SetupForSpriteBounds(Transform target, Camera camera, SpriteRenderer spriteRenderer)
    {
        followMode = FollowMode.SpriteBounds;
        targetTransform = target;
        targetSpriteRenderer = spriteRenderer;
        targetCamera = camera;
        rectTransform = GetComponent<RectTransform>();
        warnedAboutUnavailableSpriteRenderer = false;
        RefreshPosition();
    }

    private void LateUpdate()
    {
        RefreshPosition();
    }

    public void RefreshPosition()
    {
        if (targetTransform == null || targetTransform.gameObject.activeInHierarchy == false)
        {
            Destroy(gameObject);
            return;
        }

        if (targetCamera == null || rectTransform == null)
        {
            return;
        }

        if (followMode == FollowMode.SpriteBounds && TryGetSpriteBounds(out Bounds spriteBounds))
        {
            SetSpriteBoundsPosition(spriteBounds);
            return;
        }

        if (followMode == FollowMode.SpriteBounds)
        {
            WarnAboutUnavailableSpriteRendererOnce();
        }

        Vector3 screenPosition = targetCamera.WorldToScreenPoint(targetTransform.position);
        rectTransform.position = screenPosition + distance;
    }

    private bool TryGetSpriteBounds(out Bounds spriteBounds)
    {
        spriteBounds = default;
        if (targetSpriteRenderer == null ||
            targetSpriteRenderer.enabled == false ||
            targetSpriteRenderer.gameObject.activeInHierarchy == false ||
            targetSpriteRenderer.sprite == null)
        {
            return false;
        }

        spriteBounds = targetSpriteRenderer.bounds;
        return true;
    }

    private void SetSpriteBoundsPosition(Bounds spriteBounds)
    {
        Vector3 spriteCenterScreen = targetCamera.WorldToScreenPoint(spriteBounds.center);
        Vector3 spriteTopScreen = targetCamera.WorldToScreenPoint(
            new Vector3(spriteBounds.center.x, spriteBounds.max.y, spriteBounds.center.z));

        float widthPixels = rectTransform.rect.width * Mathf.Abs(rectTransform.lossyScale.x);
        float heightPixels = rectTransform.rect.height * Mathf.Abs(rectTransform.lossyScale.y);
        Vector2 pivot = rectTransform.pivot;

        rectTransform.position = new Vector3(
            spriteCenterScreen.x + (pivot.x - 0.5f) * widthPixels,
            spriteTopScreen.y + spriteTopGapPixels + pivot.y * heightPixels,
            spriteCenterScreen.z);
    }

    private void WarnAboutUnavailableSpriteRendererOnce()
    {
        if (warnedAboutUnavailableSpriteRenderer)
        {
            return;
        }

        warnedAboutUnavailableSpriteRenderer = true;
        Debug.LogWarning(
            $"{nameof(SliderPositionAutoSetter)} on {name} could not use SpriteRenderer bounds for " +
            $"{targetTransform.name}. Falling back to the existing Transform screen offset.",
            this);
    }

    private enum FollowMode
    {
        TransformOffset,
        SpriteBounds
    }
}
