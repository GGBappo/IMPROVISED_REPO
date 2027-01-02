using System.Collections;
using UnityEngine;

public class Wire : PartElement
{
    [Tooltip("Already cut.")]
    public bool isCut;
    [Tooltip("Cutting this wire is a strike.")]
    public bool dontCut;
    public bool isOvercharged;
    public GameObject model;
    public GameObject brokenModel;
    public GameObject overchargeModel;

    void Update()
    {
        if (model != null) model.SetActive(!isCut);
        if (brokenModel != null) brokenModel.SetActive(isCut);
        disabled = isCut;
    }
}
