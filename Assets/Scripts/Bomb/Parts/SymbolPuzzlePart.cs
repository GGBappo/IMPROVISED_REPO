using UnityEngine;

/// <summary>
/// Click symbols until their colours match the code. It can start "overcharged"
/// (colours jump around) until DisableOvercharged() and EnableElectricity() are called.
/// </summary>
[AddComponentMenu("Improv/Bomb/Parts/Symbol Puzzle Part")]
public class SymbolPuzzlePart : BombPart
{
    [Header("Symbols")]
    [SerializeField] private Symbol[] symbols;

    [Tooltip("Target colour number for each symbol, same order as Symbols.")]
    [SerializeField] private int[] code;

    [Header("Overcharge")]
    [Tooltip("Colours jump around until something calls DisableOvercharged().")]
    [SerializeField] private bool startsOvercharged = true;

    [Tooltip("Seconds between jumps.")]
    [SerializeField] private float overTime;

    [Tooltip("Seconds between jumps if power arrives while still overcharged.")]
    [SerializeField] private float veryOverTime;

    // Safety limit: a mis-set part (e.g. one colour only) must not freeze the game.
    private const int MaxReshuffles = 100;

    private bool overcharged;
    private bool electricity;
    private float overCounter;

    public Symbol[] Symbols => symbols;
    public int[] Code => code;
    protected override PartElement[] Elements => symbols;

    private void Awake() => overcharged = startsOvercharged;

    protected override bool TryUse(PartUse use)
    {
        SymbolCombination.Click(symbols[use.Element]);
        if (SymbolCombination.Matches(symbols, code)) Solve();
        return true;
    }

    private void Update()
    {
        if (!overcharged || symbols == null || symbols.Length == 0) return;

        if (overCounter > 0)
        {
            overCounter -= Time.deltaTime;
            return;
        }

        overCounter = overTime;
        // Never let the random jumping land on the answer.
        for (int tries = 0; tries < MaxReshuffles; tries++)
        {
            symbols[Random.Range(0, symbols.Length)].icon.NextColor();
            if (!SymbolCombination.Matches(symbols, code)) break;
        }
    }

    public void DisableOvercharged()
    {
        overcharged = false;
        if (electricity)
        {
            Unlock();
            return;
        }

        foreach (Symbol symbol in symbols)
        {
            symbol.icon.disabled = true;
            symbol.icon.NextColor();
        }
    }

    public void EnableElectricity()
    {
        electricity = true;
        if (overcharged)
        {
            overTime = veryOverTime;
            return;
        }

        for (int tries = 0; tries < MaxReshuffles; tries++)
        {
            foreach (Symbol symbol in symbols)
            {
                symbol.icon.disabled = false;
                symbol.icon.NextColor();
            }
            if (!SymbolCombination.Matches(symbols, code)) break;
        }
        Unlock();
    }

    protected override void Reset()
    {
        base.Reset();
        symbols = GetComponentsInChildren<Symbol>(true);
        code = new int[symbols.Length];
    }
}
