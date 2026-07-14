using UnityEngine;

[DisallowMultipleComponent]
public sealed class PersistedGameSettingsApplier : MonoBehaviour
{
    [SerializeField] private GameAudioVolumeController volumeController;
    [SerializeField] private bool applyDisplaySettings = true;

    private void Awake()
    {
        GameSettingsData settings = new PlayerPrefsGameSettingsStore().Load(GameSettingsData.Default);
        GameSettingsApplicator.ApplyAudio(settings, volumeController);
        if (applyDisplaySettings)
        {
            GameSettingsApplicator.ApplyDisplay(settings);
        }
    }
}
