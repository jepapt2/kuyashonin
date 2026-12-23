using UnityEngine;
using UnityEngine.UI;

// Brush artwork is separate from labels and from the rectangular tap target.
[AddComponentMenu("UI/Kuyashonin/Brush Button Surface")]
public sealed class BrushButtonSurface : Image
{
    private static Sprite primary;
    private static Sprite secondary;

    public void Configure(bool isSecondary)
    {
        var cached = Resources.Load<Sprite>(isSecondary ? "UI/brush-secondary-sprite" : "UI/brush-primary-sprite");
        if (cached == null) cached = isSecondary ? secondary : primary;
        if (cached == null)
        {
            var texture = Resources.Load<Texture2D>(isSecondary ? "UI/brush-secondary" : "UI/brush-primary");
            // Ignore transparent outer margins without modifying the original generated PNG.
            // Normalized to the source's 2172 x 724 canvas; also supports importer downscaling.
            float sx = texture.width / 2172f;
            float sy = texture.height / 724f;
            var rect = isSecondary ? new Rect(24 * sx, 154 * sy, 2125 * sx, 421 * sy)
                : new Rect(12 * sx, 180 * sy, 2150 * sx, 364 * sy);
            // Preserve both tapered ends rather than stretching them with the button body.
            var border = new Vector4((isSecondary ? 200 : 400) * sx, 48 * sy, (isSecondary ? 200 : 400) * sx, 48 * sy);
            cached = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
            cached.name = isSecondary ? "Sumi brush outline" : "Vermilion brush band";
            if (isSecondary) secondary = cached;
            else primary = cached;
        }
        sprite = cached;
        type = Type.Sliced;
        pixelsPerUnitMultiplier = 8;
        color = Color.white;
        raycastTarget = true;
    }
}
