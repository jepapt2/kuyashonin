# 古紙背景の生成記録

- 方法: 組み込み image_gen ツール。承認済みの和風・横画面3画面サンプルを参照画像として使用。
- 出力: `Assets/Resources/UI/aged-paper.png`。
- 用途: 3画面共通の背景。札の表面には文字や山のない中央部分を重ねる。
- 文字・ボタン・人物は含めず、Unity UIと後から制作する空也上人の素材を上に配置する。

## 最終プロンプト

Use case: background-extraction. Asset type: production-ready landscape game background texture, one single 16:9 wide image, ideally 1920x1080. Input image is a STYLE AND BACKGROUND REFERENCE showing three separate game screens, NOT the required output layout. Extract and reconstruct just the aged Japanese paper background from ONE landscape screen in that reference, expanded into one clean landscape background. Match the approved reference's warm ivory/cream washi paper, tangible irregular golden-brown aged spots and cloudy tan discoloration, softly scuffed paper fibers, and naturally softened minute wrinkles embedded in the paper. The reference's softly worn irregular edges and restrained faint gray ink mountains at the very bottom are desirable. Mountains occupy at most the bottom 8 percent, pale atmospheric ink wash. The central and upper field must stay pale enough for dark UI text but visibly organically mottled, NOT uniformly beige. This is scanned old handmade Japanese paper, subtle physically believable old creasing and uneven staining, not digitally embossed polygon facets, not a Voronoi pattern, not evenly tiled procedural noise. Keep the exact restrained aged-paper illustration texture and palette of the reference. All content from the UI must be removed and filled with continuous matching paper: no characters, no monk, no Buddha silhouettes, no lettering, no numbers, no cards, no buttons, no icons, no red marks, no header gold sun or brush streak, no collage or triptych, no drop shadows or objects. Full bleed paper with a softly aged brown edge treatment. Deliver ONLY the clean background asset without any text or labels.


## 採用版の編集プロンプト（山を除去）

組み込み image_gen ツールで、上記出力を参照画像として編集し、同じ出力先へ反映。

Use case: precise-object-edit. Edit the supplied landscape aged Japanese paper background. Change ONLY the bottom strip containing gray ink mountains, hills, trees and scenery: remove all of that landscape artwork and inpaint it with seamlessly matching blank aged paper. Preserve the existing image composition, 16:9 proportions, warm cream and ivory palette, irregular golden-brown mottling and natural stains, subtle paper fibers and minute softened creases across the rest of the image. Preserve the naturally worn brown outer paper border, including the bottom edge. Do not recolor, smooth, brighten or regenerate the central and upper paper field. No mountains, scenery, trees, graphics, characters, text or symbols anywhere. The final asset is only a single unillustrated sheet of the same aged paper.
