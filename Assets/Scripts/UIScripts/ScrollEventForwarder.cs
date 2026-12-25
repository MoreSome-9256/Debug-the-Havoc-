using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ScrollEventForwarder : MonoBehaviour, IScrollHandler
{
    [SerializeField] private ScrollRect targetScrollRect;

    private void Awake()
    {
        if (targetScrollRect == null)
            targetScrollRect = GetComponentInParent<ScrollRect>();
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (targetScrollRect != null)
            targetScrollRect.OnScroll(eventData);
    }
}