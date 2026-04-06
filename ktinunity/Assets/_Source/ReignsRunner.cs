using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using XNode;

public class ReignsRunner : MonoBehaviour
{
    [Header("Graph")]
    [SerializeField] private ReignsGraph graph;
    [SerializeField] private StartNode startNode;

    [Header("UI")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text leftButtonText;
    [SerializeField] private TMP_Text rightButtonText;

    [Header("Stats UI")]
    [SerializeField] private Slider churchSlider;
    [SerializeField] private Slider peopleSlider;
    [SerializeField] private Slider armySlider;
    [SerializeField] private Slider treasurySlider;

    [SerializeField] private TMP_Text churchValueText;
    [SerializeField] private TMP_Text peopleValueText;
    [SerializeField] private TMP_Text armyValueText;
    [SerializeField] private TMP_Text treasuryValueText;

    [Header("Buttons")]
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button undoButton;

    [Header("Start State")]
    [SerializeField] private KingdomState startState = new KingdomState(50, 50, 50, 50);

    private KingdomState _currentState;
    private CardNode _currentCard;
    private Stack<HistoryEntry> _history = new Stack<HistoryEntry>();

    private void Start()
    {
        _currentState = startState;
        _currentCard = GetStartCard();

        RefreshAll();
    }

    private CardNode GetStartCard()
    {
        if (startNode == null)
        {
            Debug.LogError("StartNode is not assigned.");
            return null;
        }

        NodePort port = startNode.GetOutputPort("firstCard");

        if (port == null || !port.IsConnected)
        {
            Debug.LogError("StartNode firstCard is not connected.");
            return null;
        }

        return port.Connection.node as CardNode;
    }

    public void ChooseLeft()
    {
        if (_currentCard == null)
            return;

        SaveHistory();

        _currentState.Apply(
            _currentCard.leftChurchDelta,
            _currentCard.leftPeopleDelta,
            _currentCard.leftArmyDelta,
            _currentCard.leftTreasuryDelta
        );

        _currentCard = GetNextCard(_currentCard, "leftNext");
        RefreshAll();
    }

    public void ChooseRight()
    {
        if (_currentCard == null)
            return;

        SaveHistory();

        _currentState.Apply(
            _currentCard.rightChurchDelta,
            _currentCard.rightPeopleDelta,
            _currentCard.rightArmyDelta,
            _currentCard.rightTreasuryDelta
        );

        _currentCard = GetNextCard(_currentCard, "rightNext");
        RefreshAll();
    }

    public void UndoMove()
    {
        if (_history.Count == 0)
            return;

        HistoryEntry entry = _history.Pop();
        _currentCard = entry.previousCard;
        _currentState = entry.previousState;

        RefreshAll();
    }

    private void SaveHistory()
    {
        _history.Push(new HistoryEntry(_currentCard, _currentState));
    }

    private CardNode GetNextCard(CardNode fromNode, string portName)
    {
        NodePort port = fromNode.GetOutputPort(portName);

        if (port == null || !port.IsConnected)
            return null;

        return port.Connection.node as CardNode;
    }

    private void RefreshAll()
    {
        RefreshCardUI();
        RefreshStatsUI();

        undoButton.interactable = _history.Count > 0;

        bool canContinue = _currentCard != null && !_currentState.IsDead();
        leftButton.interactable = canContinue;
        rightButton.interactable = canContinue;

        if (_currentState.IsDead())
        {
            titleText.text = "End of the reign";
            descriptionText.text = "One of the bars has dropped to zero. Press Undo to roll back.";
            leftButtonText.text = "-";
            rightButtonText.text = "-";
        }
        else if (_currentCard == null)
        {
            titleText.text = "End of the chain";
            descriptionText.text = "The cards are out of stock. Press Undo to go back.";
            leftButtonText.text = "-";
            rightButtonText.text = "-";
        }
    }

    private void RefreshCardUI()
    {
        if (_currentCard == null || _currentState.IsDead())
            return;

        titleText.text = _currentCard.title;
        descriptionText.text = _currentCard.description;
        leftButtonText.text = _currentCard.leftChoiceText;
        rightButtonText.text = _currentCard.rightChoiceText;
    }

    private void RefreshStatsUI()
    {
        churchSlider.value = _currentState.church;
        peopleSlider.value = _currentState.people;
        armySlider.value = _currentState.army;
        treasurySlider.value = _currentState.treasury;

        churchValueText.text = _currentState.church.ToString();
        peopleValueText.text = _currentState.people.ToString();
        armyValueText.text = _currentState.army.ToString();
        treasuryValueText.text = _currentState.treasury.ToString();
    }
}