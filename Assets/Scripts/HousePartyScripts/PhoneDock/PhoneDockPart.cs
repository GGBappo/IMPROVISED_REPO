using UnityEngine;

/// <summary> Put the phone (an item with the Place action) on the dock. </summary>
[AddComponentMenu("Improv/Bomb/Parts/Phone Dock Part")]
public class PhoneDockPart : BombPart
{
    [Tooltip("Where the docked phone should sit.")]
    [SerializeField] Transform phoneConnectionTransform;

    protected override bool TryUse(PartUse use)
    {
        Solve();
        return true;
    }

    protected override void Reset()
    {
        base.Reset();
        compatibleItems = new[] { ItemActionType.Place };
    }
}
