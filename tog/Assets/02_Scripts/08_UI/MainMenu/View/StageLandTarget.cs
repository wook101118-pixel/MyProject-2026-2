using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageLandTarget : MonoBehaviour
{
    [SerializeField] private string stageId;
    [SerializeField] private Collider2D hitArea;

    public string StageId => stageId != null ? stageId.Trim() : string.Empty;
    public Collider2D HitArea => hitArea;

    public bool ContainsWorldPoint(Vector2 worldPoint)
    {
        return isActiveAndEnabled && hitArea != null && hitArea.enabled && hitArea.OverlapPoint(worldPoint);
    }

    private void Reset()
    {
        hitArea = GetComponent<Collider2D>();
    }
}
