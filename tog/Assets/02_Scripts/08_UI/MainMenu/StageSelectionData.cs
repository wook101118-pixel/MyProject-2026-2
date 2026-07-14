using System;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Menu/Stage Selection Data")]
public sealed class StageSelectionData : ScriptableObject
{
    [SerializeField] private StageSelectionEntry[] stages;
    public int Count => stages != null ? stages.Length : 0;
    public StageSelectionEntry Get(int index) => index >= 0 && index < Count ? stages[index] : null;

    public StageSelectionEntry GetById(string stageId)
    {
        if (string.IsNullOrWhiteSpace(stageId) || stages == null)
        {
            return null;
        }

        string trimmedStageId = stageId.Trim();
        for (int i = 0; i < stages.Length; i++)
        {
            StageSelectionEntry entry = stages[i];
            if (entry != null && string.Equals(entry.StageId, trimmedStageId, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }
}

[Serializable]
public sealed class StageSelectionEntry
{
    [SerializeField] private string stageId;
    [SerializeField] private string prerequisiteStageId;
    [SerializeField] private string sceneName;
    [SerializeField] private string displayName;
    [SerializeField] private Sprite thumbnail;

    public string StageId => stageId != null ? stageId.Trim() : string.Empty;
    public string PrerequisiteStageId => prerequisiteStageId != null ? prerequisiteStageId.Trim() : string.Empty;
    public string SceneName => sceneName;
    public string DisplayName => displayName;
    public Sprite Thumbnail => thumbnail;
}
