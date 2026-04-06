using XNode;

[CreateNodeMenu("Reigns/Start")]
public class StartNode : Node
{
    [Output] public CardNode firstCard;

    public override object GetValue(NodePort port)
    {
        return null;
    }
}