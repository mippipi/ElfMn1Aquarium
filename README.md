# ELF-MN1 デスクトップ水族館

Sony 空間再現ディスプレイ **ELF-MN1** 向けの水族館アプリです。
ネオンテトラ25匹の群泳（Boids）とエンゼルフィッシュ3匹が、水草・岩・流木のある水槽の中を泳ぎます。
モデル・音・演出はすべて手続き生成で、外部アセットは不要です。

- 対象: Windows PC（Unity 6.0 / 6.3 + URP + ELF-MN1 SDK 3.0.0 Unity Plugin）
- 操作: **スペース** = 餌やり、**N** = 昼/夜切替、**M** = ミュート

## フォルダ構成

```
Assets/
  Scripts/
    AquariumBootstrap.cs   起点。シーンに置くのはこれだけ
    FishFactory.cs         魚メッシュの手続き生成（頂点カラー）
    TetraSchool.cs         ネオンテトラの群泳（Boids）
    AngelFish.cs           エンゼルフィッシュの単独遊泳
    TankBuilder.cs         砂底・岩・流木・水草・水面・光の筋・フレーム
    BubbleSystem.cs        エアストーンと泡（ParticleSystem）
    FoodSystem.cs          餌ペレット
    AutoUpdater.cs         GitHub Releases の自動アップデート確認
  Resources/Shaders/       ※ビルドで除外されないよう Resources 配下に置いています
    Fish.shader            魚のくねり（頂点シェーダー）
    Plant.shader           水草の揺れ
    WaterSurface.shader    水面の揺らぎ
    LightShaft.shader      光の筋（加算ブレンド）
  Audio/
    aquarium_ambient.wav   生成した環境音（水の流れ＋泡、30秒ループ）
tools/
  generate_ambient.py      環境音の生成スクリプト（numpy使用）
GEMINI_REVIEW.md           Geminiコードレビューと対応記録
```

## セットアップ手順

### 1. Unity 6 のインストール
Unity Hub から **Unity 6.0 または 6.3**（Windows Build Support 付き）をインストールします。
ELF-MN1 SDK 3.0.0 の対応バージョンは Unity 6.0 / 6.3 です（Unity 2022.3 は非対応）。

### 2. ELF-MN1 SDK のダウンロード
開発者サイトから以下2点をダウンロードします（非商用利用は無償）。

- SDK ダウンロードページ: https://xyn.sony.net/en/developer/setup/spatial-reality-display-mini/download-info
  - **Unity Plugin**: `srdisplay-unity-plugin_v3.0.0.11040.unitypackage`
  - **Spatial Reality Display Settings Installer**: `srdisplay-settings-installer-3.0.0.10220.msi`

### 3. Spatial Reality Display Settings のインストール（PC側）
ELF-MN1 を PC に接続し、`srdisplay-settings-installer-3.0.0.10220.msi` を実行して
ドライバー／ランタイム／設定アプリをインストールします。
Unity Editor の Play モードで ELF-MN1 に表示するためにも必要です。

### 4. URP プロジェクト作成とファイル取り込み
1. Unity Hub で **Universal 3D (URP)** テンプレートの新規プロジェクトを作成します。
2. 本パッケージの `Assets/` フォルダの中身を、プロジェクトの `Assets/` にコピーします
   （`Scripts` / `Resources` / `Audio` の3フォルダ）。
3. `Assets > Import Package > Custom Package` で
   `srdisplay-unity-plugin_v3.0.0.11040.unitypackage` をインポートします（全項目チェックのまま Import）。

### 5. プロジェクト設定
- **Project Settings > Player > Active Input Handling** を **Both** にします
  （旧 Input Manager の `Input.GetKeyDown` を使うため）。
- **Project Settings > Quality** で各 Quality Level の **VSync Count** を **Don't Sync** にします
  （SDK の推奨設定。遅延を減らすため）。
- **Project Settings > Graphics > Always Included Shaders** に、念のため以下を追加します
  （カスタムシェーダーは `Assets/Resources` 配下にあるため通常はビルドに含まれますが、
  URP 標準シェーダーの除外防止として推奨）:
  - `Aquarium/Fish`、`Aquarium/Plant`、`Aquarium/WaterSurface`、`Aquarium/LightShaft`
  - `Universal Render Pipeline/Lit`、`Universal Render Pipeline/Particles/Unlit`

### 6. シーン設定
1. 新規シーンを開き、デフォルトの **Main Camera を削除**します。
2. `Assets/SRDisplayUnityPlugin/Runtime/Prefabs` から **PortraitSRDisplayManager** プレハブを
   Hierarchy に配置します（青いワイヤーフレームのボックスが表示領域です）。
   任意で **SRDisplayBox** プレハブも置くと、水槽の壁・床の目安になります。
3. 空の GameObject を作り、名前を `Aquarium` などにして、
   **AquariumBootstrap** コンポーネントを追加します。
