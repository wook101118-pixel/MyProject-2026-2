using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum GameCursorType
{
    Default = 0,
    Interaction = 1,
    TowerPlacementHover = Interaction,
    Dragging = 2,
    InteractionBlocked = 3,
    SkillTargeting = 4
}

[DisallowMultipleComponent]
public class GameCursorController : MonoBehaviour
{
    private struct CursorRequest
    {
        public Object requester;
        public GameCursorType cursorType;
    }

    [Header("Cursor Textures")]
    [Tooltip("Cursor used during normal gameplay. Expected asset: Cursor_01.")]
    [SerializeField] private Texture2D defaultCursor;

    [Tooltip("Cursor used when hovering a tower placement tile or holding the middle mouse button. Expected asset: Cursor_02.")]
    [FormerlySerializedAs("towerPlacementHoverCursor")]
    [SerializeField] private Texture2D interactionCursor;

    [Tooltip("Cursor used when hovering a tower placement tile while holding the middle mouse button. Expected asset: Cursor_03.")]
    [SerializeField] private Texture2D blockedInteractionCursor;

    [Tooltip("Optional cursor used while choosing a skill target. Falls back to the interaction cursor.")]
    [SerializeField] private Texture2D skillTargetingCursor;

    [Header("Hotspots")]
    [Tooltip("Click point for the default cursor. Adjust this to the visible arrow tip.")]
    [SerializeField] private Vector2 defaultHotspot = new Vector2(22f, 16f);

    [Tooltip("Click point for Cursor_02. Adjust this to the visible fingertip.")]
    [FormerlySerializedAs("towerPlacementHoverHotspot")]
    [SerializeField] private Vector2 interactionHotspot = new Vector2(24f, 14f);

    [Tooltip("Click point for Cursor_03. Adjust this to the visible fingertip.")]
    [SerializeField] private Vector2 blockedInteractionHotspot = new Vector2(24f, 14f);

    [SerializeField] private Vector2 skillTargetingHotspot = new Vector2(24f, 14f);

    [Header("Settings")]
    [SerializeField] private CursorMode cursorMode = CursorMode.Auto;

    [Tooltip("Apply Cursor_01 when this component becomes active.")]
    [SerializeField] private bool applyDefaultOnEnable = true;

    private readonly List<CursorRequest> requests = new List<CursorRequest>();
    private GameCursorType appliedCursorType = (GameCursorType)(-1);
    private Texture2D appliedTexture;
    private Vector2 appliedHotspot;
    private bool warnedMissingDefaultCursor;
    private bool warnedMissingInteractionCursor;
    private bool warnedMissingBlockedInteractionCursor;

    private void OnEnable()
    {
        if (applyDefaultOnEnable)
        {
            ApplyCursor(GetHighestPriorityCursorType(), true);
        }
    }

    private void OnDisable()
    {
        requests.Clear();
        ApplyCursor(GameCursorType.Default, true);
    }

    private void LateUpdate()
    {
        if (RemoveDeadRequests())
        {
            ApplyCursor(GetHighestPriorityCursorType(), false);
        }
    }

    public void RequestCursor(GameCursorType cursorType, Object requester)
    {
        if (requester == null)
        {
            Debug.LogWarning($"{nameof(GameCursorController)} received a cursor request without a requester.", this);
            return;
        }

        for (int i = 0; i < requests.Count; i++)
        {
            CursorRequest request = requests[i];
            if (request.requester != requester)
            {
                continue;
            }

            if (request.cursorType == cursorType)
            {
                return;
            }

            request.cursorType = cursorType;
            requests[i] = request;
            ApplyCursor(GetHighestPriorityCursorType(), false);
            return;
        }

        requests.Add(new CursorRequest
        {
            requester = requester,
            cursorType = cursorType
        });

        ApplyCursor(GetHighestPriorityCursorType(), false);
    }

    public void ClearCursorRequest(Object requester)
    {
        if (requester == null)
        {
            return;
        }

        bool removed = false;
        for (int i = requests.Count - 1; i >= 0; i--)
        {
            if (requests[i].requester == requester)
            {
                requests.RemoveAt(i);
                removed = true;
            }
        }

        if (removed)
        {
            ApplyCursor(GetHighestPriorityCursorType(), false);
        }
    }

