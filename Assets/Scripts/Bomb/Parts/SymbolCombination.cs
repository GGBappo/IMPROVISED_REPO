using UnityEngine;

/// <summary> Shared rules for parts made of colour-cycling symbols. </summary>
public static class SymbolCombination
{
    public static bool Matches(Symbol[] symbols, int[] code)
    {
        if (symbols == null || code == null || symbols.Length != code.Length) return false;

        for (int i = 0; i < symbols.Length; i++)
        {
            if (symbols[i].icon.current != code[i]) return false;
        }
        return true;
    }

    /// <summary> The player clicked one symbol: animate it and step its colour. </summary>
    public static void Click(Symbol symbol)
    {
        if (symbol.anim != null) symbol.anim.SetTrigger("Click");
        symbol.icon.NextColor();
        symbol.RemoveHighlight();
    }
}
