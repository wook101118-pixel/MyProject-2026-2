using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GameSpeedUIController : MonoBehaviour
{
    [SerializeField] private GameTimeController gameTimeController;
    [SerializeField] private StageGameplayInputGate inputGate;
    [SerializeField] private GameAudioService audioService;
    [SerializeField] private Button cycleButton;
    [SerializeField] private TMP_Text speedLabel;
    [SerializeField] private InputActionReference cycleSpeedAction;

    private InputAction cycleAction;
    private bool enabledActionHere;

    private void Awake()
    {
        if (cycleButton != null)
        {
            cycleButton.onClick.RemoveListener(CycleSpeed);
            cycleButton.onClick.AddListener(CycleSpeed);
        }

        RefreshLabel();
    }

    private void OnEnable()
    {
        if (gameTimeController != null)
        {
            gameTimeController.UserSpeedChanged -= HandleUserSpeedChanged;
            gameTimeController.UserSpeedChanged += HandleUserSpeedChanged;
        }

        cycleAction = cycleSpeedAction != null ? cycleSpeedAction.action : null;
        if (cycleAction != null)
        {
            cycleAction.performed -= HandleCyclePerformed;
            cycleAction.performed += HandleCyclePerformed;
            if (cycleAction.enabled == false)
            {
                cycleAction.Enable();
                enabledActionHere = true;
            }
        }

        RefreshLabel();
    }

    private void OnDisable()
    {
        if (gameTimeController != null)
        {
            gameTimeController.UserSpeedChanged -= HandleUserSpeedChanged;
        }

        if (cycleAction != null)
        {
            cycleAction.performed -= HandleCyclePerformed;
            if (enabledActionHere)
            {
                cycleAction.Disable();
            }
        }

        cycleAction = null;
        enabledActionHere = false;
    }

    private void OnDestroy()
    {
        if (cycleButton != null)
        {
            cycleButton.onClick.RemoveListener(CycleSpeed);
        }
    }

    public void CycleSpeed()
    {
        if (gameTimeController == null || inputGate != null && inputGate.IsTextEntryFocused())
        {
            return;
        }

        gameTimeController.CycleUserSpeed();
        audioService?.PlayUI(SoundId.GameSpeedChanged);
    }

    private void HandleCyclePerformed(InputAction.CallbackContext context)
    {
        CycleSpeed();
    }

    private void HandleUserSpeedChanged(float speed)
    {
        RefreshLabel();
    }

    private void RefreshLabel()
    {
        if (speedLabel == null)
        {
            return;
        }

        float speed = gameTimeController != null ? gameTimeController.UserSpeed : 1f;
        speedLabel.text = $"x{speed:0.##}";
    }
}
