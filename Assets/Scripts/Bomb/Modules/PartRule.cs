using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public enum RuleCondition { AllSolved, AnySolved, AtLeast }
public enum RuleAction { Unlock, Solve, Lock, Nothing }

/// <summary>
/// "When THESE parts are solved, do THAT to those parts."
/// Put it on any object. One rule can watch many parts and change many parts.
/// </summary>
[AddComponentMenu("Improv/Bomb/Part Rule")]
public class PartRule : MonoBehaviour
{
    [Header("When")]
    [Tooltip("How many of the watched parts must be solved.")]
    [SerializeField] RuleCondition condition = RuleCondition.AllSolved;

    [Tooltip("Used only with 'At Least'.")]
    [SerializeField] int count = 1;

    [Tooltip("The parts being watched.")]
    [SerializeField] List<BombPart> whenSolved = new List<BombPart>();

    [Header("Then")]
    [SerializeField] RuleAction action = RuleAction.Unlock;

    [Tooltip("The parts the action is applied to.")]
    [SerializeField] List<BombPart> targets = new List<BombPart>();

    [Tooltip("Anything else: lights, sounds, doors.")]
    public UnityEvent onRuleMet = new UnityEvent();

    public bool IsMet { get; private set; }
    public RuleCondition Condition => condition;
    public RuleAction Action => action;
    public IReadOnlyList<BombPart> Watched => whenSolved;
    public IReadOnlyList<BombPart> Targets => targets;
    public int Required => condition == RuleCondition.AllSolved ? whenSolved.Count(p => p != null)
                         : condition == RuleCondition.AnySolved ? 1 : count;
    public int SolvedCount => whenSolved.Count(p => p != null && p.isSolved);

    private void OnEnable()
    {
        foreach (BombPart part in whenSolved.Where(p => p != null)) part.onPartSolved.AddListener(Check);
    }

    private void OnDisable()
    {
        foreach (BombPart part in whenSolved.Where(p => p != null)) part.onPartSolved.RemoveListener(Check);
    }

    private void Check()
    {
        if (IsMet || Required <= 0 || SolvedCount < Required) return;
        IsMet = true;

        foreach (BombPart target in targets.Where(p => p != null))
        {
            switch (action)
            {
                case RuleAction.Unlock: target.Unlock(); break;
                case RuleAction.Solve: target.ForceSolve(); break;
                case RuleAction.Lock: target.SilentLock(); break;
            }
        }
        onRuleMet.Invoke();
    }
}