    private GameCursorType GetHighestPriorityCursorType()
    {
        RemoveDeadRequests();

        GameCursorType cursorType = GameCursorType.Default;
        int highestPriority = GetPriority(cursorType);

        for (int i = 0; i < requests.Count; i++)
        {
            int priority = GetPriority(requests[i].cursorType);
            if (priority > highestPriority)
            {
                highestPriority = priority;
                cursorType = requests[i].cursorType;
            }
        }

        return cursorType;
    }

    private bool RemoveDeadRequests()
    {
        bool removed = false;
        for (int i = requests.Count - 1; i >= 0; i--)
        {
            if (requests[i].requester == null)
            {
                requests.RemoveAt(i);
                removed = true;
            }
        }

        return removed;
    }

    private int GetPriority(GameCursorType cursorType)
    {
        switch (cursorType)
        {
            case GameCursorType.Dragging:
                return 200;
            case GameCursorType.SkillTargeting:
                return 175;
            case GameCursorType.InteractionBlocked:
                return 150;
            case GameCursorType.Interaction:
                return 100;
            default:
                return 0;
        }
    }

    private void ApplyCursor(GameCursorType cursorType, bool force)
    {
        GetCursorData(cursorType, out Texture2D texture, out Vector2 hotspot);

        if (texture == null)
        {
            WarnMissingDefaultCursor();
            return;
        }

        if (force == false &&
            appliedCursorType == cursorType &&
            appliedTexture == texture &&
            appliedHotspot == hotspot)
        {
            return;
        }

        Cursor.SetCursor(texture, hotspot, cursorMode);
        appliedCursorType = cursorType;
        appliedTexture = texture;
        appliedHotspot = hotspot;
    }

    private void GetCursorData(GameCursorType cursorType, out Texture2D texture, out Vector2 hotspot)
    {
        switch (cursorType)
        {
            case GameCursorType.SkillTargeting:
                texture = skillTargetingCursor != null
                    ? skillTargetingCursor
                    : interactionCursor != null ? interactionCursor : defaultCursor;
                hotspot = skillTargetingCursor != null
                    ? skillTargetingHotspot
                    : interactionCursor != null ? interactionHotspot : defaultHotspot;
                break;
            case GameCursorType.Interaction:
                if (interactionCursor == null)
                {
                    WarnMissingInteractionCursor();
                }

                texture = interactionCursor != null ? interactionCursor : defaultCursor;
                hotspot = interactionCursor != null ? interactionHotspot : defaultHotspot;
                break;
            case GameCursorType.InteractionBlocked:
                if (blockedInteractionCursor == null)
                {
                    WarnMissingBlockedInteractionCursor();
                }

                texture = blockedInteractionCursor != null ? blockedInteractionCursor : defaultCursor;
                hotspot = blockedInteractionCursor != null ? blockedInteractionHotspot : defaultHotspot;
                break;
            case GameCursorType.Dragging:
                texture = defaultCursor;
                hotspot = defaultHotspot;
                break;
            default:
                texture = defaultCursor;
                hotspot = defaultHotspot;
                break;
        }
    }

    private void WarnMissingDefaultCursor()
    {
        if (warnedMissingDefaultCursor)
        {
            return;
        }

        Debug.LogWarning($"{nameof(GameCursorController)} on {name} needs a Default Cursor texture.", this);
        warnedMissingDefaultCursor = true;
    }

    private void WarnMissingInteractionCursor()
    {
        if (warnedMissingInteractionCursor)
        {
            return;
        }

        Debug.LogWarning($"{nameof(GameCursorController)} on {name} has no Interaction Cursor texture. Falling back to the Default Cursor.", this);
        warnedMissingInteractionCursor = true;
    }

    private void WarnMissingBlockedInteractionCursor()
    {
        if (warnedMissingBlockedInteractionCursor)
        {
            return;
        }

        Debug.LogWarning($"{nameof(GameCursorController)} on {name} has no Blocked Interaction Cursor texture. Falling back to the Default Cursor.", this);
        warnedMissingBlockedInteractionCursor = true;
    }
}
