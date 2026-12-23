# 空也上人 Unity版（保存用）

標準の開発環境は[ルートのGodot版](../../README.md)です。以下は移行前のUnity実装の説明です。

声でひらがなや短い音の並びを唱える、Unity 2Dの音声認識ゲームです。Androidの試作は日本語をオフラインで認識します。

採用した画面・配色・素材・再利用部品は [デザインベース v0.1](docs/design/README.md) にまとめています。

## 起動

1. Unity Hubで、このリポジトリのルートをプロジェクトとして開く。
2. `ProjectSettings/ProjectVersion.txt` に記載のUnity Editorを使う。
3. `Assets/Scenes/SampleScene.unity` を開いて Play を押し、ステージを選ぶ。エディターでは仮の入力で判定を試せる。

Android実機では、Unity Hubで Android Build Support（SDK・NDK・OpenJDKを含む）を追加する。Unityの Build Profiles で Android のプロファイルを作成して有効化し、USBデバッグを許可した端末をつないで Build And Run を実行する。

Voskの日本語モデルは `Models/vosk-model-small-ja-0.22.zip` にあり、Androidビルドに同梱される。

## 試作譜面

`Assets/Resources/Stages/Stage01.json` の順に、文字だけのお題と写真入りのお題が出る。
`reading` は唱える読み、`image` は Resources からの拡張子なしの画像パス、`showReading` は写真への読み仮名表示。
各お題の `timeLimitSeconds` で制限時間を指定する。

