#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class SaveSlotMainMenuPlayModeVerifier
{
    private const string PendingKey = "SaveSlotMainMenuVerifier.Pending";
    private const string ResultKey = "SaveSlotMainMenuVerifier.Result";
    private const string ScenePath = "Assets/01_Scenes/MainMenu.unity";

    static SaveSlotMainMenuPlayModeVerifier()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        if (SessionState.GetBool(PendingKey, false) && EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += BeginVerification;
        }
    }

    public static void RunBatch()
    {
        SessionState.SetBool(PendingKey, true);
        SessionState.SetInt(ResultKey, -1);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (SessionState.GetBool(PendingKey, false) == false) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += BeginVerification;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            int result = SessionState.GetInt(ResultKey, 1);
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += () => EditorApplication.Exit(result);
        }
    }

    private static void BeginVerification()
    {
        if (EditorApplication.isPlaying == false || Object.FindFirstObjectByType<SaveSlotMainMenuVerificationRunner>() != null)
        {
            return;
        }

        new GameObject("Save Slot MainMenu Verification Runner")
            .AddComponent<SaveSlotMainMenuVerificationRunner>()
            .Begin(result =>
            {
                SessionState.SetInt(ResultKey, result);
                EditorApplication.ExitPlaymode();
            });
    }
}

public sealed class SaveSlotMainMenuVerificationRunner : MonoBehaviour
{
    private Action<int> complete;
    private string verificationDirectory;
    private int runtimeErrors;

    public void Begin(Action<int> completion)
    {
        complete = completion;
        Application.logMessageReceived += CaptureLog;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        int result = 0;
        IEnumerator checks = RunChecks();
        while (true)
        {
            object current;
            try
            {
                if (checks.MoveNext() == false) break;
                current = checks.Current;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                result = 1;
                break;
            }

            yield return current;
        }

        Application.logMessageReceived -= CaptureLog;
        StageProgressSession.ClearActiveSlot();
        if (string.IsNullOrWhiteSpace(verificationDirectory) == false && Directory.Exists(verificationDirectory))
        {
            Directory.Delete(verificationDirectory, true);
        }

        complete?.Invoke(result);
    }

    private IEnumerator RunChecks()
    {
        yield return null;
        verificationDirectory = Path.Combine(Application.temporaryCachePath, "main-menu-save-slot-verification");
        if (Directory.Exists(verificationDirectory)) Directory.Delete(verificationDirectory, true);
        Directory.CreateDirectory(verificationDirectory);
        StageProgressSlotRepository repository = new StageProgressSlotRepository(verificationDirectory);

        MainMenuView mainMenuView = FindOne<MainMenuView>();
        SaveSlotView slotView = FindOne<SaveSlotView>();
        SaveSlotController slotController = FindOne<SaveSlotController>();
        SetField(slotController, "repository", repository);

        mainMenuView.StartButton.onClick.Invoke();
        yield return null;
        Require(slotView.IsOpen && slotView.gameObject.activeInHierarchy,
            "StartButton did not open the in-game save slot panel.");
        ValidateAllSlotsEmpty(slotView);

        Require(repository.TryOpenOrCreate(1, out IStageProgressStore slot1), "Could not create Slot 1 for delete verification.");
        slot1.MarkCompleted("stage-1");
        Invoke(slotController, "RefreshView");
        Invoke(slotController, "HandleDeleteRequested", 1);
        Require(slotView.IsDeleteConfirmationOpen, "Delete did not open its confirmation UI.");
        Invoke(slotView, "InvokeDeleteConfirmed");
        yield return null;
        Require(File.Exists(repository.GetSlotPath(1)) == false,
            "Confirmed deletion did not remove save_slot_1.json.");
        ValidateSlotEmpty(slotView, 0);

        Invoke(slotController, "HandleSlotSelected", 1);
        yield return null;
        Require(File.Exists(repository.GetSlotPath(1)) && StageProgressSession.ActiveSlotNumber == 1,
            "Selecting an empty slot did not create and activate save_slot_1.json.");
        Require(runtimeErrors == 0, $"MainMenu slot verification emitted {runtimeErrors} runtime error(s).");
        Debug.Log("SAVE_SLOT_MAIN_MENU_PLAYMODE_VERIFICATION_PASSED");
    }

    private static void ValidateAllSlotsEmpty(SaveSlotView view)
    {
        for (int i = 0; i < StageProgressSlotRepository.SlotCount; i++) ValidateSlotEmpty(view, i);
    }

    private static void ValidateSlotEmpty(SaveSlotView view, int index)
    {
        TMP_Text[] statusTexts = GetField<TMP_Text[]>(view, "slotStatusTexts");
        TMP_Text[] progressTexts = GetField<TMP_Text[]>(view, "slotProgressTexts");
        Button[] deleteButtons = GetField<Button[]>(view, "slotDeleteButtons");
        Require(statusTexts[index].text == "저장 데이터 없음" &&
                progressTexts[index].text == "진행도 0%" &&
                deleteButtons[index].interactable == false,
            $"Slot {index + 1} was not displayed as empty at 0%.");
    }

    private void CaptureLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeErrors++;
    }

    private static T FindOne<T>() where T : Object
    {
        T[] values = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(value => value is Component component && component.gameObject.scene == SceneManager.GetActiveScene())
            .ToArray();
        Require(values.Length == 1, $"Expected one {typeof(T).Name}, found {values.Length}.");
        return values[0];
    }

    private static void Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new MissingMethodException(target.GetType().Name, methodName);
        method.Invoke(target, arguments);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException(target.GetType().Name, fieldName);
        return (T)field.GetValue(target);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException(target.GetType().Name, fieldName);
        field.SetValue(target, value);
    }

    private static void Require(bool condition, string message)
    {
        if (condition == false) throw new InvalidOperationException(message);
    }
}
#endif
