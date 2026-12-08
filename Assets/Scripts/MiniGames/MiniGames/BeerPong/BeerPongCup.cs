using System;
using UnityEditor.UI;
using UnityEngine;

public class BeerPongCup : MonoBehaviour
{
    [SerializeField] private int ID;
    [SerializeField] private Transform originalPosition;

    void Start()
    {
        originalPosition = this.transform;
    }

    void OnEnable() 
    {
        
    }

    void OnDisable()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<DraggableBall>() != null)
        {
            GameEvents.PingPongBallEnteredCup(ID, transform);
        }
    }

    public int GetID()
    {
        return ID;
    }
}
