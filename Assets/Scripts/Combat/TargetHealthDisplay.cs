using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(DamageableTarget))]
public class TargetHealthDisplay : MonoBehaviour
{
    [SerializeField] private Transform billboard;
    [SerializeField] private Transform fill;
    [SerializeField] private MeshRenderer fillRenderer;
    [SerializeField, Min(0.01f)] private float fullWidth = 0.82f;

    private DamageableTarget target;
    private Camera viewCamera;
    private MaterialPropertyBlock properties;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        target = GetComponent<DamageableTarget>();
        properties = new MaterialPropertyBlock();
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
}
