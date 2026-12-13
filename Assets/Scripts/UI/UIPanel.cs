using UnityEngine;

/// <summary>A screen or popup that fades and scales in when shown. Works while the game is paused.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIPanel : MonoBehaviour
{
    public float fadeTime = 0.18f;
    [Tooltip("Optional child that pops in with a small scale animation (e.g. the card).")]
    public RectTransform popTarget;

    CanvasGroup group;

    public bool IsShown => gameObject.activeSelf;

    void Awake() => group = GetComponent<CanvasGroup>();

    public void Show()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        gameObject.SetActive(true);
        group.alpha = 0f;
        group.interactable = true;
        group.blocksRaycasts = true;
        if (popTarget) popTarget.localScale = Vector3.one * 0.9f;
    }

    public void Hide() => gameObject.SetActive(false);

    void Update()
    {
        float step = Time.unscaledDeltaTime / fadeTime;
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, step);
        if (popTarget) popTarget.localScale = Vector3.MoveTowards(popTarget.localScale, Vector3.one, step * 0.1f);
    }
}
