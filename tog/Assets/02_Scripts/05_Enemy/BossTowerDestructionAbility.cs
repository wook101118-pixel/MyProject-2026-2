using System.Collections;
using System.Collections.Generic;
using _02_Scripts._03_Manager;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossTowerDestructionAbility : MonoBehaviour
{
    [Min(0.05f)]
    [SerializeField] private float noTargetRetryInterval = 0.5f;

    private readonly List<ITowerDestructible> candidates = new List<ITowerDestructible>();
    private Enemy owner;
    private BossTowerDestructionAbilityData data;
    private TowerSpawner towerRegistry;
    private GameTimeController gameTimeController;
    private WaveManager waveManager;
    private GameAudioService audioService;
    private float attackRange;
    private Coroutine abilityRoutine;

    public void Configure(
        Enemy abilityOwner,
        BossTowerDestructionAbilityData abilityData,
        TowerSpawner registry,
        GameTimeController timeController,
        WaveManager stageWaveManager,
        GameAudioService stageAudioService)
    {
        StopAbility();
        owner = abilityOwner;
        data = abilityData;
        attackRange = data != null ? data.AttackRange : 0f;
        towerRegistry = registry;
        gameTimeController = timeController;
        waveManager = stageWaveManager;
        audioService = stageAudioService;

        if (CanRunProfile())
        {
            abilityRoutine = StartCoroutine(AbilityLoop());
        }
    }

    private IEnumerator AbilityLoop()
    {
        yield return WaitWhileActive(data.FirstCastDelay);

        while (CanRunProfile())
        {
            if (CanCastNow() == false || TryChooseTarget(out ITowerDestructible target) == false)
            {
                yield return WaitWhileActive(noTargetRetryInterval);
                continue;
            }

            yield return WaitWhileActive(data.CastDelay);
            if (CanCastNow() == false || IsTargetStillValid(target) == false)
            {
                continue;
            }

            Vector3 impactPosition = target.TowerTransform.position;
            GameObject vfx = null;
            if (data.LightningVfxPrefab != null)
            {
                vfx = Instantiate(data.LightningVfxPrefab, impactPosition, Quaternion.identity);
            }

            audioService?.PlayWorld(data.SoundId, impactPosition);
            yield return WaitWhileActive(data.ImpactDelay);

            bool destroyed = CanCastNow() && IsTargetStillValid(target) && target.DestroyWithoutRefund();
            if (vfx != null)
            {
                Destroy(vfx, 1f);
            }

            yield return WaitWhileActive(destroyed ? data.Cooldown : noTargetRetryInterval);
        }

        abilityRoutine = null;
    }

    private IEnumerator WaitWhileActive(float duration)
    {
        float elapsed = 0f;
        float wait = Mathf.Max(0f, duration);
        while (elapsed < wait && CanRunProfile())
        {
            if (gameTimeController == null || gameTimeController.IsPaused == false)
            {
                elapsed += Time.deltaTime;
            }

            yield return null;
        }
    }

    private bool TryChooseTarget(out ITowerDestructible target)
    {
        target = null;
        candidates.Clear();
        if (towerRegistry == null)
        {
            return false;
        }

        towerRegistry.RemoveInvalidTowerEntries();
        IReadOnlyList<ITowerDestructible> towers = towerRegistry.ActiveTowers;
        float rangeSqr = attackRange * attackRange;
        for (int i = 0; i < towers.Count; i++)
        {
            ITowerDestructible candidate = towers[i];
            if (IsTargetStillValid(candidate) == false)
            {
                continue;
            }

            if (((Vector2)candidate.TowerTransform.position - (Vector2)transform.position).sqrMagnitude <= rangeSqr)
            {
                candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0)
        {
            return false;
        }

        target = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    private bool IsTargetStillValid(ITowerDestructible target)
    {
        return target != null && target.TowerGameObject != null && target.IsValidDestructionTarget;
    }

    private bool CanRunProfile()
    {
        return data != null && data.AbilityEnabled && owner != null && owner.gameObject.activeInHierarchy;
    }

    private bool CanCastNow()
    {
        if (CanRunProfile() == false ||
            owner.IsAlive == false ||
            owner.IsPausedForIntro ||
            owner.IsBlockedByBarracks ||
            gameTimeController != null && gameTimeController.IsPaused)
        {
            return false;
        }

        return waveManager == null || waveManager.CurrentState == WaveState.WaveRunning;
    }

    private void StopAbility()
    {
        if (abilityRoutine != null)
        {
            StopCoroutine(abilityRoutine);
            abilityRoutine = null;
        }

        candidates.Clear();
    }

    private void OnDisable()
    {
        StopAbility();
    }

    private void OnValidate()
    {
        noTargetRetryInterval = Mathf.Max(0.05f, noTargetRetryInterval);
    }
}
