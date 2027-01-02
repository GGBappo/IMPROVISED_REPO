using UnityEngine;

/// <summary> The final defuse button inside the core. </summary>
[AddComponentMenu("Improv/Bomb/Parts/Core Defuse Part")]
public class TestCore01 : BombPart
{
    [Header("When defused")]
    [Tooltip("Optional animator. Gets the trigger 'Defused'.")]
    [SerializeField] Animator anim;

    [Tooltip("Optional: swaps the renderer to this material.")]
    public Material disabledMaterial;
    public MeshRenderer render;

    protected override bool TryUse(PartUse use)
    {
        Solve();
        return true;
    }

    protected override void Solve()
    {
        base.Solve();
        if (render != null && disabledMaterial != null) render.material = disabledMaterial;
        if (anim != null) anim.SetTrigger("Defused");
    }
}
