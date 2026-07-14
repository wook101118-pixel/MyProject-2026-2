using UnityEngine;

[DisallowMultipleComponent]
public class StageBgmStarter : MonoBehaviour
{
    [SerializeField] private BgmAudioPlayer bgmPlayer;
    [SerializeField] private SoundId bgmId = SoundId.StageBGM;

    [Tooltip("Scene-entry BGM fade-in duration. The track starts at volume 0 and ramps to its target.")]
    [Min(0f)]
    [SerializeField] private float fadeDuration = 2.5f;

    private void Reset()
    {
        bgmPlayer = GetComponent<BgmAudioPlayer>();
    }

    private void Awake()
    {
        if (bgmPlayer == null)
        {
            bgmPlayer = GetComponent<BgmAudioPlayer>();
        }
    }

    private void Start()
    {
        if (bgmPlayer == null) return;

        bgmPlayer.Play(bgmId, fadeDuration);
    }

    private void OnValidate()
    {
        fadeDuration = Mathf.Max(0f, fadeDuration);
    }
}
