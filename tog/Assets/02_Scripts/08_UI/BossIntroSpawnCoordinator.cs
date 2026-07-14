using _02_Scripts._01_Datas;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossIntroSpawnCoordinator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StageBossIntroTracker stageBossIntroTracker;
    [SerializeField] private BossIntroDirector bossIntroDirector;
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private GameAudioService audioService;

    private IBossIntroControllable activeControllable;
    private bool warnedMissingTracker;
    private bool warnedMissingDirector;
    private bool warnedInvalidBossId;
    private bool ownsPauseRequest;

    public bool IsPlaying => bossIntroDirector != null && bossIntroDirector.IsPlaying;

    public bool HandleSpawnedBoss(BossIntroRequest request, IBossIntroControllable controllable)
    {
        if (request.HasIntroData == false)
        {
            controllable?.ResumeAfterIntro();
            return false;
        }

        BossIntroData introData = request.IntroData;
        if (introData.HasValidBossId == false)
        {
            WarnInvalidBossId(introData);
            controllable?.ResumeAfterIntro();
            return false;
        }

        if (stageBossIntroTracker == null)
        {
            WarnMissingTracker();
            controllable?.ResumeAfterIntro();
            return false;
        }

        // 보스가 실제로 Spawn된 뒤에만 현재 스테이지 첫 등장 기록을 남긴다.
        if (stageBossIntroTracker.TryMarkAsShown(introData.BossId) == false)
        {
            controllable?.ResumeAfterIntro();
            return false;
        }

        if (bossIntroDirector == null)
        {
            WarnMissingDirector();
            controllable?.ResumeAfterIntro();
            return false;
        }

        if (bossIntroDirector.IsPlaying)
        {
            bossIntroDirector.CancelActiveIntro(true);
        }

        BeginIntroPause();
        controllable?.PauseForIntro();
        activeControllable = controllable;

        bossIntroDirector.Play(request, () =>
        {
            if (ReferenceEquals(activeControllable, controllable))
            {
                activeControllable = null;
            }

            controllable?.ResumeAfterIntro();
            EndIntroPause(true);
        });

        return true;
    }

    private void OnDisable()
    {
        if (bossIntroDirector != null && bossIntroDirector.IsPlaying)
        {
            bossIntroDirector.CancelActiveIntro(false);
        }

        activeControllable?.ResumeAfterIntro();
        activeControllable = null;
        EndIntroPause(false);
    }

    private void OnDestroy()
    {
        activeControllable?.ResumeAfterIntro();
        activeControllable = null;
        EndIntroPause(false);
    }

    private void BeginIntroPause()
    {
        if (ownsPauseRequest)
        {
            return;
        }

        ownsPauseRequest = gameTimeController != null && gameTimeController.RequestPause(this);
        audioService?.PlayImportant(SoundId.BossIntroStart);
    }

    private void EndIntroPause(bool playEndSound)
    {
        if (ownsPauseRequest == false)
        {
            return;
        }

        gameTimeController?.ReleasePause(this);
        ownsPauseRequest = false;
        if (playEndSound)
        {
            audioService?.PlayImportant(SoundId.BossIntroEnd);
        }
    }

    private void WarnMissingTracker()
    {
        if (warnedMissingTracker)
        {
            return;
        }

        Debug.LogWarning($"{nameof(BossIntroSpawnCoordinator)} on {name} needs a StageBossIntroTracker reference.", this);
        warnedMissingTracker = true;
    }

    private void WarnMissingDirector()
    {
        if (warnedMissingDirector)
        {
            return;
        }

        Debug.LogWarning($"{nameof(BossIntroSpawnCoordinator)} on {name} needs a BossIntroDirector reference.", this);
        warnedMissingDirector = true;
    }

    private void WarnInvalidBossId(BossIntroData introData)
    {
        if (warnedInvalidBossId)
        {
            return;
        }

        string dataName = introData != null ? introData.name : "null";
        Debug.LogWarning($"{nameof(BossIntroSpawnCoordinator)} ignored BossIntroData '{dataName}' because Boss Id is empty.", this);
        warnedInvalidBossId = true;
    }
}
