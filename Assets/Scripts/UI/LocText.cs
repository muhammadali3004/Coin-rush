using TMPro;
using UnityEngine;

/// <summary>
/// Translates a fixed label (its Uzbek text is the key). Leaves the text alone if the game has
/// since written something else into it (dynamic labels are translated by UIManager).
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    [Tooltip("Uzbek source text. Filled from the label at build time.")]
    public string key;

    TMP_Text label;

    void Awake()
    {
        label = GetComponent<TMP_Text>();
        if (string.IsNullOrEmpty(key)) key = label.text;
    }

    void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    void OnDisable() => Loc.Changed -= Apply;

    void Apply()
    {
        if (label == null) return;
        if (!Loc.IsAnyOf(key, label.text)) return; // overwritten by game code: not a fixed label any more
        label.text = Loc.T(key);
    }
}
