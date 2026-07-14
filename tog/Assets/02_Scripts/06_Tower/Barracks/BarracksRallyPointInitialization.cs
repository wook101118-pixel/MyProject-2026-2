using System.Collections.Generic;
using _02_Scripts._01_Datas;
using _02_Scripts._03_Manager;
using _02_Scripts._05_Enemy;
using UnityEngine;

public readonly struct PathClosestPointResult
{
    public PathClosestPointResult(
        Vector2 closestPoint,
        Vector2 segmentStart,
        Vector2 segmentEnd,
        float distanceSqr,
        int pathIndex,
        int segmentIndex)
    {
        ClosestPoint = closestPoint;
        SegmentStart = segmentStart;
        SegmentEnd = segmentEnd;
        DistanceSqr = distanceSqr;
        PathIndex = pathIndex;
        SegmentIndex = segmentIndex;
    }

    public Vector2 ClosestPoint { get; }
    public Vector2 SegmentStart { get; }
    public Vector2 SegmentEnd { get; }
    public float DistanceSqr { get; }
    public int PathIndex { get; }
    public int SegmentIndex { get; }
}

public readonly struct BarracksRallyPointInitializationResult
{
    public BarracksRallyPointInitializationResult(
        bool initialized,
        Vector2 requestedPathPoint,
        Vector2 finalRallyPoint,
        PathClosestPointResult closestPoint,
        bool rangeLimited)
    {
        Initialized = initialized;
        RequestedPathPoint = requestedPathPoint;
        FinalRallyPoint = finalRallyPoint;
        ClosestPoint = closestPoint;
        RangeLimited = rangeLimited;
    }

    public bool Initialized { get; }
    public Vector2 RequestedPathPoint { get; }
    public Vector2 FinalRallyPoint { get; }
    public PathClosestPointResult ClosestPoint { get; }
    public bool RangeLimited { get; }
}

public interface IPathClosestPointCalculator
{
    bool TryFindClosestPoint(
        Vector2 point,
        IStagePathProvider pathProvider,
        out PathClosestPointResult result);
}

public sealed class PathClosestPointCalculator : IPathClosestPointCalculator
{
    public bool TryFindClosestPoint(
        Vector2 point,
        IStagePathProvider pathProvider,
        out PathClosestPointResult result)
    {
        result = default;
        if (pathProvider == null || pathProvider.PathCount <= 0)
        {
            return false;
        }

        bool hasClosestPoint = false;
        float bestDistanceSqr = float.PositiveInfinity;
        PathClosestPointResult bestResult = default;

        if (pathProvider is IStagePathIdProvider typedProvider &&
            typedProvider.TryGetPath(StagePathId.Ground, out IReadOnlyList<Transform> groundPath))
        {
            return TryFindClosestPointOnPath(point, groundPath, 0, out result);
        }

        for (int pathIndex = 0; pathIndex < pathProvider.PathCount; pathIndex++)
        {
            if (pathProvider.TryGetPath(pathIndex, out IReadOnlyList<Transform> path) == false ||
                path == null ||
                path.Count < 2)
            {
                continue;
            }

            for (int segmentIndex = 0; segmentIndex < path.Count - 1; segmentIndex++)
            {
                Transform startTransform = path[segmentIndex];
                Transform endTransform = path[segmentIndex + 1];
                if (startTransform == null || endTransform == null)
                {
                    continue;
                }

                Vector2 start = startTransform.position;
                Vector2 end = endTransform.position;
                Vector2 segment = end - start;
                float segmentLengthSqr = segment.sqrMagnitude;
                if (segmentLengthSqr <= Mathf.Epsilon)
                {
                    continue;
                }

                float t = Vector2.Dot(point - start, segment) / segmentLengthSqr;
                t = Mathf.Clamp01(t);

                Vector2 closestPoint = start + segment * t;
                float distanceSqr = (point - closestPoint).sqrMagnitude;

                if (distanceSqr >= bestDistanceSqr)
                {
                    continue;
                }

                hasClosestPoint = true;
                bestDistanceSqr = distanceSqr;
                bestResult = new PathClosestPointResult(
                    closestPoint,
                    start,
                    end,
                    distanceSqr,
                    pathIndex,
                    segmentIndex);
            }
        }

        result = bestResult;
        return hasClosestPoint;
    }

