using UnityEngine;
using UnityEngine.UI;

// Shared surface for stage choices and reading tiles. The text remains live UI.
[AddComponentMenu("UI/Kuyashonin/Aged Paper Card")]
public sealed class AgedPaperCard : Image
{
    public void Configure()
    {
        sprite = Resources.Load<Sprite>("UI/aged-card");
        type = Type.Sliced;
        // Keep torn edges the same thickness on both wide cards and narrow reading tiles.
        pixelsPerUnitMultiplier = 3;
        color = Color.white;
        raycastTarget = false;
    }

    protected override void Awake()
    {
        base.Awake();
        Configure();
    }
}
