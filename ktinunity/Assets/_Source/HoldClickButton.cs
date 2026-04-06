using UnityEngine;
using UnityEngine.EventSystems;

public class HoldClickButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private ClickerGameController gameController;

    private bool _isHolding;
    private float _holdStartTime;

    public void OnPointerDown(PointerEventData eventData)
    {
        _holdStartTime = Time.unscaledTime;
        _isHolding = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    private void OnDisable()
    {
        _isHolding = false;
    }

    private void Release()
    {
        if (!_isHolding || gameController == null)
            return;

        float holdDuration = Time.unscaledTime - _holdStartTime;
        _isHolding = false;

        gameController.ProcessClick(holdDuration);
    }
}