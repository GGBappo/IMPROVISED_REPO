using UnityEngine;

/// <summary> The final group. The bomb opens it once every other group is solved. </summary>
[AddComponentMenu("Improv/Bomb/Core")]
public class CoreManager : BombFragmentManager
{
    [Tooltip("Optional opening animation. Gets the trigger 'Open'.")]
    [SerializeField] Animator anim;

    public virtual void Open()
    {
        Unlock();
        if (anim != null) anim.SetTrigger("Open");
    }
}
