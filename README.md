# 空也上人

声で読みを唱える2Dゲーム。開発の標準環境をGodot 4 / GDScriptへ移行しました。
現在のGodot版はキーボードによる仮入力で遊べる試作です。マイク録音・Vosk音声認識は未接続です。

## 起動

1. Godot **4.5.1の通常版**を用意する（C#/.NET版は不要）。
2. リポジトリ直下の `project.godot` をインポートする。
3. F5で実行し、ステージを選択する。
4. 「回答を始める」を押し、ひらがなをつなげて入力してEnterまたは「回答する」を押す。

Compatibilityレンダラー、1280×720の横画面が基準です。
Android先行、iOSは将来の対象です。Godot版のAndroid書き出し・実機動作とSwitch対応は未検証です。

## 遊び方

| ステージ | 難易度 | 内容 | 制限時間 |
| --- | --- | --- | --- |
| 1 読みの練習 | 入門 | 単体・累積・並べ替え・写真入り、11問 | 各8秒 |
| 2 右から唱える | 初級 | 2〜4個を右から左に読む、5問 | 各8秒 |
| 3 長い並びに挑戦 | 中級 | 4〜6個の並び、5問 | 各6秒 |

開始前の説明中はタイマーが進みません。正解・不正解・時間切れの後は「次へ」で進みます。
最終問では結果を表示し、再プレイ・次ステージ・ステージ選択へ移れます。
正解は1,000点、連続正解は最大400点のコンボボーナス。不正解と時間切れは加点なしでコンボが切れます。
詳細は[ゲームルール](docs/game-rules.md)を参照してください。

## 構成

- `main.tscn` / `main.gd`：画面とゲーム進行。
- `assets/Stages/`：3ステージのJSONと写真。
- `assets/UI/` / `assets/Fonts/`：紙・筆ボタン・和風フォント。
- `Art/UI/`：SVGや画像生成指示の編集元。
- `tests/smoke.gd`：判定・進行・画面構築のGodot統合テスト。
- `legacy/unity/`：以前のUnity実装、音声認識、テストとデザイン検討。Godotのインポート対象外。

Godot側の素材とステージは `assets/` を編集します。Unity版との自動同期はありません。
音声アダプターを追加する際は、確定した認識結果を `main.gd` の `submit_transcript` に渡します。

## 検証

Godotの実行ファイルを `godot` としてPATHに登録した環境で実行します。

```sh
godot --headless --editor --import --quit
godot --headless --script res://tests/smoke.gd
```

同じ手順をGitHub Actionsでも実行します。画面の見た目・手動操作と実機の音声認識は別途確認が必要です。

## 素材

Kaisei Tokumin Boldのライセンスは `assets/Fonts/KaiseiTokumin-OFL.txt` を参照してください。
傘の写真は [Folded Umbrella.jpg（Swethasakthivel、CC0 1.0）](https://commons.wikimedia.org/wiki/File:Folded_Umbrella.jpg)。
紙や筆ボタンの制作指示は `Art/UI/`、過去のデザイン比較は `legacy/unity/docs/design/` に保存しています。
