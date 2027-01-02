using UnityEngine;

/// <summary> Cut the right number of wires. Cutting a forbidden wire, or the wrong order, is a strike. </summary>
[AddComponentMenu("Improv/Bomb/Parts/Wire Part")]
public class WirePart : BombPart
{
    [Header("Wires")]
    [Tooltip("The wires, in cutting order when 'In Order' is ticked.")]
    [SerializeField] Wire[] wires;

    [Tooltip("Wires must be cut in list order.")]
    [SerializeField] bool inOrder = false;

    [Tooltip("How many cuts solve this part.")]
    public int wiresToCut;

    private int current = 0;

    public Wire[] Wires => wires;
    public bool InOrder => inOrder;
    protected override PartElement[] Elements => wires;

    protected override bool TryUse(PartUse use)
    {
        Wire wire = wires[use.Element];

        if (wire.dontCut || (inOrder && use.Element != current))
        {
            Strike();
            return false;
        }

        wire.RemoveHighlight();
        wire.isCut = true;
        current++;

        if (current >= wiresToCut) Solve();
        return true;
    }

    protected override void Reset()
    {
        base.Reset();
        wires = GetComponentsInChildren<Wire>(true);
    }
}
