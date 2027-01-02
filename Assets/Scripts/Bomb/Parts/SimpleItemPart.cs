using UnityEngine;

/// <summary> One use of the right item (or one click) solves it. </summary>
[AddComponentMenu("Improv/Bomb/Parts/Simple Item Part")]
public class SimpleItemPart : BombPart
{
    [Header("When solved")]
    [Tooltip("Hide this object once solved.")]
    [SerializeField] bool destroyOnSolve;

    [Tooltip("Optional animator. Gets the trigger 'Solve'.")]
    [SerializeField] Animator solveAnim;

    protected override bool TryUse(PartUse use)
    {
        Solve();
        return true;
    }

    protected override void Solve()
    {
        base.Solve();

        if (solveAnim != null) solveAnim.SetTrigger("Solve");
        if (destroyOnSolve) gameObject.SetActive(false);
    }
}
