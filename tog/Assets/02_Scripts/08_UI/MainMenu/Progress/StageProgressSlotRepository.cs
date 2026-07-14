using System;
using System.IO;
using UnityEngine;

public sealed class StageProgressSlotRepository
{
    public const int SlotCount = 3;

    private readonly string rootDirectory;

    public StageProgressSlotRepository(string saveRootDirectory)
    {
        if (string.IsNullOrWhiteSpace(saveRootDirectory))
        {
            throw new ArgumentException("A save root directory is required.", nameof(saveRootDirectory));
        }

        rootDirectory = saveRootDirectory;
    }

    public StageProgressSlotSummary GetSummary(int slotNumber)
    {
        string path = GetSlotPath(slotNumber);
        bool hasData = File.Exists(path);
        if (hasData == false)
        {
            return new StageProgressSlotSummary(slotNumber, false, 0);
        }

        JsonSlotStageProgressStore store = new JsonSlotStageProgressStore(path, false);
        return new StageProgressSlotSummary(slotNumber, true, store.CompletedStageCount);
    }

    public bool TryOpenOrCreate(int slotNumber, out IStageProgressStore store)
    {
        store = null;
        try
        {
            store = new JsonSlotStageProgressStore(GetSlotPath(slotNumber), true);
            return true;
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is ArgumentException)
        {
            Debug.LogWarning($"Save slot {slotNumber} could not be opened. {exception.Message}");
            return false;
        }
    }

    public bool Delete(int slotNumber)
    {
        string path = GetSlotPath(slotNumber);
        string temporaryPath = path + ".tmp";
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            return File.Exists(path) == false;
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is ArgumentException)
        {
            Debug.LogWarning($"Save slot {slotNumber} could not be deleted. {exception.Message}");
            return false;
        }
    }

    public string GetSlotPath(int slotNumber)
    {
        ValidateSlotNumber(slotNumber);
        return Path.Combine(rootDirectory, $"save_slot_{slotNumber}.json");
    }

    private static void ValidateSlotNumber(int slotNumber)
    {
        if (slotNumber < 1 || slotNumber > SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(slotNumber), slotNumber, "Save slots are numbered 1 through 3.");
        }
    }
}
