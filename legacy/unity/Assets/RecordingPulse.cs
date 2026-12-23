using UnityEngine;
using UnityEngine.UI;

// A resolution-independent outline; no texture or material allocation per frame.
public sealed class RecordingPulse : MaskableGraphic
{
    private float progress;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
    }

    public void ShowProgress(float value)
    {
        progress = Mathf.Repeat(value, 1f);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * Mathf.Lerp(.30f, .48f, progress);
        float inner = Mathf.Max(0, radius - 1.8f);
        var tint = color;
        tint.a *= (1 - progress) * .65f;
        const int segments = 64;
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2 / segments;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(rect.center + direction * radius, tint, Vector2.zero);
            mesh.AddVert(rect.center + direction * inner, tint, Vector2.zero);
            if (i == segments) continue;
            int start = i * 2;
            mesh.AddTriangle(start, start + 2, start + 1);
            mesh.AddTriangle(start + 1, start + 2, start + 3);
        }
    }
}