4. AquariumBootstrap の **Ambient Clip** に `Assets/Audio/aquarium_ambient.wav` をドラッグします。
5. **Tank Size** を PortraitSRDisplayManager の表示ボックス（ギズモ）に合わせて調整します（下記）。

### 7. 実行 / ビルド
- **Play モード**: ELF-MN1 を接続した状態で Play すると、水族館が表示されます。
- **ビルド**: `File > Build Settings` でシーンを追加し、Architecture が **Intel 64-bit** であることを
  確認して Build します。生成された exe を実行すると ELF-MN1 に表示されます。

## 水槽サイズ（Tank Size）の調整

- デフォルトは幅0.30m × 高さ0.35m × 奥行き0.20m です。原点は水槽中心、底面は y = -高さ/2 です。
- **PortraitSRDisplayManager の表示ボックス（青いギズモ）の内側に水槽が収まるよう**、
  Inspector で Tank Size を調整してください。はみ出すと、頭を動かしたときに水槽の枠が
  画面端で切れて立体感が崩れます。
- 魚の大きさ・泳ぐ速度・水草の高さなどはすべて Tank Size に比例して自動調整されます。
  サイズを変えたら Play し直すだけで反映されます。
- Aquarium オブジェクト自体の位置・回転で、水槽全体の配置も微調整できます。

## 操作キー

| キー | 動作 |
|---|---|
| スペース | 餌やり（餌が水面から落ち、魚が集まります） |
| N | 昼 / 夜 切替（夜は青い照明になります） |
| M | 環境音のミュート切替 |

## カスタマイズ

AquariumBootstrap の Inspector で変更できます。

- `Tetra Count` / `Angel Count`: 魚の数
- `Ambient Volume`: 環境音の音量
- `Random Seed`: 岩・水草配置などの乱数シード
- `Start At Night`: 夜モードで開始

環境音ファイル `Assets/Audio/aquarium_ambient.wav` はリポジトリに含まれていません。
`tools/generate_ambient.py` で生成できます（numpy が必要です）。作り直す場合も同じコマンドです。

```powershell
python tools\generate_ambient.py Assets\Audio\aquarium_ambient.wav
```

## トラブルシューティング

- **魚や水草がピンク色になる**: シェーダーがビルドに含まれていません。
  手順5の Always Included Shaders を確認し、`Assets/Resources/Shaders` が
  プロジェクトにコピーされているか確認してください。
- **キーが効かない**: Active Input Handling が **Both** になっているか確認してください（手順5）。
- **音が出ない**: Ambient Clip に wav が割り当てられているか確認してください。
  未割り当ての場合は Console に警告が出ます。
- **ELF-MN1 に表示されない / 立体にならない**:
  Spatial Reality Display Settings がインストール済みか、ELF-MN1 が
  DisplayPort Alternate Mode 対応の USB-C で接続されているか、
  PortraitSRDisplayManager がシーンにあるかを確認してください。
  SDK 公式のセットアップ手順: https://xyn.sony.net/en/developer/setup/spatial-reality-display-mini/unity/setup
- **水槽が表示ボックスからはみ出す**: Tank Size を小さくしてください（上記「水槽サイズの調整」）。

## 動作確認状況（正直な注記）

- このパッケージは Linux 環境で作成されており、**Unity でのビルド・実機表示は未検証**です。
- C# コードは UnityEngine のスタブ参照によるコンパイルチェック（構文・型）を通過しています。
- Gemini（gemini-3.6-flash）によるコードレビューを実施し、本物の問題は修正済みです。
  詳細は `GEMINI_REVIEW.md` を参照してください。
- 初回 Play 時に Console のエラー／警告が出た場合は、その内容を教えていただければ修正します。

## 自動アップデート / Auto-update

起動時に GitHub Releases（https://github.com/mippipi/ElfMn1Aquarium/releases）を確認し、
新しいバージョンがあれば画面下部に通知を表示します。「アップデート」を選ぶと
zip をダウンロード（SHA256 ダイジェスト検証付き）し、アプリ終了後に自動で
上書き展開して再起動します。オフライン時や確認失敗時は何も表示しません。
無効化する場合はレジストリの PlayerPrefs `AutoUpdateEnabled` を 0 にしてください。

On startup the app checks GitHub Releases for a newer version and shows a
small prompt if one exists. Choosing "Update" downloads the release zip
(SHA256-verified when the API provides a digest), then a generated batch
file extracts it over the install folder after the app exits and relaunches
it. Failures are silent. Set PlayerPrefs `AutoUpdateEnabled` to 0 to disable.

## ライセンス / License

MIT License（LICENSE ファイル参照）。Sony ELF-MN1 SDK プラグインは含まれていません。
SDK は Sony 開発者サイトから別途取得してください。

MIT License (see LICENSE). The Sony ELF-MN1 SDK plugin is not included;
download it separately from Sony's developer site.
