using UnityEngine;

public static class StageProgressSession
{
    private static int activeSlotNumber;
    private static IStageProgressStore activeStore;

    public static int ActiveSlotNumber => activeSlotNumber;
    public static bool HasActiveSlot => activeStore != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForNewApplicationSession()
    {
        ClearActiveSlot();
    }

    public static void ActivateSlot(int slotNumber, IStageProgressStore store)
    {
        if (slotNumber < 1 || slotNumber > StageProgressSlotRepository.SlotCount)
        {
            throw new System.ArgumentOutOfRangeException(nameof(slotNumber));
        }

        activeStore = store ?? throw new System.ArgumentNullException(nameof(store));
        activeSlotNumber = slotNumber;
    }

    public static bool TryGetActiveStore(out IStageProgressStore store)
    {
        store = activeStore;
        return store != null;
    }

    public static void ClearActiveSlot()
    {
        activeSlotNumber = 0;
        activeStore = null;
    }

    public static void ClearIfActive(int slotNumber)
    {
        if (activeSlotNumber == slotNumber)
        {
            ClearActiveSlot();
        }
    }
}
