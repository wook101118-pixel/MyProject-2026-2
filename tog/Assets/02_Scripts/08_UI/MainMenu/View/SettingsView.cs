using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SettingsView : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider uiSlider;
    [SerializeField] private Slider environmentSlider;
    [SerializeField] private float volumeMinimum;
    [SerializeField] private float volumeMaximum = 1f;

    [Header("Display")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Vector2Int[] resolutionOptions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080)
    };

    [Header("Actions")]
    [SerializeField] private Button applyButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button defaultsButton;
    [SerializeField] private Button closeButton;

    public event Action Opened;
    public event Action ApplyRequested;
    public event Action CancelRequested;
    public event Action DefaultsRequested;
    public event Action CloseRequested;
    public event Action ValuesChanged;

    private void Awake()
    {
        ConfigureSliders();
        BuildResolutionOptions();
    }

    private void OnEnable()
    {
        Subscribe();
        Opened?.Invoke();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    public GameSettingsData ReadValues()
    {
        Vector2Int resolution = GetSelectedResolution();
        GameSettingsData settings = new GameSettingsData
        {
            masterVolume = masterSlider != null ? masterSlider.value : 1f,
            bgmVolume = bgmSlider != null ? bgmSlider.value : 1f,
            sfxVolume = sfxSlider != null ? sfxSlider.value : 1f,
            uiVolume = uiSlider != null ? uiSlider.value : 1f,
            environmentVolume = environmentSlider != null ? environmentSlider.value : 1f,
            fullscreen = fullscreenToggle != null && fullscreenToggle.isOn,
            resolutionWidth = resolution.x,
            resolutionHeight = resolution.y
        };
        settings.Clamp();
        return settings;
    }

    public void Display(GameSettingsData settings)
    {
        settings.Clamp();
        masterSlider?.SetValueWithoutNotify(settings.masterVolume);
        bgmSlider?.SetValueWithoutNotify(settings.bgmVolume);
        sfxSlider?.SetValueWithoutNotify(settings.sfxVolume);
        uiSlider?.SetValueWithoutNotify(settings.uiVolume);
        environmentSlider?.SetValueWithoutNotify(settings.environmentVolume);
        fullscreenToggle?.SetIsOnWithoutNotify(settings.fullscreen);

        if (resolutionDropdown != null)
        {
            resolutionDropdown.SetValueWithoutNotify(FindResolutionIndex(settings.resolutionWidth, settings.resolutionHeight));
            resolutionDropdown.RefreshShownValue();
        }
    }

    private void ConfigureSliders()
    {
        float min = Mathf.Min(volumeMinimum, volumeMaximum);
        float max = Mathf.Max(volumeMinimum, volumeMaximum);
        Slider[] sliders = { masterSlider, bgmSlider, sfxSlider, uiSlider, environmentSlider };
        for (int i = 0; i < sliders.Length; i++)
        {
            if (sliders[i] == null)
            {
                continue;
            }

            sliders[i].minValue = min;
            sliders[i].maxValue = max;
        }
    }

    private void BuildResolutionOptions()
    {
        if (resolutionDropdown == null)
        {
            return;
        }

        List<string> labels = new List<string>();
        if (resolutionOptions != null)
        {
            for (int i = 0; i < resolutionOptions.Length; i++)
            {
                labels.Add($"{resolutionOptions[i].x} x {resolutionOptions[i].y}");
            }
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(labels);
    }

    private Vector2Int GetSelectedResolution()
    {
        if (resolutionOptions == null || resolutionOptions.Length == 0)
        {
            return new Vector2Int(Mathf.Max(640, Screen.width), Mathf.Max(360, Screen.height));
        }

        int index = resolutionDropdown != null ? resolutionDropdown.value : resolutionOptions.Length - 1;
        return resolutionOptions[Mathf.Clamp(index, 0, resolutionOptions.Length - 1)];
    }

    private int FindResolutionIndex(int width, int height)
    {
        if (resolutionOptions == null || resolutionOptions.Length == 0)
        {
            return 0;
        }

        int bestIndex = 0;
        int bestDistance = int.MaxValue;
        for (int i = 0; i < resolutionOptions.Length; i++)
        {
            int distance = Mathf.Abs(resolutionOptions[i].x - width) + Mathf.Abs(resolutionOptions[i].y - height);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private void Subscribe()
    {
        applyButton?.onClick.AddListener(InvokeApply);
        cancelButton?.onClick.AddListener(InvokeCancel);
        defaultsButton?.onClick.AddListener(InvokeDefaults);
        closeButton?.onClick.AddListener(InvokeClose);
        masterSlider?.onValueChanged.AddListener(InvokeValueChanged);
        bgmSlider?.onValueChanged.AddListener(InvokeValueChanged);
        sfxSlider?.onValueChanged.AddListener(InvokeValueChanged);
        uiSlider?.onValueChanged.AddListener(InvokeValueChanged);
        environmentSlider?.onValueChanged.AddListener(InvokeValueChanged);
        fullscreenToggle?.onValueChanged.AddListener(InvokeValueChanged);
        resolutionDropdown?.onValueChanged.AddListener(InvokeValueChanged);
    }

    private void Unsubscribe()
    {
        applyButton?.onClick.RemoveListener(InvokeApply);
        cancelButton?.onClick.RemoveListener(InvokeCancel);
        defaultsButton?.onClick.RemoveListener(InvokeDefaults);
        closeButton?.onClick.RemoveListener(InvokeClose);
        masterSlider?.onValueChanged.RemoveListener(InvokeValueChanged);
        bgmSlider?.onValueChanged.RemoveListener(InvokeValueChanged);
        sfxSlider?.onValueChanged.RemoveListener(InvokeValueChanged);
        uiSlider?.onValueChanged.RemoveListener(InvokeValueChanged);
        environmentSlider?.onValueChanged.RemoveListener(InvokeValueChanged);
        fullscreenToggle?.onValueChanged.RemoveListener(InvokeValueChanged);
        resolutionDropdown?.onValueChanged.RemoveListener(InvokeValueChanged);
    }

    private void InvokeApply() => ApplyRequested?.Invoke();
    private void InvokeCancel() => CancelRequested?.Invoke();
    private void InvokeDefaults() => DefaultsRequested?.Invoke();
    private void InvokeClose() => CloseRequested?.Invoke();
    private void InvokeValueChanged(float value) => ValuesChanged?.Invoke();
    private void InvokeValueChanged(bool value) => ValuesChanged?.Invoke();
    private void InvokeValueChanged(int value) => ValuesChanged?.Invoke();

    private void OnValidate()
    {
        volumeMinimum = Mathf.Clamp01(volumeMinimum);
        volumeMaximum = Mathf.Clamp01(volumeMaximum);
    }
}
