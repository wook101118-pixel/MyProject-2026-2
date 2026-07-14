using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageTutorialPanel : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private StageTutorialPageData data;
    [SerializeField] private bool showOnStart = true;

    [Header("View")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Image contentImage;
    [SerializeField] private GameObject imagePlaceholder;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text pageCounterText;

    [Header("Buttons")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonText;
    [SerializeField] private Button closeButton;

    [Header("Stage")]
    [SerializeField] private GameTimeController gameTimeController;

    private int currentPageIndex;
    private bool ownsPause;

    public int CurrentPageIndex => currentPageIndex;
    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private void Awake()
    {
        AddButtonListeners();
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void Start()
    {
        if (showOnStart)
        {
            Open();
        }
    }

    private void OnDisable()
    {
        ReleasePause();
    }

    private void OnDestroy()
    {
        RemoveButtonListeners();
        ReleasePause();
    }

    public void Open()
    {
        if (data == null || data.PageCount == 0)
        {
            Debug.LogWarning($"{nameof(StageTutorialPanel)} on {name} needs tutorial data with at least one page.", this);
            if (panelRoot != null) panelRoot.SetActive(false);
            return;
        }

        currentPageIndex = 0;
        if (panelRoot != null) panelRoot.SetActive(true);
        RequestPause();
        Refresh();
    }

    public void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
        ReleasePause();
    }

    public void ShowPreviousPage()
    {
        if (currentPageIndex <= 0)
        {
            return;
        }

        currentPageIndex--;
        Refresh();
    }

    public void ShowNextPage()
    {
        if (data == null)
        {
            Close();
            return;
        }

        if (currentPageIndex >= data.PageCount - 1)
        {
            Close();
            return;
        }

        currentPageIndex++;
        Refresh();
    }

    private void Refresh()
    {
        if (data == null || data.TryGetPage(currentPageIndex, out StageTutorialPage page) == false)
        {
            Close();
            return;
        }

        bool hasImage = page.Image != null;
        if (contentImage != null)
        {
            contentImage.sprite = page.Image;
            contentImage.enabled = hasImage;
        }

        if (imagePlaceholder != null) imagePlaceholder.SetActive(hasImage == false);
        if (titleText != null) titleText.text = page.Title ?? string.Empty;
        if (bodyText != null) bodyText.text = page.Body ?? string.Empty;
        if (pageCounterText != null) pageCounterText.text = $"{currentPageIndex + 1} / {data.PageCount}";
        if (previousButton != null) previousButton.interactable = currentPageIndex > 0;
        if (nextButtonText != null) nextButtonText.text = currentPageIndex >= data.PageCount - 1 ? "시작" : "다음";
    }

    private void RequestPause()
    {
        if (gameTimeController != null && ownsPause == false)
        {
            ownsPause = gameTimeController.RequestPause(this);
        }
    }

    private void ReleasePause()
    {
        if (gameTimeController != null && ownsPause)
        {
            gameTimeController.ReleasePause(this);
        }

        ownsPause = false;
    }

    private void AddButtonListeners()
    {
        if (previousButton != null) previousButton.onClick.AddListener(ShowPreviousPage);
        if (nextButton != null) nextButton.onClick.AddListener(ShowNextPage);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    private void RemoveButtonListeners()
    {
        if (previousButton != null) previousButton.onClick.RemoveListener(ShowPreviousPage);
        if (nextButton != null) nextButton.onClick.RemoveListener(ShowNextPage);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
    }
}
