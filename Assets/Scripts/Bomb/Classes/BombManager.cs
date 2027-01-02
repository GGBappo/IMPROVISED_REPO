using System.Linq;
using UnityEngine;

/// <summary>
/// The bomb itself: unlocks the starting groups, counts solved groups, opens the core,
/// and ends the level when it is defused or the timer runs out.
/// </summary>
[AddComponentMenu("Improv/Bomb/Bomb")]
public class BombManager : MonoBehaviour
{
    public enum BombState { Armed, Defused, Exploded };

    [Tooltip("Shows what the bomb is doing while playing.")]
    public BombState currentState;

    [Tooltip("Every group on the bomb, including the core.")]
    public BombFragmentManager[] fragments = new BombFragmentManager[0];

    [Tooltip("Groups that are open when the level starts.")]
    public BombFragmentManager[] baseUnlock = new BombFragmentManager[0];

    [Tooltip("How many groups (not counting the core) must be solved to open the core.")]
    public int totalFragments;

    [HideInInspector] public int solvedFragments;

    [Tooltip("The final group.")]
    public CoreManager core;

    [Tooltip("Automatic wiring: fills empty lists from the children, counts the groups, and needs no UnityEvents for group or core progress.")]
    [SerializeField] bool autoSetup = false;

    private void Start() => InitializeBomb();

    public void InitializeBomb()
    {
        if (autoSetup) FindAndWireGroups();

        foreach (BombFragmentManager group in fragments.Where(f => f != null)) group.InitializeFragment();
        foreach (BombFragmentManager group in baseUnlock.Where(f => f != null)) group.Unlock();
    }

    private void FindAndWireGroups()
    {
        if (fragments == null || fragments.Length == 0) fragments = GetComponentsInChildren<BombFragmentManager>(true);
        if (core == null) core = fragments.OfType<CoreManager>().FirstOrDefault();

        BombFragmentManager[] normal = fragments.Where(f => f != null && f != core).ToArray();
        totalFragments = normal.Length;

        foreach (BombFragmentManager group in normal)
        {
            if (!BombWiring.Calls(group.onFragmentSolved, this, nameof(OnFragmentSolved)))
                group.onFragmentSolved.AddListener(OnFragmentSolved);
        }

        if (core != null && !BombWiring.Calls(core.onFragmentSolved, this, nameof(TriggerDefused)))
        {
            core.onFragmentSolved.AddListener(TriggerDefused);
        }

        if (baseUnlock == null || baseUnlock.Length == 0) baseUnlock = normal.Take(1).ToArray();
    }

    private void OnEnable() => GameEvents.OnTimerExpired += TriggerExplosion;
    private void OnDisable() => GameEvents.OnTimerExpired -= TriggerExplosion;

    public void OnFragmentSolved()
    {
        solvedFragments++;
        if (CheckAllSolved() && core != null && !core.IsSolved) core.Open();
    }

    public void TriggerExplosion() => Finish(BombState.Exploded);

    public void TriggerDefused() => Finish(BombState.Defused);

    /// <summary> A bomb ends once: the timer can't blow up a defused bomb. </summary>
    private void Finish(BombState result)
    {
        if (currentState != BombState.Armed) return;

        currentState = result;
        if (result == BombState.Defused) GameSessionData.won = true;
        else GameSessionData.lost = true;
        GameEvents.GlobalStateChanged(GlobalStateType.Outcome);
        Debug.Log(result == BombState.Defused ? "BOMB DEFUSED! :)" : "BOMB EXPLODED! :(");
    }

    private bool CheckAllSolved() => solvedFragments >= totalFragments;

    private void Reset()
    {
        autoSetup = true;
    }
}
