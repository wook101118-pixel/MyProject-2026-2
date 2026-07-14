using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public sealed class JsonSlotStageProgressStore : IStageProgressStore
{
    private readonly string filePath;
    private StageProgressSaveData data;

    public JsonSlotStageProgressStore(string saveFilePath, bool createIfMissing)
    {
        if (string.IsNullOrWhiteSpace(saveFilePath))
        {
            throw new ArgumentException("A save file path is required.", nameof(saveFilePath));
        }

        filePath = saveFilePath;
        data = Load(filePath);
        if (createIfMissing && File.Exists(filePath) == false)
        {
            if (Save() == false)
            {
                throw new IOException($"Could not create save file '{filePath}'.");
            }
        }
    }

    public int CompletedStageCount => data.completedStageIds.Count;

    public bool IsCompleted(string stageId)
    {
        string normalized = Normalize(stageId);
        return StageProgressIds.IsKnown(normalized) && data.completedStageIds.Contains(normalized);
    }

    public void MarkCompleted(string stageId)
    {
        TryMarkCompleted(stageId);
    }

    public bool TryMarkCompleted(string stageId)
    {
        string normalized = Normalize(stageId);
        if (StageProgressIds.IsKnown(normalized) == false)
        {
            Debug.LogWarning($"Stage progress ignored unsupported Stage ID '{normalized}'.");
            return false;
        }

        if (data.completedStageIds.Contains(normalized))
        {
            return true;
        }

        data.completedStageIds.Add(normalized);
        if (Save() == false)
        {
            data.completedStageIds.Remove(normalized);
            return false;
        }

        return true;
    }

    private static StageProgressSaveData Load(string path)
    {
        if (File.Exists(path) == false)
        {
            return NewEmptyData();
        }

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (json.IndexOf("\"schemaVersion\"", StringComparison.Ordinal) < 0 ||
                json.IndexOf("\"completedStageIds\"", StringComparison.Ordinal) < 0)
            {
                Debug.LogWarning($"Save file '{path}' is missing required fields. Empty progress will be used.");
                return NewEmptyData();
            }

            StageProgressSaveData loaded = JsonUtility.FromJson<StageProgressSaveData>(json);
            if (loaded == null || loaded.schemaVersion != StageProgressSaveData.CurrentSchemaVersion)
            {
                Debug.LogWarning($"Save file '{path}' has invalid data or an unsupported schema. Empty progress will be used.");
                return NewEmptyData();
            }

            loaded.completedStageIds = NormalizeCompletedIds(loaded.completedStageIds);
            return loaded;
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is ArgumentException)
        {
            Debug.LogWarning($"Save file '{path}' could not be read. Empty progress will be used. {exception.Message}");
            return NewEmptyData();
        }
    }

    private bool Save()
    {
        string directory = Path.GetDirectoryName(filePath);
        if (string.IsNullOrEmpty(directory) == false)
        {
            Directory.CreateDirectory(directory);
        }

        data.schemaVersion = StageProgressSaveData.CurrentSchemaVersion;
        data.completedStageIds = NormalizeCompletedIds(data.completedStageIds);
        string temporaryPath = filePath + ".tmp";

        try
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
            if (File.Exists(filePath))
            {
                File.Replace(temporaryPath, filePath, null);
            }
            else
            {
                File.Move(temporaryPath, filePath);
            }

            return true;
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is ArgumentException ||
            exception is PlatformNotSupportedException)
        {
            Debug.LogWarning($"Save file '{filePath}' could not be written. {exception.Message}");
            TryDeleteTemporaryFile(temporaryPath);
            return false;
        }
    }

    private static List<string> NormalizeCompletedIds(IEnumerable<string> stageIds)
    {
        if (stageIds == null)
        {
            return new List<string>();
        }

        return stageIds
            .Select(Normalize)
            .Where(StageProgressIds.IsKnown)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static string Normalize(string stageId)
    {
        return stageId != null ? stageId.Trim() : string.Empty;
    }

    private static StageProgressSaveData NewEmptyData()
    {
        return new StageProgressSaveData();
    }

    private static void TryDeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
        catch (Exception)
        {
            // The original warning already reports the failed save. A stale temp file is ignored on the next write.
        }
    }
}
