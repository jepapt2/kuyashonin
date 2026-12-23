# 古紙カードの生成記録

- 方法: 組み込み image_gen ツール。採用済み古紙背景と和風UIサンプルを参照。
- 出力: `Assets/Resources/UI/aged-card.png`（透明PNG）。
- 使用箇所: `AgedPaperCard` によるステージ選択・お題の札。
- 編集方針: 文字と数字はUnity UIで別途描画し、紙の表面だけを画像として使用する。

## 最終プロンプト

Use case: illustration-story. Asset type: production UI card surface, SINGLE blank aged Japanese paper card with genuine transparent background. Input image 1 is the approved game paper background PALETTE AND TEXTURE reference. Image 2 is the original approved UI STYLE reference; specifically match the small torn old-paper tiles behind the Japanese words. Generate ONLY ONE EMPTY paper card, straight-on flat 2D view, roughly 3:2 landscape, isolated transparent cutout. Fill nearly the entire canvas with the card, minimal transparent margin (about 1 percent), entire edge visible and uncropped. Naturally uneven deckle/torn edges, softened corners NOT geometrically rounded, slightly darker browned edges, fine visible fibers, soft small organic wrinkles and slight uneven tan tea-like stains near the edges, a light creamy ivory readable center. Card should be a shade lighter than the reference background, clearly a separate sheet lying on top of it, subtle soft contact shadow only very close to edges. Texture must feel physically real and match the original approved mockup, NOT procedural faceted polygon creases. Keep edge details shallow and narrow for a scalable nine-slice game UI component; broad central 80 percent area low contrast so large dark glyphs remain legible. No gold decorative outline, no frame, no corner rules, no lettering, numbers, symbols, scenery, ink marks, buttons, folded corner, collage or multiple cards. Single horizontal blank aged paper card on truly transparent alpha, no checkerboard graphic.

## 採用版の編集指示（風合いを控えめに）

組み込み image_gen ツールで先のカード画像を編集し、同じ出力先へ反映。

Use case: precise-object-edit. Edit this single transparent old Japanese paper UI card to make its aging MORE RESTRAINED. Preserve the single blank 3:2 landscape card, overall silhouette, placement, dimensions, transparent outside and broad clean readable center. Reduce the brown/yellow edge discoloration and stains by about half, soften the dark torn-edge outline and contact shadow, and make the fraying subtler and less contrasty. The result should feel gently aged ivory washi, not heavily weathered parchment. Retain visible but delicate fine paper fibers, faint natural unevenness and only very subtle wrinkles. Keep enough edge definition for a card laid on a cream paper background. No text, symbols, frame, decorations, objects or extra cards. Preserve genuine transparent alpha around the paper. Do not add new stains or stronger folds.
