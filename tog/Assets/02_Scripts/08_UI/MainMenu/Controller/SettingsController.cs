using UnityEngine;

[DisallowMultipleComponent]
public sealed class SettingsController : MonoBehaviour
{
    [SerializeField] private SettingsView view;
    [SerializeField] private CommonSettingsWindow panelController;
    [SerializeField] private GameAudioVolumeController volumeController;
    [SerializeField] private InputBindingSettingsController bindingController;
    [SerializeField] private GameSettingsData defaultSettings = default;

    private IGameSettingsStore store;
    private GameSettingsData sessionSnapshot;
    private bool closeHandled;

    private void Awake()
    {
        store = new PlayerPrefsGameSettingsStore();
        if (defaultSettings.resolutionWidth <= 0 || defaultSettings.resolutionHeight <= 0)
        {
            defaultSettings = GameSettingsData.Default;
        }

        Apply(store.Load(defaultSettings), false);
    }

    private void OnEnable()
    {
        if (view == null)
        {
            return;
        }

        view.Opened += RefreshView;
        view.ApplyRequested += HandleApply;
        view.CancelRequested += HandleCancel;
        view.DefaultsRequested += HandleDefaults;
        view.CloseRequested += HandleCancel;
        view.ValuesChanged += HandleValuesChanged;
        if (panelController != null) panelController.PanelClosing += HandlePanelClosing;
    }

    private void OnDisable()
    {
        if (view == null)
        {
            return;
        }

        view.Opened -= RefreshView;
        view.ApplyRequested -= HandleApply;
        view.CancelRequested -= HandleCancel;
        view.DefaultsRequested -= HandleDefaults;
        view.CloseRequested -= HandleCancel;
        view.ValuesChanged -= HandleValuesChanged;
        if (panelController != null) panelController.PanelClosing -= HandlePanelClosing;
    }

    private void RefreshView()
    {
        sessionSnapshot = store.Load(defaultSettings);
        closeHandled = false;
        view?.Display(sessionSnapshot);
        bindingController?.BeginSession();
    }

    private void HandleApply()
    {
        if (view == null)
        {
            return;
        }

        Apply(view.ReadValues(), true);
        bindingController?.Save();
        closeHandled = true;
        panelController?.CloseCurrentPanel();
    }

    private void HandleCancel()
    {
        RestoreSession();
        closeHandled = true;
        panelController?.CloseCurrentPanel();
    }

    private void HandleDefaults()
    {
        view?.Display(defaultSettings);
        GameSettingsApplicator.ApplyAudio(defaultSettings, volumeController);
        bindingController?.RestoreDefaults();
    }

    private void HandleValuesChanged()
    {
        if (view != null) GameSettingsApplicator.ApplyAudio(view.ReadValues(), volumeController);
    }

    private void HandlePanelClosing()
    {
        if (closeHandled == false) RestoreSession();
    }

    private void RestoreSession()
    {
        view?.Display(sessionSnapshot);
        GameSettingsApplicator.ApplyAudio(sessionSnapshot, volumeController);
        bindingController?.CancelSession();
    }

    private void Apply(GameSettingsData settings, bool save)
    {
        settings.Clamp();
        GameSettingsApplicator.ApplyAudio(settings, volumeController);
        GameSettingsApplicator.ApplyDisplay(settings);
        if (save)
        {
            store.Save(settings);
        }
    }
}
