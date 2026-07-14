using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuView : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button quitButton;

    [Header("Quit Confirmation")]
    [SerializeField] private CanvasGroup quitConfirmationRoot;
    [SerializeField] private Button quitConfirmButton;
    [SerializeField] private Button quitCancelButton;

    private bool warnedMissingReferences;

    public event Action StartRequested;
    public event Action SettingsRequested;
    public event Action CreditsRequested;
    public event Action QuitRequested;
    public event Action QuitConfirmed;
    public event Action QuitCancelled;

    public Button StartButton => startButton;
    public bool IsQuitConfirmationOpen { get; private set; }

    private void Awake()
    {
        // Confirmation modal starts hidden regardless of its authored scene state.
        SetQuitConfirmationVisible(false);
    }

    private void OnEnable()
    {
        SubscribeButtons();
        ValidateReferences();
    }

    private void Start()
    {
        SelectStartButton();
    }

    private void OnDisable()
    {
        UnsubscribeButtons();
    }

    public void SetMenuButtonsInteractable(bool interactable)
    {
        SetButtonInteractable(startButton, interactable);
        SetButtonInteractable(settingsButton, interactable);
        SetButtonInteractable(creditsButton, interactable);
        SetButtonInteractable(quitButton, interactable);
    }

    public void SelectStartButton()
    {
        if (startButton == null || startButton.interactable == false)
        {
            return;
        }

        EventSystem currentEventSystem = EventSystem.current;
        if (currentEventSystem != null)
        {
            currentEventSystem.SetSelectedGameObject(startButton.gameObject);
        }

        startButton.Select();
    }

    private void SubscribeButtons()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(HandleStartClicked);
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(HandleSettingsClicked);
        }

        if (creditsButton != null)
        {
            creditsButton.onClick.AddListener(HandleCreditsClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(HandleQuitClicked);
        }

        if (quitConfirmButton != null)
        {
            quitConfirmButton.onClick.AddListener(HandleQuitConfirmClicked);
        }

        if (quitCancelButton != null)
        {
            quitCancelButton.onClick.AddListener(HandleQuitCancelClicked);
        }
    }

    private void UnsubscribeButtons()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(HandleStartClicked);
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.RemoveListener(HandleSettingsClicked);
        }

        if (creditsButton != null)
        {
            creditsButton.onClick.RemoveListener(HandleCreditsClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(HandleQuitClicked);
        }

        if (quitConfirmButton != null)
        {
            quitConfirmButton.onClick.RemoveListener(HandleQuitConfirmClicked);
        }

        if (quitCancelButton != null)
        {
            quitCancelButton.onClick.RemoveListener(HandleQuitCancelClicked);
        }
    }

    private void HandleStartClicked()
    {
        StartRequested?.Invoke();
    }

    private void HandleSettingsClicked()
    {
        SettingsRequested?.Invoke();
    }

    private void HandleCreditsClicked()
    {
        CreditsRequested?.Invoke();
    }

    private void HandleQuitClicked()
    {
        QuitRequested?.Invoke();
    }

    private void HandleQuitConfirmClicked()
    {
        if (IsQuitConfirmationOpen)
        {
            QuitConfirmed?.Invoke();
        }
    }

    private void HandleQuitCancelClicked()
    {
        if (IsQuitConfirmationOpen)
        {
            QuitCancelled?.Invoke();
        }
    }

    public void ShowQuitConfirmation()
    {
        SetQuitConfirmationVisible(true);
        // Default focus to Cancel so a stray Enter/Submit never quits the game.
        if (quitCancelButton != null)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(quitCancelButton.gameObject);
            }

            quitCancelButton.Select();
        }
    }

    public void HideQuitConfirmation()
    {
        SetQuitConfirmationVisible(false);
        SelectStartButton();
    }

    private void SetQuitConfirmationVisible(bool visible)
    {
        IsQuitConfirmationOpen = visible;
        if (quitConfirmationRoot == null)
        {
            return;
        }

        quitConfirmationRoot.alpha = visible ? 1f : 0f;
        quitConfirmationRoot.interactable = visible;
        quitConfirmationRoot.blocksRaycasts = visible;
        quitConfirmationRoot.gameObject.SetActive(visible);
    }

    private void SetButtonInteractable(Button button, bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable;
        }
    }

    private void ValidateReferences()
    {
        if (warnedMissingReferences)
        {
            return;
        }

        if (startButton == null ||
            settingsButton == null ||
            creditsButton == null)
        {
            Debug.LogWarning($"{nameof(MainMenuView)} on {name} has missing button references.", this);
            warnedMissingReferences = true;
        }
    }
}
