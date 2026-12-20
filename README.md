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
研究に直接関わるもの（自作のスクリプト・シーン・地形のデータ）は、すべて `Assets/Research/` 以下にある。`Assets/Research/` の外にある OperaSim-AGX 本体のファイル・設定を変えたものは、[docs/fix/README.md](docs/fix/README.md) にまとめている。

```
Assets/Research/SoilAdaptiveControl/
├ Scenes/     FlatTerrainScene.unity（研究用のシーン（平らな地面））
├ Scripts/     （フォルダは、付ける GameObject の用途と同じ分け方。docs/feature/FlatTerrainScene.md §3）
│  ├ Control/      SimControl：SimEpisodeManager.cs、SceneReloader.cs、CommandWatchdog.cs（実行時に d37pxi_24 に付く）
│  ├ Sensors/      MachineSensors：BladeStatePublisher.cs
│  ├ Truth/        SimTruth：TerrainFieldPublisher.cs、EarthmovingTruthPublisher.cs
│  ├ Overlay/      Overlay：EpisodeStatusOverlay.cs、AutonomousControlOverlay.cs
│  ├ Diagnostics/  Diagnostics（検証用）：ShowShovelForces.cs、MassReport.cs、TrackWheelReport.cs、ReloadDiagnostics.cs、MaterialReadout.cs
│  └ Common/       GameObject に付けない共通の処理：SoilSimUtils.cs、PileVolume.cs
└ Terrain/    FlatTerrainData.asset（平らな地形のデータ）
```

### ROS 2 との通信
- [Topicの詳細について](docs/ros/README.md)

### 追加機能について
- [研究用のシーン（平らな地面）](docs/feature/FlatTerrainScene.md)
- [排土板の状態の配信](docs/feature/BladeStatePublisher.md)
- [刃の前の土の状態の真値の配信](docs/feature/EarthmovingTruthPublisher.md)
- [データ収集のエピソード管理](docs/feature/SimEpisodeManager.md)
- [シーンの読み込み直しによる初期化](docs/feature/SceneReloader.md)
- [データ収集の実行状況の表示](docs/feature/EpisodeStatusOverlay.md)
- [データ収集用の共通処理](docs/feature/SoilSimUtils.md)
- [ブルドーザのブレードに生じる抵抗力の表示](docs/feature/ShowShovelForces.md)（検証用）
- [機体の質量の確認](docs/feature/MassReport.md)（検証用）
- [履帯の車輪と接地長の確認](docs/feature/TrackWheelReport.md)（検証用）

`TerrainFieldPublisher`・`CommandWatchdog`・`MaterialReadout`・`ReloadDiagnostics`・`PileVolume`・`AutonomousControlOverlay` のページはまだない（`TerrainFieldPublisher` は [custom_topics.md](docs/ros/custom_topics.md) の `/sim/terrain_truth` の節）（各スクリプトの先頭のコメントに説明がある）。

### Tips
- [cmd_vel のTopicをpublishしても建機が動かない場合](docs/tips/cmd_vel.md)
- [シーンを閉じるときに AGXUnity.Simulation が作り直される（Some objects were not cleaned up）](docs/tips/simulation_recreated_on_destroy.md)
- [シーンを読み込み直すたびに ROS の接続と HUD 表示がたまる](docs/tips/scene_reload_ros_connection.md)


## ドキュメントの置き場所
| フォルダ | 中身 |
| --- | --- |
| `docs/feature/` | 自作の機能（`Assets/Research/` のスクリプト・シーン）ごとの説明 |
| `docs/ros/` | ROS 2 との通信（トピック） |
| `docs/fix/` | OperaSim-AGX 本体への変更の詳細 |
| `docs/tips/` | はまりどころと対処 |
