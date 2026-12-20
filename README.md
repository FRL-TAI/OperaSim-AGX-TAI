# OperaSim-AGX-TAI

## 概要
土木機械（油圧ショベル・クローラダンプ・ブルドーザ）と土砂の挙動を再現するシミュレータ [OperaSim-AGX](https://github.com/pwri-opera/OperaSim-AGX) を、自身の研究用に拡張・実装した機能等を保存するリポジトリ。

研究では、ブルドーザ（`d37pxi_24`）の排土板が土から受ける力などを ROS2 で記録し、土質パラメータ（粘着力 c、内部摩擦角 φ）を推定するニューラルネットワークの学習データを自動で集める。ROS2 側のデータ収集パッケージは [WS-Bulldozer](https://github.com/FRL-TAI/WS-Bulldozer) リポジトリの `bull_ope`（[docs/bull_ope/README.md](https://github.com/FRL-TAI/WS-Bulldozer/blob/main/docs/bull_ope/README.md)）。

### ブランチ
| ブランチ | AGX Dynamics | AGXUnity | 用途 |
| --- | --- | --- | --- |
| `agx-2.42` | 2.42.2.1 | 5.6.1 | 今の研究で使う版（載せ替えの内容は [docs/fix/agx_2.42.md](docs/fix/agx_2.42.md)） |
| `main` | 2.37.3.0 | 5.0.1 | 載せ替えの前の版（結果は参考として残す） |

以下は `agx-2.42` ブランチの内容。


## ソフトウェア要件
- Unity：2022.3.16f1
- AGX Dynamics：2.42.2.1（AGXUnity 5.6.1 に対応する版）
  - AGX (Core)
  - Particles
  - Granular
  - Terrain
  - Tracks

### Unityで使用するパッケージ
初回プロジェクト読み込み時に自動的に追加される.  
(もしも追加されなかった場合は手動で追加すること)

- [AGXUnity][AGXUnity page]: 5.6.1（`Assets/AGXUnity/` に置いている）
- [ROS-TCP-Connector][ROS-TCP-Connector page]: 0.7.0-preview
- [URDF-Importer][URDF-Importer page]: 0.5.2-preview
- [UnitySensors, UnitySensorsROS][UnitySensors page]: 2.0.4（`master` の `b1a50503`）
- Shader Graph（`com.unity.shadergraph`）: 14.0.9（AGXUnity 5.6.1 が必要とする）

[AGXUnity page]: https://github.com/Algoryx/AGXUnity
[ROS-TCP-Connector page]: https://github.com/Unity-Technologies/ROS-TCP-Connector
[URDF-Importer page]: https://github.com/Unity-Technologies/URDF-Importer
[UnitySensors page]: https://github.com/Field-Robotics-Japan/UnitySensors


## 実行方法
1. Unity Hubより, 本プロジェクト(OperaSim-AGX-TAI)を追加
2. 追加されたプロジェクトのタイトルを押し, Unity Editorで開く
3. 使うシーンをプロジェクトウィンドウからダブルクリックしてロードする
   - 通常の操作：`Assets/Scenes/MainScene.unity`
   - 研究（データ収集・実験）：`Assets/Research/SoilAdaptiveControl/Scenes/FlatTerrainScene.unity`（[研究用のシーン（平らな地面）](docs/feature/FlatTerrainScene.md)）
4. Assets/AGXUnity/Plugins/x86_64のフォルダへAGX Dynamicsのライセンスファイルをコピー&ペースト
5. RoboticsタブからROS Settingを開き、ROS TCP Endpointで接続するPCのIPアドレスおよびポート番号を入力する（既定は `localhost:10000`）
6. Playボタンを押してシミュレーションを実行


## 自作部分に関して
研究に直接関わるもの（自作のスクリプト・シーン・地形のデータ）は、すべて `Assets/Research/` 以下にある。`Assets/Research/` の外にある OperaSim-AGX 本体のファイル・設定を変えたものは、[docs/fix/](docs/fix/README.md) にまとめている。

### 置き場所
```
Assets/Research/SoilAdaptiveControl/
├ Scenes/     研究用のシーン
├ Scripts/    自作のスクリプト（フォルダは、付ける GameObject の用途と同じ分け方）
│  ├ Control/      SimControl に付けるもの
│  ├ Sensors/      MachineSensors に付けるもの
│  ├ Truth/        SimTruth に付けるもの
│  ├ Overlay/      Overlay に付けるもの
│  ├ Diagnostics/  Diagnostics に付けるもの（検証用）
│  └ Common/       GameObject に付けない共通の処理
└ Terrain/    地形のデータ
```

スクリプトごとの説明は [docs/feature/](docs/feature/README.md) にある。

### 自作の GameObject の扱い方
自作のコンポーネントは、Hierarchy の見出し `------ RESEARCH ------` の下にある、用途ごとの 5 つの GameObject のどれかに付ける。どれもシーンのルートにあり、子は持たない。用途の GameObject は増やさない。

GameObject は「何のためにあるか」で分け、配信・購読するトピックの名前空間とそろえる。研究の方針（推定器の入力は実機で計測できる量に限り、シミュレーションの真値は正解ラベルにだけ使う）が、Hierarchy で見て分かるようにするため。

| GameObject | 用途 | トピックの目安 | スクリプトの置き場所 |
| --- | --- | --- | --- |
| `SimControl` | シミュレーションの進め方（エピソード・読み込み直し）。物理やエピソードの状態を変える | `/sim/episode_cmd`・`/sim/episode_status` | `Scripts/Control/` |
| `MachineSensors` | 機体の観測。実機ではセンサ（またはその代わり）に当たる値 | `/d37pxi_24/*` | `Scripts/Sensors/` |
| `SimTruth` | シミュレーションでしか取れない真値。正解ラベル・検証用で、制御・推定の入力には使わない | `/sim/*_truth` | `Scripts/Truth/` |
| `Overlay` | Game ビューへの表示だけ。物理にも記録にも影響しない | `/estimation/*`（受けるだけ） | `Scripts/Overlay/` |
| `Diagnostics` | 検証・調査用。外しても収集・推定は動く。普段使わないものは無効にしておく | なし（Console・Editor.log に出す） | `Scripts/Diagnostics/` |

新しいコンポーネントは、次の順に問うて付ける先を決める。

1. 物理やエピソードを動かすか → `SimControl`
2. 実機でも取れる（取れるはずの）量を送るか → `MachineSensors`
3. シミュレーションの真値を送るか → `SimTruth`
4. 描くだけか → `Overlay`
5. どれでもない（調べるため）→ `Diagnostics`

GameObject に付けない共通の処理は `Scripts/Common/` に置く。シーンに保存されず実行時に付く・作られるもの（`CommandWatchdog` など）と、各 GameObject に付いているコンポーネントの設定は、[FlatTerrainScene](docs/feature/FlatTerrainScene.md) §3 にある。


## ドキュメント
| フォルダ | 中身 | 入口 |
| --- | --- | --- |
| `docs/feature/` | 自作の機能（`Assets/Research/` のシーン・スクリプト）の説明 | [docs/feature/README.md](docs/feature/README.md) |
| `docs/ros/` | ROS 2 との通信（トピック） | [docs/ros/README.md](docs/ros/README.md) |
| `docs/fix/` | OperaSim-AGX 本体への変更 | [docs/fix/README.md](docs/fix/README.md) |
| `docs/tips/` | はまりどころと対処 | [docs/tips/README.md](docs/tips/README.md) |
