using System.Collections.Generic;
using _02_Scripts._01_Datas;
using UnityEngine;

public interface IStagePathProvider
{
    int PathCount { get; }

    bool TryGetPath(int pathIndex, out IReadOnlyList<Transform> points);
}

public interface IStagePathIdProvider
{
    bool TryGetPath(StagePathId pathId, out IReadOnlyList<Transform> points);
}

[System.Serializable]
public sealed class StagePathDefinition
{
    [SerializeField] private StagePathId id;
    [SerializeField] private Transform[] wayPoints;

    public StagePathId Id => id;
    public Transform[] WayPoints => wayPoints;
    public bool IsValid
    {
        get
        {
            if (wayPoints == null || wayPoints.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < wayPoints.Length; i++)
            {
                if (wayPoints[i] == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
