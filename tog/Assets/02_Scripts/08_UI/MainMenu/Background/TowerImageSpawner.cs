using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TowerImageSpawner : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject[] towerPrefabs;
    [SerializeField] private BoxCollider2D deadZone;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private RectTransform visualLayer;

    [Header("Spawn")]
    [Min(0.1f)]
    [SerializeField] private float imageScale = 1f;
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(0.45f, 0.9f);
    [SerializeField] private Vector2 fallSpeedRange = new Vector2(3.5f, 5.5f);
    [SerializeField] private Vector2 tiltAngleRange = new Vector2(-30f, 30f);
    [SerializeField] private Vector2 rotationSpeedRange = new Vector2(-8f, 8f);
    [Min(1)] [SerializeField] private int maxActiveImages = 24;

    [Header("Pool")]
    [Min(0)] [SerializeField] private int initialPoolSizePerPrefab = 3;

    private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
    private readonly List<ActiveTowerImage> activeImages = new List<ActiveTowerImage>();
    private float spawnTimer;
    private bool warnedInvalidSetup;

    public int ActiveCount => activeImages.Count;
    public int TotalSpawnedCount { get; private set; }
    public int TotalReturnedCount { get; private set; }

    public int PooledCount
    {
        get
        {
            int count = 0;
            foreach (Stack<GameObject> pool in pools.Values)
            {
                count += pool.Count;
            }

            return count;
        }
    }

    private void Awake()
    {
        InitializePools();
        ScheduleNextSpawn(true);
        ValidateSetup();
    }

    private void Update()
    {
        if (HasValidSetup() == false)
        {
            ValidateSetup();
            return;
        }

        float deltaTime = Time.unscaledDeltaTime;
        UpdateActiveImages(deltaTime);

        spawnTimer -= deltaTime;
        if (spawnTimer <= 0f && activeImages.Count < maxActiveImages)
        {
            SpawnRandomTowerImage();
            ScheduleNextSpawn(false);
        }
    }

    private void OnDisable()
    {
        ReturnAllActiveImages();
    }

    public bool SpawnRandomTowerImage()
    {
        if (HasValidSetup() == false || activeImages.Count >= maxActiveImages)
        {
            ValidateSetup();
            return false;
        }

        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        GameObject sourcePrefab = towerPrefabs[Random.Range(0, towerPrefabs.Length)];
        Sprite sprite = GetPrefabSprite(sourcePrefab);
        if (spawnPoint == null || sourcePrefab == null || sprite == null)
        {
            ValidateSetup();
            return false;
        }

        GameObject instance = TakeFromPool(sourcePrefab, sprite);
        RectTransform imageRect = instance.GetComponent<RectTransform>();
        Vector3 worldPosition = spawnPoint.position;
        float angle = Random.Range(tiltAngleRange.x, tiltAngleRange.y);

        imageRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        ApplyVisualPositionAndSize(imageRect, sprite, worldPosition);
        instance.SetActive(true);

        activeImages.Add(new ActiveTowerImage(
            sourcePrefab,
            instance,
            imageRect,
            sprite,
            worldPosition,
            Random.Range(fallSpeedRange.x, fallSpeedRange.y),
            Random.Range(rotationSpeedRange.x, rotationSpeedRange.y),
            angle));
        TotalSpawnedCount++;

        return true;
    }

    private void InitializePools()
    {
        pools.Clear();
        if (towerPrefabs == null || visualLayer == null)
        {
            return;
        }

        for (int i = 0; i < towerPrefabs.Length; i++)
        {
            GameObject prefab = towerPrefabs[i];
            Sprite sprite = GetPrefabSprite(prefab);
            if (prefab == null || sprite == null || pools.ContainsKey(prefab))
            {
                continue;
            }

            Stack<GameObject> pool = new Stack<GameObject>(initialPoolSizePerPrefab);
            pools.Add(prefab, pool);
            for (int j = 0; j < initialPoolSizePerPrefab; j++)
            {
                pool.Push(CreatePooledImage(prefab, sprite));
            }
        }
    }

    private GameObject TakeFromPool(GameObject prefab, Sprite sprite)
    {
        if (pools.TryGetValue(prefab, out Stack<GameObject> pool) == false)
        {
            pool = new Stack<GameObject>();
            pools.Add(prefab, pool);
        }

        while (pool.Count > 0)
        {
            GameObject pooled = pool.Pop();
            if (pooled != null)
            {
                return pooled;
            }
        }

        return CreatePooledImage(prefab, sprite);
    }

    private GameObject CreatePooledImage(GameObject prefab, Sprite sprite)
    {
        GameObject instance = new GameObject($"{prefab.name} (Pooled)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = instance.GetComponent<RectTransform>();
        rect.SetParent(visualLayer, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = instance.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        instance.SetActive(false);
        return instance;
    }

    private void UpdateActiveImages(float deltaTime)
    {
        for (int i = activeImages.Count - 1; i >= 0; i--)
        {
            ActiveTowerImage active = activeImages[i];
            active.WorldPosition += Vector3.down * (active.FallSpeed * deltaTime);
            active.Angle += active.RotationSpeed * deltaTime;
            active.RectTransform.localRotation = Quaternion.Euler(0f, 0f, active.Angle);
            ApplyVisualPositionAndSize(active.RectTransform, active.Sprite, active.WorldPosition);

            if (TouchesDeadZone(active))
            {
                ReturnToPool(i);
            }
        }
    }

    private bool TouchesDeadZone(ActiveTowerImage active)
    {
        Bounds spriteBounds = active.Sprite.bounds;
        float radians = active.Angle * Mathf.Deg2Rad;
        float sin = Mathf.Abs(Mathf.Sin(radians));
        float cos = Mathf.Abs(Mathf.Cos(radians));
        float halfWidth = cos * spriteBounds.extents.x + sin * spriteBounds.extents.y;
        float halfHeight = sin * spriteBounds.extents.x + cos * spriteBounds.extents.y;
        Bounds deadZoneBounds = deadZone.bounds;

        bool overlapsHorizontally = active.WorldPosition.x + halfWidth >= deadZoneBounds.min.x &&
                                    active.WorldPosition.x - halfWidth <= deadZoneBounds.max.x;
        return overlapsHorizontally && active.WorldPosition.y - halfHeight <= deadZoneBounds.max.y;
    }

    private void ReturnToPool(int activeIndex)
    {
        ActiveTowerImage active = activeImages[activeIndex];
        activeImages.RemoveAt(activeIndex);
        if (active.Instance == null || visualLayer == null)
        {
            return;
        }

        active.Instance.SetActive(false);
        active.RectTransform.SetParent(visualLayer, false);

        if (pools.TryGetValue(active.SourcePrefab, out Stack<GameObject> pool) == false)
        {
            pool = new Stack<GameObject>();
            pools.Add(active.SourcePrefab, pool);
        }

        pool.Push(active.Instance);
        TotalReturnedCount++;
    }

    private void ReturnAllActiveImages()
    {
        for (int i = activeImages.Count - 1; i >= 0; i--)
        {
            ReturnToPool(i);
        }
    }

    private void ApplyVisualPositionAndSize(RectTransform imageRect, Sprite sprite, Vector3 worldPosition)
    {
        Vector2 localPosition = WorldToVisualPosition(worldPosition);
        Vector2 localRight = WorldToVisualPosition(worldPosition + Vector3.right);
        float visualUnitsPerWorldUnit = Mathf.Abs(localRight.x - localPosition.x);

        imageRect.anchoredPosition = localPosition;
        imageRect.sizeDelta =
            sprite.bounds.size * visualUnitsPerWorldUnit * imageScale;
    }

    private Vector2 WorldToVisualPosition(Vector3 worldPosition)
    {
        Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(worldCamera, worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(visualLayer, screenPosition, null, out Vector2 localPosition);
        return localPosition;
    }

    private static Sprite GetPrefabSprite(GameObject prefab)
    {
        SpriteRenderer renderer = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        return renderer != null ? renderer.sprite : null;
    }

    private void ScheduleNextSpawn(bool spawnImmediately)
    {
        spawnTimer = spawnImmediately ? 0f : Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
    }

    private bool HasValidSetup()
    {
        return spawnPoints != null &&
               spawnPoints.Length == 11 &&
               towerPrefabs != null &&
               towerPrefabs.Length > 0 &&
               deadZone != null &&
               worldCamera != null &&
               visualLayer != null &&
               pools.Count > 0;
    }

    private void ValidateSetup()
    {
        if (warnedInvalidSetup || HasValidSetup())
        {
            return;
        }

        Debug.LogWarning($"{nameof(TowerImageSpawner)} on {name} needs exactly 11 spawn points, tower prefabs with SpriteRenderers, a DeadZone, a Camera, and a UI visual layer.", this);
        warnedInvalidSetup = true;
    }

    private void OnValidate()
    {
        SortRange(ref spawnIntervalRange, 0.01f);
        SortRange(ref fallSpeedRange, 0.01f);
        SortRange(ref tiltAngleRange, -360f);
        SortRange(ref rotationSpeedRange, -360f);
        maxActiveImages = Mathf.Max(1, maxActiveImages);
        initialPoolSizePerPrefab = Mathf.Max(0, initialPoolSizePerPrefab);
    }

    private static void SortRange(ref Vector2 range, float minimum)
    {
        float min = Mathf.Max(minimum, Mathf.Min(range.x, range.y));
        float max = Mathf.Max(min, Mathf.Max(range.x, range.y));
        range = new Vector2(min, max);
    }

    private sealed class ActiveTowerImage
    {
        public ActiveTowerImage(
            GameObject sourcePrefab,
            GameObject instance,
            RectTransform rectTransform,
            Sprite sprite,
            Vector3 worldPosition,
            float fallSpeed,
            float rotationSpeed,
            float angle)
        {
            SourcePrefab = sourcePrefab;
            Instance = instance;
            RectTransform = rectTransform;
            Sprite = sprite;
            WorldPosition = worldPosition;
            FallSpeed = fallSpeed;
            RotationSpeed = rotationSpeed;
            Angle = angle;
        }

        public GameObject SourcePrefab { get; }
        public GameObject Instance { get; }
        public RectTransform RectTransform { get; }
        public Sprite Sprite { get; }
        public float FallSpeed { get; }
        public float RotationSpeed { get; }
        public Vector3 WorldPosition { get; set; }
        public float Angle { get; set; }
    }
}
