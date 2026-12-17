using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(DamageableTarget))]
public class TargetHealthDisplay : MonoBehaviour
{
    [SerializeField] private Transform billboard;
    [SerializeField] private Transform fill;
    [SerializeField] private MeshRenderer fillRenderer;
    [SerializeField, Min(0.01f)] private float fullWidth = 0.82f;
    [SerializeField] private MeshRenderer[] damageRenderers;

    private DamageableTarget target;
    private Camera viewCamera;
    private MaterialPropertyBlock properties;
    private Color[] originalColors;
    private float lastFraction = 1f;
    private float flashUntil;
    private bool wasFlashing;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        target = GetComponent<DamageableTarget>();
        properties = new MaterialPropertyBlock();
        originalColors = new Color[damageRenderers != null ? damageRenderers.Length : 0];
        for (int i = 0; i < originalColors.Length; i++)
        {
            var renderer = damageRenderers[i];
            originalColors[i] = renderer != null && renderer.sharedMaterial != null &&
                renderer.sharedMaterial.HasProperty(BaseColor)
                ? renderer.sharedMaterial.GetColor(BaseColor)
                : Color.gray;
        }
    }

    private void LateUpdate()
    {
        if (billboard == null || fill == null || fillRenderer == null)
            return;

        if (viewCamera == null)
            viewCamera = Camera.main;

        if (viewCamera != null)
            billboard.rotation = viewCamera.transform.rotation;

        float fraction = target.HealthFraction;
        UpdateDamageColor(fraction);
        Vector3 scale = fill.localScale;
        scale.x = fullWidth * fraction;
        fill.localScale = scale;

        Vector3 position = fill.localPosition;
        position.x = -fullWidth * 0.5f + fullWidth * fraction * 0.5f;
        fill.localPosition = position;
        fillRenderer.enabled = fraction > 0f;

        Color color = fraction > 0.5f
            ? Color.Lerp(new Color(1f, 0.72f, 0.08f), new Color(0.12f, 0.9f, 0.4f), (fraction - 0.5f) * 2f)
            : Color.Lerp(new Color(0.95f, 0.12f, 0.06f), new Color(1f, 0.72f, 0.08f), fraction * 2f);
        fillRenderer.GetPropertyBlock(properties);
        properties.SetColor(BaseColor, color);
        properties.SetColor(ColorId, color);
        fillRenderer.SetPropertyBlock(properties);
    }

    private void UpdateDamageColor(float fraction)
    {
        if (fraction < lastFraction)
            flashUntil = Time.time + 0.14f;

        bool flashing = Time.time < flashUntil;
        if (fraction == lastFraction && flashing == wasFlashing)
            return;

        for (int i = 0; i < originalColors.Length; i++)
        {
            var renderer = damageRenderers[i];
            if (renderer == null)
                continue;

            Color color = flashing
                ? new Color(1f, 0.85f, 0.55f)
                : Color.Lerp(originalColors[i], new Color(0.65f, 0.08f, 0.035f), (1f - fraction) * 0.85f);
            renderer.GetPropertyBlock(properties);
            properties.SetColor(BaseColor, color);
            properties.SetColor(ColorId, color);
            renderer.SetPropertyBlock(properties);
        }

        lastFraction = fraction;
        wasFlashing = flashing;
    }
}
