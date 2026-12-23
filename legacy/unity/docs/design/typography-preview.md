# 書体比較サンプル

和風の雰囲気と、ゲームのお題の読みやすさを比較するための記録。
デザインベースv0.1の保存画像は上書きせず、別のサンプルとして残す。

## 現在の比較状態：Kaisei Tokumin Bold

行書は読みにくいというフィードバックを受け、崩し字ではない太めの明朝体に差し替えた。
公式の説明でも、見出しでの力強さと読みやすさを意識した書体として紹介されている。

- 取得元: https://github.com/google/fonts/tree/main/ofl/kaiseitokumin
- TTFをUnityのFontアセットとしてインポート。追加のAsset Storeパッケージは使用しない。
- タイトル・お題・大きな案内・ボタンへ適用し、残り時間や成績明細はUI書体のまま。
- フォント自体がBoldなので人工的な太字は重ねず、行書用の1.3倍補正も外す。
- SIL Open Font License 1.1の全文をフォント本体と一緒に同梱する。

![明朝体の回答画面](screens/kaisei-answer.png)

![明朝体の結果画面](screens/kaisei-results.png)

## 過去の比較：衡山毛筆フォント行書

- 試用書体: 衡山毛筆フォント行書（青柳衡山氏、武蔵システム配布）。
- 公式配布元: https://opentype.jp/kouzangyousho.htm
- 適用箇所: タイトル、見出し、お題、ボタンなどの大きな文字。
- 残り時間、成績の明細、小さい補足は従来の読みやすい書体。
- 行書の字面が小さめなので、同じ指定サイズに対して表示サイズを1.3倍に補正する。
- フォント本体をプロジェクトに同梱。OSに当該フォントがなくても行書を表示できる。
- 取得元と使用条件: [フォントの記録](../../Assets/Resources/Fonts/README.md)。

この行書は読みづらいとのフィードバックがあり、現在の表示からは外している。比較記録として画像を保持する。
`RecitationTypography` で表示用の書体をまとめ、ボタンのCaption Fontを個別指定した場合はその指定を優先する。

![行書の回答画面](screens/gyosho-answer.png)

![行書の結果画面](screens/gyosho-results.png)

## 五書体の一覧比較

「明朝体が少し上品すぎる」というフィードバックを受けた比較。
現在のゲームの書体は変えず、別の比較画像として保存する。
同じ文字とサイズを使い、元のフォントに疑似的な太字を加えていない。

| 番号 | 候補 | 比較の観点 | 公式配布元 |
| --- | --- | --- | --- |
| 01 | Kaisei Tokumin Bold | 現行の端正な明朝 | https://github.com/google/fonts/tree/main/ofl/kaiseitokumin |
| 02 | Zen Antique | 古風な味わいと太さの変化 | https://github.com/google/fonts/tree/main/ofl/zenantique |
| 03 | Yuji Boku | 素朴で温かい筆文字 | https://github.com/google/fonts/tree/main/ofl/yujiboku |
| 04 | New Tegomin | 不揃いな手書き明朝 | https://github.com/google/fonts/tree/main/ofl/newtegomin |
| 05 | Yusei Magic | マジック風の親しみやすい手書き | https://github.com/google/fonts/tree/main/ofl/yuseimagic |

![五書体の比較](screens/font-candidates.png)

Unityの `Tools > Kuyashonin > Export font candidate sheet` で再出力できる。
比較用フォントは `Assets/DesignPreview/Fonts/`、各候補のライセンス文は同フォルダー内に保存している。
