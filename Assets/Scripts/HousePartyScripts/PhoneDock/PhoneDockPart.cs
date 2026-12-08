using UnityEngine;

public class PhoneDockPart : BombPart
{
    [SerializeField] Transform phoneConnectionTransform;
    private bool isDocked = false;

    
    //Check if Item is equal to the phone
    public override bool OnItemUsed(ItemActionType[] itemActions)
    {
        if(isDocked)
        {
            return false;
        }
        foreach (var action in itemActions)
        {
            if (action == ItemActionType.Place)
            {
                isDocked = true;
                // Additional logic for docking the phone can be added here
                return true;
            }
        }
        return false;
    }
}
