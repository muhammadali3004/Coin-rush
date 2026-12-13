using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Squash a button while it is pressed.</summary>
public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.93f;
    float target = 1f;

    public void OnPointerDown(PointerEventData e) => target = pressedScale;
    public void OnPointerUp(PointerEventData e) => target = 1f;
    public void OnPointerExit(PointerEventData e) => target = 1f;

    void OnDisable()
    {
        target = 1f;
        transform.localScale = Vector3.one;
    }

    void Update()
    {
        float s = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 2f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