傘の写真は [Folded Umbrella.jpg（Swethasakthivel、CC0 1.0）](https://commons.wikimedia.org/wiki/File:Folded_Umbrella.jpg)。

ステージ01は「なむ・あみ・だ・ぶつ」の単体練習・累積出題・並べ替え・写真入り出題の全11段階。
2語・3語・4語を追加した直後に並べ替えを挟み、覚えた順ではなく表示された順に唱える。
各段階の `introduction` は録音開始前の説明として表示される。
正解・不正解・時間切れのいずれも、判定後に次の段階へ進む。
最後の段階の判定が終わると結果画面になり、「もう一度遊ぶ」で最初から再開できる。
ステージを指定しない `RecitationRound` は従来の文字認識確認モードとして使える。

## ステージ・スコア

**決定済みのルールは[ゲームルール](docs/game-rules.md)を参照。**
失敗・時間切れは加点なし、コンボをリセットして次のお題へ進む。

起動時に3ステージから選ぶ。すべて最初から選択できる。

| ステージ | 難易度 | 内容 | 制限時間 |
| --- | --- | --- | --- |
| 1 読みの練習 | 入門 | 単体練習・累積・並べ替え・写真の11段階 | 各8秒 |
| 2 右から唱える | 初級 | 2〜4個を右から左に読む、5段階 | 各8秒 |
| 3 長い並びに挑戦 | 中級 | 4〜6個の並び、5段階 | 各6秒 |

各ステージは `Stage01.json`〜`Stage03.json` で定義する。`title` が名前、`difficulty` が難易度。
初級・中級は入門で紹介する「なむ・あみ・だ・ぶつ」を使用する。

- 正解は1,000点。連続正解は2コンボ目から100点ずつ加算し、最大400点のボーナス。
- 不正解・時間切れは加点なし・減点なしでコンボが0になり、次のお題へ進む。
- 同じ段階の正解への加点は1回だけ。認識の速さはスコアに影響しない。
- 結果画面にスコア・評価・正解率・最大コンボ・失敗回数を表示する。正解率は正解したお題数÷全判定済みお題数。
- 評価は正解率100%でS、75%以上でA、50%以上でB、50%未満でC。
- クリア後は再プレイ・次のステージ・ステージ選択へ進める。最終ステージには次へボタンを出さない。
- 再プレイ・ステージ変更でスコアと成績をリセットする。成績の永続保存はまだ行わない。

## 実機なしの検証

Unity EditorのPlayで「仮入力・正しい文字」「仮入力・違う文字」を使い、成否によらない進行を確認できる。
録音開始前の説明中は制限時間が減らない。

判定とステージ進行の自動テストは .NET 8 SDK で実行する（追加パッケージ不要）。

```sh
dotnet run --project Tests/RecitationRound/RecitationRound.Tests.csproj
```

正解・誤順・不足・重複・認識不能・無音・期限ちょうどの回答、再挑戦、クリア、再プレイ、追加ステージ、スコア・コンボ・評価を検証する。
マイク入力、認識精度・遅延、権限、中断復帰の確認はAndroid実機で別途行う。

## 横画面UI

ステージ選択・回答・結果の3画面は16:9の横画面を基本にし、画面のセーフエリア内に配置する。
端末は横向きで固定。空也上人の立ち絵は専用の配置枠を設けており、素材は後から追加する。
背景にはサンプルを参照して画像生成ツールで制作した `Assets/Resources/UI/aged-paper.png` を使用する。
黄ばみ・繊維・色むら・しわはこの画像に含まれており、手続き的なしわは使用しない。
ステージ選択とお題の札は共通の `AgedPaperCard` コンポーネントを使う。
表面は `Assets/Resources/UI/aged-card.png` の透明PNGで、紙の縁・染み・繊維を含む。
9スライス表示でカードの大きさを変えても縁の厚みを保つ。インポート設定は `AgedPaperCardImporter` で揃える。
文字・数字・ボタン・タイマーはUnity UIで表示し、背景画像に焼き込まない。
生成時の指示は `Art/UI/aged-paper.prompt.md` に記録する。

矢印・マイク・評価印の編集元は `Art/UI/*.svg`。
`card.svg` は初期案として残しており、現在のカードには `aged-card.png` を使用する。
追加ライブラリなしの `python3 Tools/export_ui.py` で `Assets/Resources/UI/*.png` に書き出す。
Unityでは書き出したPNGを使うため、SVG読み込み用パッケージは不要。
エクスポーターはこのプロジェクトで使う単色の矩形・円・直線パスだけに対応する。

ステージの `rightToLeft: true` は、札を表示する順序を保ったまま右から読みを照合する。
例：表示が「あみ｜なむ」なら正解は「なむあみ」。「なむ」自体の文字順は反転しない。
画面の案内・札の番号・矢印と、Editorの仮入力にもこの設定を反映する。

Unityのメニュー `Tools > Kuyashonin > Export UI previews` で、実際の3画面を
`.utmp/UiPreviews/` にPNGとして出力できる。プレビューはシーンを保存・置換しない。

主ボタンは朱色の筆帯、補助ボタンは墨色の筆枠を `BrushButtonSurface` で表示する。
画像は `Assets/Resources/UI/brush-primary.png` と `brush-secondary.png`。
画像の透明な外余白だけをSpriteの表示範囲から外し、9スライスで端の筆跡を保つ。
ボタンの文字はUnity UI、タップ範囲は従来と同じ矩形。生成指示は `Art/UI/brush-buttons.prompt.md` に記録する。

## 再利用する筆ボタン

`Assets/Prefabs/UI/BrushButtonPrimary.prefab`（朱色の主ボタン）と
`BrushButtonSecondary.prefab`（墨の補助ボタン）をCanvasへ配置して使える。
Inspectorの `BrushButton` でVariant、Caption、Caption Font、Font Sizeを設定する。
クリック処理は標準の `Button > On Click`、無効化は `Button > Interactable` を使う。
文字はEditor上でも表示され、Caption Fontが未指定ならOSの日本語フォントを使用する。

コードで作る場合は `BrushButton` を追加して `Initialize(font, text, style, clicked)` を呼ぶ。
動的変更は `Caption`、`Style`、`Interactable`、`OnClick` で行える。
既存の3画面のボタンもこのコンポーネントを使用する。

Prefabの初回作成メニューは `Tools > Kuyashonin > Create brush button prefabs`。
既存のPrefabは上書きしない。スライス済みSpriteもプロジェクト内に保存している。
`BrushButtonPrefabBuilder.CreateAndVerify` のバッチ実行で、Prefabからの生成、文字変更、
クリック、無効状態と画面プレビューを確認できる。

行書を試した表示は [書体比較サンプル](docs/design/typography-preview.md) に保存。
現在は `RecitationTypography` の Kaisei Tokumin Bold（太めの明朝体）を大きな文字に適用した比較状態。
行書のかなが読みにくかったため、字形が崩れない和風書体を試している。
