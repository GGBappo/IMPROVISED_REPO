using System.Linq;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A group of parts. It unlocks them together and is solved once enough of them are solved.
/// </summary>
[AddComponentMenu("Improv/Bomb/Fragment")]
public class BombFragmentManager : MonoBehaviour
{
    [Tooltip("The bomb this group belongs to.")]
    [SerializeField] BombManager bomb;

    [Tooltip("The parts in this group.")]
    [SerializeField] BombPart[] parts = new BombPart[0];

    [Tooltip("How many parts must be solved to finish the group.")]
    [SerializeField] int toSolveParts;

    [Tooltip("Require every part (ignores the number above).")]
    [SerializeField] bool autoCountParts = false;

    [Tooltip("Automatic wiring: an empty Parts list is filled from the children, and solved parts report here without any UnityEvent.")]
    [SerializeField] bool autoWire = false;

    [Tooltip("Groups that unlock when this one is solved.")]
    [SerializeField] BombFragmentManager[] unlockNext = new BombFragmentManager[0];

    [Tooltip("When enough parts are solved.")]
    public UnityEvent onFragmentSolved = new UnityEvent();

    [Tooltip("When this group unlocks.")]
    public UnityEvent onFragmentUnlocked = new UnityEvent();

    [Tooltip("Optional lock animator. Gets the bool 'IsLocked'.")]
    public Animator lockAnim;

    protected int solvedParts;

    public bool isFragmentLocked { get; protected set; }
    public bool IsSolved { get; private set; }
    public BombPart[] Parts => parts;
    public int SolvedCount => solvedParts;
    public int RequiredCount => autoCountParts && parts != null ? parts.Length : toSolveParts;
    public BombManager Bomb => bomb;

    public virtual void InitializeFragment()
    {
        if (autoWire) WireChildren();
        if (autoCountParts && parts != null) toSolveParts = parts.Length;

        foreach (BombPart part in parts)
        {
            if (part == null)
            {
                Debug.LogWarning($"[Bomb] Group '{name}' has an empty slot in Parts.", this);
                continue;
            }
            part.InitializePart();
        }
    }

    private void WireChildren()
    {
        if (parts == null || parts.Length == 0) parts = GetComponentsInChildren<BombPart>(true);

        foreach (BombPart part in parts)
        {
            // Skip parts already wired by hand, so nothing is counted twice.
            if (part != null && !BombWiring.Calls(part.onPartSolved, this, nameof(OnPartSolved)))
                part.onPartSolved.AddListener(OnPartSolved);
        }
    }

    public void OnPartSolved()
    {
        if (IsSolved) return;

        solvedParts += 1;
        if (!CheckIfAllSolved()) return;

        IsSolved = true;
        foreach (BombPart part in parts.Where(p => p != null)) part.SilentLock();
        onFragmentSolved.Invoke();

        foreach (BombFragmentManager next in unlockNext)
        {
            // Skip groups an event already unlocks, so their events don't run twice.
            if (next != null && !BombWiring.Calls(onFragmentSolved, next, nameof(Unlock))) next.Unlock();
        }
    }

    public bool CheckIfAllSolved() => solvedParts >= toSolveParts;

    public void Unlock()
    {
        isFragmentLocked = false;
        if (lockAnim != null) lockAnim.SetBool("IsLocked", false);

        foreach (BombPart part in parts)
        {
            if (part != null && !part.selfLocked) part.Unlock();
        }
        onFragmentUnlocked.Invoke();
    }

    protected virtual void Reset()
    {
        bomb = GetComponentInParent<BombManager>();
        parts = GetComponentsInChildren<BombPart>(true);
        autoCountParts = true;
        autoWire = true;
    }
}
