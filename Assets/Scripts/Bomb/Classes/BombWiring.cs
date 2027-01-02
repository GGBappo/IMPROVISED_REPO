using UnityEngine;
using UnityEngine.Events;

/// <summary> Shared helper for automatic wiring. </summary>
public static class BombWiring
{
    /// <summary> True when the event already calls target.method from the Inspector. </summary>
    public static bool Calls(UnityEventBase unityEvent, Object target, string method)
    {
        for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
        {
            if (unityEvent.GetPersistentTarget(i) == target && unityEvent.GetPersistentMethodName(i) == method)
                return true;
        }
        return false;
    }
}
