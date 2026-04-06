[System.Serializable]
public class HistoryEntry
{
    public CardNode previousCard;
    public KingdomState previousState;

    public HistoryEntry(CardNode previousCard, KingdomState previousState)
    {
        this.previousCard = previousCard;
        this.previousState = previousState;
    }
}