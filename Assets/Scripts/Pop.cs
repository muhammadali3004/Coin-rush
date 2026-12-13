using UnityEngine;

/// <summary>Grows, fades and destroys itself. Used for the coin pickup effect.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Pop : MonoBehaviour
{
    public float life = 0.3f;
    public float growth = 1.5f;

    SpriteRenderer sr;
    Vector3 startScale;
    float t;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        startScale = transform.localScale;
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / life);
        transform.localScale = startScale * (1f + k * growth);
        var c = sr.color;
        c.a = 1f - k;
        sr.color = c;
        if (k >= 1f) Destroy(gameObject);
    }
}
