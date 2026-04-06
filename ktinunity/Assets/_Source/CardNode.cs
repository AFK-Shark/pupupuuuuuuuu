using UnityEngine;
using XNode;

[CreateNodeMenu("Reigns/Card")]
public class CardNode : Node
{
    [Input(backingValue = ShowBackingValue.Never)]
    public CardNode previous;

    [Header("Card Info")]
    public string title;

    [TextArea(3, 6)]
    public string description;

    [Header("Left Choice")]
    public string leftChoiceText;
    public int leftChurchDelta;
    public int leftPeopleDelta;
    public int leftArmyDelta;
    public int leftTreasuryDelta;

    [Header("Right Choice")]
    public string rightChoiceText;
    public int rightChurchDelta;
    public int rightPeopleDelta;
    public int rightArmyDelta;
    public int rightTreasuryDelta;

    [Output] public CardNode leftNext;
    [Output] public CardNode rightNext;

    public override object GetValue(NodePort port)
    {
        return null;
    }
}