    private static bool TryFindClosestPointOnPath(
        Vector2 point,
        IReadOnlyList<Transform> path,
        int pathIndex,
        out PathClosestPointResult result)
    {
        result = default;
        if (path == null || path.Count < 2)
        {
            return false;
        }

        bool found = false;
        float bestDistanceSqr = float.PositiveInfinity;
        for (int segmentIndex = 0; segmentIndex < path.Count - 1; segmentIndex++)
        {
            Transform startTransform = path[segmentIndex];
            Transform endTransform = path[segmentIndex + 1];
            if (startTransform == null || endTransform == null)
            {
                continue;
            }

            Vector2 start = startTransform.position;
            Vector2 end = endTransform.position;
            Vector2 segment = end - start;
            float lengthSqr = segment.sqrMagnitude;
            if (lengthSqr <= Mathf.Epsilon)
            {
                continue;
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSqr);
            Vector2 closest = start + segment * t;
            float distanceSqr = (point - closest).sqrMagnitude;
            if (distanceSqr >= bestDistanceSqr)
            {
                continue;
            }

            found = true;
            bestDistanceSqr = distanceSqr;
            result = new PathClosestPointResult(closest, start, end, distanceSqr, pathIndex, segmentIndex);
        }

        return found;
    }
}

public interface IBarracksRallyPointInitializer
{
    bool TryInitialize(
        BarracksTower barracksTower,
        IStagePathProvider pathProvider,
        out BarracksRallyPointInitializationResult result);
}

public sealed class BarracksRallyPointInitializer : IBarracksRallyPointInitializer
{
    private const float RangeLimitedEpsilonSqr = 0.0001f;

    private readonly IPathClosestPointCalculator closestPointCalculator;

    public BarracksRallyPointInitializer(IPathClosestPointCalculator calculator)
    {
        closestPointCalculator = calculator;
    }

    public bool TryInitialize(
        BarracksTower barracksTower,
        IStagePathProvider pathProvider,
        out BarracksRallyPointInitializationResult result)
    {
        result = default;
        if (barracksTower == null ||
            closestPointCalculator == null ||
            closestPointCalculator.TryFindClosestPoint(
                barracksTower.TowerTransform.position,
                pathProvider,
                out PathClosestPointResult closestPoint) == false)
        {
            return false;
        }

        Vector2 requestedPathPoint = closestPoint.ClosestPoint;
        barracksTower.SetRallyPoint(requestedPathPoint);

        Vector2 finalRallyPoint = barracksTower.RallyPoint;
        bool rangeLimited = (finalRallyPoint - requestedPathPoint).sqrMagnitude > RangeLimitedEpsilonSqr;
        result = new BarracksRallyPointInitializationResult(
            true,
            requestedPathPoint,
            finalRallyPoint,
            closestPoint,
            rangeLimited);

        return true;
    }
}

public sealed class BarracksInitializationContext
{
    public BarracksInitializationContext(
        BarracksTowerData data,
        Tile buildTile,
        PlayerGold playerGold,
        WaveManager waveManager,
        EnemySpawner enemySpawner,
        GameAudioService audioService,
        TowerSpawner towerRegistry,
        IStagePathProvider stagePathProvider,
        IBarracksRallyPointInitializer rallyPointInitializer)
    {
        Data = data;
        BuildTile = buildTile;
        PlayerGold = playerGold;
        WaveManager = waveManager;
        EnemySpawner = enemySpawner;
        AudioService = audioService;
        TowerRegistry = towerRegistry;
        StagePathProvider = stagePathProvider;
        RallyPointInitializer = rallyPointInitializer;
    }

    public BarracksTowerData Data { get; }
    public Tile BuildTile { get; }
    public PlayerGold PlayerGold { get; }
    public WaveManager WaveManager { get; }
    public EnemySpawner EnemySpawner { get; }
    public GameAudioService AudioService { get; }
    public TowerSpawner TowerRegistry { get; }
    public IStagePathProvider StagePathProvider { get; }
    public IBarracksRallyPointInitializer RallyPointInitializer { get; }
}
