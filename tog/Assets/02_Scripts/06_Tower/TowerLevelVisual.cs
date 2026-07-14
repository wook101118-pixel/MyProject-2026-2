using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TowerLevelVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer targetRenderer;

    public SpriteRenderer TargetRenderer => targetRenderer;

    private readonly HashSet<int> warnedMissingSpriteLevels = new HashSet<int>();
    private bool warnedMissingRenderer;

    public void Apply(Sprite worldSprite, int level)
    {
        if (targetRenderer == null)
        {
            if (warnedMissingRenderer == false)
            {
                warnedMissingRenderer = true;
                Debug.LogWarning($"{nameof(TowerLevelVisual)} on {name} needs a target SpriteRenderer.", this);
            }

            return;
        }

        if (worldSprite == null)
        {
            if (warnedMissingSpriteLevels.Add(level))
            {
                Debug.LogWarning(
                    $"{nameof(TowerLevelVisual)} on {name} has no world Sprite for level {level}. " +
                    "The current tower appearance was kept.",
                    this);
            }

            return;
        }

        targetRenderer.sprite = worldSprite;
    }
}
