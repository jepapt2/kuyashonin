# 筆ボタンの生成記録

## 採用版：尖った先端を自然な毛先へ

組み込み image_gen ツールで主ボタンを編集。中央のまっすぐな帯を保ち、両端を複数の短い不揃いな毛先に変更。

Use case: precise-object-edit. Edit the supplied transparent vermilion brush-painted UI button. Correct ONLY the unnatural sharply pointed spear-like ends. Replace each single central point with a short, irregular cluster of softly ending brush bristles, with varied lengths and fine transparent gaps, as a real wide flat Japanese ink brush touches down and lifts off paper. Ends narrow moderately but finish in SEVERAL soft feathery strands spread across about half the band height, never converge into one point. The left entry can be slightly fuller and shorter, right exit slightly more feathered: natural asymmetry, not mirrored shapes. Keep the central 75 percent straight, horizontal, nearly parallel and constant-thickness, comfortably button-like and solid enough for white UI text. Preserve the existing warm muted vermilion hue, subtle pigment texture, same canvas dimensions and overall placement. Keep the contour understated, no long tails or upward sweep. Not a diamond, leaf, arrow, geometric capsule, spear or ribbon. No text, frame, splatter, shadows, extra strokes, objects or background. Preserve genuine transparent alpha.

## 以前の試案：帯の両端を細くする

組み込み image_gen ツールで主ボタン画像を編集。中央の厚みを保ちながら、左右の筆の入り・抜きを細くした。

Use case: precise-object-edit. Edit the supplied transparent vermilion primary button band. Change ONLY its two ends to create clear thin brush entry and thin brush exit. Leftmost 12 percent tapers from a fine horizontal brush tip into the full-width body, as a calligrapher gradually presses down. Rightmost 12 percent tapers back into a few fine straight bristle tips as pressure lifts. Both tips should be centered at the same vertical midline. Keep the middle 76 percent a STRAIGHT, broadly rectangular, constant-height horizontal band with nearly parallel upper and lower edges, so it still reads unmistakably as a usable UI button. The taper should be natural, gently asymmetric brushwork, NOT a symmetric geometric diamond, ellipse, leaf, ribbon, swoosh or upward tail. Maintain the existing warm muted vermilion pigment, natural subtle bristle texture, canvas size and broad placement. Keep the central area mostly opaque and clear for white UI text added in code. Full mark visible with small transparent margins. No lettering, shadow, splashes, extra strokes, objects, background or outlines. Preserve genuine transparent alpha.

## 以前の試案：まっすぐな帯と短い払い

組み込み image_gen ツールで主ボタンを編集し、曲線的な払いを水平な短い毛先へ変更。

Use case: precise-object-edit. Refine this transparent vermilion brush-painted game button so it remains clearly BUTTON-SHAPED and STRAIGHT. Preserve the muted red pigment and natural bristle texture. Make upper and lower edges nearly horizontal and parallel with a consistent band thickness across the central 85 percent. Remove the upward-curving right tail and the wavy uneven body. Keep only a short subtle horizontal lift-off at the rightmost 8 percent: a few fine bristle tips that continue straight to the right, never rising above the top edge of the button. Left end gently rounded by brush pressure, right end softly tapered but mostly squared off enough to define a button. Overall readable broad horizontal rectangle made with a brush, not a swoosh or calligraphy flourish. Central area solid enough for white UI text. Maintain the same canvas dimensions and broad placement, full mark visible, transparent alpha outside. No text, objects, frame, shadow, extra strokes, splatters or background.

## 採用版の追加編集：主ボタンの払いを強める

組み込み image_gen ツールで主ボタン画像を編集。右端の払いを含む全体を表示し、文字は別のUnity UIとして重ねる。

Use case: precise-object-edit. Edit the supplied transparent vermilion brush button. Make the Japanese calligraphy HARAI (sweeping lift-off) unmistakably stronger: left end has a weighty pressed-brush entry, the rightmost 18 percent sweeps slightly upward and tapers into several long fine flowing bristle tips as the brush lifts away. Clearly directional left-to-right movement, pressure release and elegant dry-brush streaks at the exit. More dynamic calligraphy stroke, less like a rounded rectangular paint swatch. Preserve the warm muted vermilion hue, wide horizontal button proportions, and broad mostly solid central 65 percent suitable for white UI text. Keep the overall height restrained, full stroke visible with no cropping, and use the same canvas and placement as the original as much as possible. No text, ink splatter, extra strokes, paper, outlines, objects, shadows or background. Maintain genuine transparent alpha.

組み込み image_gen ツールで、文字なし・透明背景の主ボタンと補助ボタンを別々に生成。

- 主ボタン: `Assets/Resources/UI/brush-primary.png`
- 補助ボタン: `Assets/Resources/UI/brush-secondary.png`
- 表示: `BrushButtonSurface`。文字・タップ範囲・クリック処理はUnity UI。

## 主ボタンの最終プロンプト

Use case: illustration-story. Asset type: one reusable Japanese brush-painted primary game button surface, genuine transparent PNG. A single broad horizontal vermilion-red brush band, approx 3:1 wide landscape canvas. Flat straight-on graphic, fully visible, centered with minimal transparent margin. Warm subdued vermilion pigment close to #AE3928, matching an understated Japanese old-paper game. Realistic ink-brush character: gently irregular upper/lower edges, restrained dry-brush feathering at left/right ends, subtle pigment density variation, a few fine natural bristle streaks. Broad middle remains mostly solid red for readable white button text to be added in code. Calm refined handcrafted mark, not a wild paint splatter. Softly rounded brush ends without looking like a perfect capsule or geometric rectangle. Narrow consistent edge treatment suitable for nine-slice resizing. No baked-in text, glyphs, symbols, border, white background, paper, shadow, gradients, extra strokes or objects. ONLY ONE horizontal red brush band on genuine transparent alpha.

## 補助ボタンの最終プロンプト

Use case: illustration-story. Asset type: one reusable Japanese brush-drawn secondary game button frame, genuine transparent PNG. A single wide horizontal empty rectangular outline painted with a fine sumi ink brush, approx 3:1 wide landscape canvas. Straight-on flat graphic, centered and fully visible with minimal transparent margin. Restrained warm charcoal-gray ink, gently imperfect hand-drawn corners and line weight, small natural bristle breaks along the edges. The lines must be thin and subtle: understated supporting button, not a bold black stamp or rough heavy box. Slight rounded hand-brushed corners. Broad central interior completely transparent so the game's old-paper background shows through. Narrow edge treatment suitable for nine-slice resizing, calm refined traditional Japanese design. No text, letters, symbols, red pigment, fill, white background, paper texture, shadow, decoration, extra frames, splatters or objects. ONLY ONE delicate charcoal brush rectangle outline on genuine transparent alpha.

