#if UNITY_EDITOR
using System;
using System.Linq;
using _02_Scripts._03_Manager;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WaveIntermissionSetupBuilder
{
    private const string FirstStagePath = "Assets/01_Scenes/FirstStage.unity";
    private const string SkipIconPath = "Assets/03_Assets/UI/Tiny Swords/UI Elements/Icons/Icon_08.png";
    private const string WaveFontPath =
        "Assets/07_TextMesh Pro/Resources/Fonts & Materials/Wave Announcement Korean SDF.asset";
    private const string WaveFontCharacters = "0123456789웨이브";

    [MenuItem("Tools/Wave System/Setup First Stage")]
    public static void SetupFirstStage()
    {
        Scene scene = EditorSceneManager.OpenScene(FirstStagePath, OpenSceneMode.Single);
        WaveManager waveManager = FindSingleInScene<WaveManager>(scene);
        PlayerGold playerGold = FindSingleInScene<PlayerGold>(scene);
        GameTimeController gameTimeController = FindSingleInScene<GameTimeController>(scene);
        GameAudioService audioService = FindSingleInScene<GameAudioService>(scene);
        Button waveButton = FindWaveButton(scene, waveManager);

        if (waveManager == null || playerGold == null || waveButton == null)
        {
            throw new InvalidOperationException("FirstStage wave setup references could not be resolved.");
        }

        WaveIntermissionController intermission =
            waveManager.GetComponent<WaveIntermissionController>() ??
            waveManager.gameObject.AddComponent<WaveIntermissionController>();
        SetObject(intermission, "waveManager", waveManager);
        SetObject(intermission, "playerGold", playerGold);
        SetObject(intermission, "gameTimeController", gameTimeController);
        SetObject(intermission, "audioService", audioService);

        ClearPersistentClicks(waveButton);
        TMP_Text countdownText = waveButton.GetComponentInChildren<TMP_Text>(true);
        if (countdownText == null)
        {
            countdownText = CreateText("WaveCountdownText", waveButton.transform, 30f);
        }

        ConfigureCountdownText(countdownText);

        WaveSkipButtonPresenter presenter =
            waveButton.GetComponent<WaveSkipButtonPresenter>() ??
            waveButton.gameObject.AddComponent<WaveSkipButtonPresenter>();
        Image skipIcon = GetSerializedReference<Image>(presenter, "skipIcon");
        if (skipIcon == null)
        {
            skipIcon = CreateSkipIcon(waveButton.transform);
        }

        Image startButtonImage = waveButton.GetComponent<Image>();
        if (startButtonImage == null)
        {
            throw new InvalidOperationException("Wave button is missing its original start-mode Image.");
        }

        ConfigurePresenter(
            presenter,
            waveButton,
            startButtonImage,
            skipIcon,
            countdownText,
            waveManager,
            intermission);

        Canvas canvas = waveButton.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            throw new InvalidOperationException("Wave button is not under a Canvas.");
        }

        TMP_FontAsset waveFont = LoadOrCreateWaveFont();
        WaveAnnouncementView announcement = FindSingleInScene<WaveAnnouncementView>(scene);
        if (announcement == null)
        {
            announcement = CreateAnnouncement(canvas.transform, waveFont);
        }

        ConfigureAnnouncement(announcement, waveManager, waveFont);
        ValidateSavedSetup(scene, waveManager, playerGold, waveButton, intermission, presenter, announcement);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, FirstStagePath);
        AssetDatabase.SaveAssets();
        Debug.Log("WAVE_INTERMISSION_FIRST_STAGE_SETUP_COMPLETE");
    }

    public static void RunBatch()
    {
        SetupFirstStage();
    }

    private static Button FindWaveButton(Scene scene, WaveManager waveManager)
    {
        Button[] buttons = FindAllInScene<Button>(scene);
        Button persistentWaveButton = buttons.FirstOrDefault(button =>
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == waveManager &&
                    button.onClick.GetPersistentMethodName(i) == nameof(WaveManager.StartNextWave))
                {
                    return true;
                }
            }

            return false;
        });

        if (persistentWaveButton != null)
        {
            return persistentWaveButton;
        }

        WaveSkipButtonPresenter existingPresenter = FindSingleInScene<WaveSkipButtonPresenter>(scene);
        return existingPresenter != null ? existingPresenter.GetComponent<Button>() : null;
    }

    private static void ClearPersistentClicks(Button button)
    {
        while (button.onClick.GetPersistentEventCount() > 0)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        }

        EditorUtility.SetDirty(button);
    }

    private static void ConfigureCountdownText(TMP_Text text)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 42f);
        rect.sizeDelta = new Vector2(180f, 50f);
        text.text = string.Empty;
        text.fontSize = 30f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.gameObject.SetActive(true);
        EditorUtility.SetDirty(text);
    }

    private static Image CreateSkipIcon(Transform parent)
    {
        GameObject iconObject = new GameObject("WaveSkipIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObject.layer = 5;
        iconObject.transform.SetParent(parent, false);
        Image icon = iconObject.GetComponent<Image>();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkipIconPath);
        if (sprite == null)
        {
            throw new InvalidOperationException($"Skip icon sprite is missing at {SkipIconPath}.");
        }

        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        RectTransform rect = icon.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 20f);
        rect.sizeDelta = new Vector2(100f, 100f);
        rect.localScale = new Vector3(-1f, 1f, 1f);
        return icon;
    }

    private static void ConfigurePresenter(
        WaveSkipButtonPresenter presenter,
        Button button,
        Image startButtonImage,
        Image skipIcon,
        TMP_Text countdownText,
        WaveManager waveManager,
        WaveIntermissionController intermission)
    {
        SerializedObject serialized = new SerializedObject(presenter);
        serialized.FindProperty("button").objectReferenceValue = button;
        serialized.FindProperty("startButtonImage").objectReferenceValue = startButtonImage;
        serialized.FindProperty("skipIcon").objectReferenceValue = skipIcon;
        serialized.FindProperty("countdownText").objectReferenceValue = countdownText;
        serialized.FindProperty("waveManager").objectReferenceValue = waveManager;
        serialized.FindProperty("intermissionController").objectReferenceValue = intermission;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static WaveAnnouncementView CreateAnnouncement(Transform canvas, TMP_FontAsset waveFont)
    {
        GameObject root = new GameObject(
            "WaveAnnouncementRoot",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(WaveAnnouncementView));
        root.layer = 5;
        root.transform.SetParent(canvas, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.SetAsLastSibling();

        CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        TMP_Text label = CreateText("WaveAnnouncementText", root.transform, 64f);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = new Vector2(700f, 140f);
        label.text = string.Empty;
        label.fontSize = 64f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        label.font = waveFont;

        return root.GetComponent<WaveAnnouncementView>();
    }

    private static TMP_Text CreateText(string name, Transform parent, float fontSize)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.layer = 5;
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
        {
            text.font = TMP_Settings.defaultFontAsset;
        }

        return text;
    }

    private static void ConfigureAnnouncement(
        WaveAnnouncementView announcement,
        WaveManager waveManager,
        TMP_FontAsset waveFont)
    {
        CanvasGroup group = announcement.GetComponent<CanvasGroup>();
        TMP_Text text = announcement.GetComponentInChildren<TMP_Text>(true);
        SerializedObject serialized = new SerializedObject(announcement);
        serialized.FindProperty("waveManager").objectReferenceValue = waveManager;
        serialized.FindProperty("announcementText").objectReferenceValue = text;
        serialized.FindProperty("canvasGroup").objectReferenceValue = group;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        text.raycastTarget = false;
        text.font = waveFont;
        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(text);
    }

    private static TMP_FontAsset LoadOrCreateWaveFont()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(WaveFontPath);
        if (existing != null && existing.HasCharacters(WaveFontCharacters))
        {
            return existing;
        }

        if (existing != null)
        {
            AssetDatabase.DeleteAsset(WaveFontPath);
        }

        string[] installedFonts = Font.GetOSInstalledFontNames();
        string[] preferredFonts = { "Malgun Gothic", "맑은 고딕", "Noto Sans CJK KR", "Apple SD Gothic Neo" };
        string selectedFont = preferredFonts.FirstOrDefault(preferred =>
            installedFonts.Any(installed => string.Equals(installed, preferred, StringComparison.OrdinalIgnoreCase)));
        if (string.IsNullOrEmpty(selectedFont))
        {
            throw new InvalidOperationException("No Korean-capable system font was found for the wave announcement atlas.");
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(selectedFont, "Regular", 64);
        string missingCharacters = WaveFontCharacters;
        bool addedCharacters = fontAsset != null &&
                               fontAsset.TryAddCharacters(WaveFontCharacters, out missingCharacters);
        if (addedCharacters == false)
        {
            UnityEngine.Object.DestroyImmediate(fontAsset);
            throw new InvalidOperationException($"Could not generate wave announcement glyphs: {missingCharacters}");
        }

        fontAsset.name = "Wave Announcement Korean SDF";
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
        SerializedObject fontSerialized = new SerializedObject(fontAsset);
        fontSerialized.FindProperty("m_SourceFontFile").objectReferenceValue = null;
        SerializedProperty editorSource = fontSerialized.FindProperty("m_SourceFontFile_EditorRef");
        if (editorSource != null)
        {
            editorSource.objectReferenceValue = null;
        }
        SerializedProperty sourcePath = fontSerialized.FindProperty("m_SourceFontFilePath");
        if (sourcePath != null)
        {
            sourcePath.stringValue = string.Empty;
        }
        fontSerialized.ApplyModifiedPropertiesWithoutUndo();

        AssetDatabase.CreateAsset(fontAsset, WaveFontPath);
        for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
        {
            Texture2D atlas = fontAsset.atlasTextures[i];
            atlas.name = i == 0 ? "Wave Announcement Korean SDF Atlas" : $"Wave Announcement Korean SDF Atlas {i}";
            AssetDatabase.AddObjectToAsset(atlas, fontAsset);
        }

        fontAsset.material.name = "Wave Announcement Korean SDF Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        fontAsset.ReadFontAssetDefinition();
        return fontAsset;
    }

    private static void ValidateSavedSetup(
        Scene scene,
        WaveManager waveManager,
        PlayerGold playerGold,
        Button button,
        WaveIntermissionController intermission,
        WaveSkipButtonPresenter presenter,
        WaveAnnouncementView announcement)
    {
        if (waveManager == null || playerGold == null || button == null || intermission == null ||
            presenter == null || announcement == null)
        {
            throw new InvalidOperationException("Wave setup contains a missing required component.");
        }

        if (button.onClick.GetPersistentEventCount() != 0)
        {
            throw new InvalidOperationException("Wave button still has a persistent click listener.");
        }

        int missingScripts = scene.GetRootGameObjects()
            .Sum(root => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root));
        if (missingScripts != 0)
        {
            throw new InvalidOperationException($"FirstStage contains {missingScripts} missing scripts.");
        }
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException($"Missing serialized field {target.GetType().Name}.{propertyName}.");
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T GetSerializedReference<T>(UnityEngine.Object target, string propertyName) where T : UnityEngine.Object
    {
        SerializedObject serialized = new SerializedObject(target);
        return serialized.FindProperty(propertyName)?.objectReferenceValue as T;
    }

    private static T FindSingleInScene<T>(Scene scene) where T : Component
    {
        return FindAllInScene<T>(scene).FirstOrDefault();
    }

    private static T[] FindAllInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .ToArray();
    }
}
#endif
