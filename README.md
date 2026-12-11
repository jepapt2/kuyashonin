# 空也上人

声でひらがなや短い音の並びを唱える、Unity 2Dの音声認識ゲームです。Androidの試作は日本語をオフラインで認識します。

## 起動

1. Unity Hubで、このリポジトリのルートをプロジェクトとして開く。
2. `ProjectSettings/ProjectVersion.txt` に記載のUnity Editorを使う。
3. `Assets/Scenes/SampleScene.unity` を開いて Play を押す。エディターでは仮の入力で判定を試せる。

Android実機では、Unity Hubで Android Build Support（SDK・NDK・OpenJDKを含む）を追加する。Unityの Build Profiles で Android のプロファイルを作成して有効化し、USBデバッグを許可した端末をつないで Build And Run を実行する。

Voskの日本語モデルは `Models/vosk-model-small-ja-0.22.zip` にあり、Androidビルドに同梱される。

## 試作譜面

`Assets/Resources/Stages/Stage01.json` の順に、文字だけのお題と写真入りのお題が出る。
`reading` は唱える読み、`image` は Resources からの拡張子なしの画像パス、`showReading` は写真への読み仮名表示。
各お題の `timeLimitSeconds` で制限時間を指定する。

傘の写真は [Folded Umbrella.jpg（Swethasakthivel、CC0 1.0）](https://commons.wikimedia.org/wiki/File:Folded_Umbrella.jpg)。

ステージ01は「なむ・あみ・だ・ぶつ」の単体練習と累積出題、写真入り出題の全8段階。
各段階の `introduction` は録音開始前の説明として表示される。
正解で次の段階へ進み、不正解・時間切れでは同じ段階をやり直す。
最後の段階に正解するとステージクリアになり、「もう一度遊ぶ」で最初から再開できる。
ステージを指定しない `RecitationRound` は従来の文字認識確認モードとして使える。

## 実機なしの検証

Unity EditorのPlayで「仮入力・正しい文字」「仮入力・違う文字」を使い、進行と再挑戦を確認できる。
録音開始前の説明中は制限時間が減らない。

判定とステージ進行の自動テストは .NET 8 SDK で実行する（追加パッケージ不要）。

```sh
dotnet run --project Tests/RecitationRound/RecitationRound.Tests.csproj
```

正解・誤順・不足・重複・認識不能・無音・期限ちょうどの回答、再挑戦、クリア、再プレイを検証する。
マイク入力、認識精度・遅延、権限、中断復帰の確認はAndroid実機で別途行う。
