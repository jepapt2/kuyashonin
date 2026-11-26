# 空也上人

声でひらがなや短い音の並びを唱える、Unity 2Dの音声認識ゲームです。Androidの試作は日本語をオフラインで認識します。

## 起動

1. Unity Hubで、このリポジトリのルートをプロジェクトとして開く。
2. `ProjectSettings/ProjectVersion.txt` に記載のUnity Editorを使う。
3. `Assets/Scenes/SampleScene.unity` を開いて Play を押す。エディターでは仮の入力で判定を試せる。

Android実機では、Unity Hubで Android Build Support（SDK・NDK・OpenJDKを含む）を追加する。Unityの Build Profiles で Android のプロファイルを作成して有効化し、USBデバッグを許可した端末をつないで Build And Run を実行する。

Voskの日本語モデルは `Models/vosk-model-small-ja-0.22.zip` にあり、Androidビルドに同梱される。
