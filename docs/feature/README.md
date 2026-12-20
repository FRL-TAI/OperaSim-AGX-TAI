# 自作の機能

`Assets/Research/SoilAdaptiveControl/` のシーンとスクリプトの説明の入口。スクリプトは、付ける GameObject の用途ごとに並べている（分け方は [リポジトリの README](../../README.md) の「自作の GameObject の扱い方」）。各 GameObject に付いたコンポーネントの、シーンでの設定は [FlatTerrainScene](FlatTerrainScene.md) §3 にある。

## シーン
| シーン | 説明 |
| --- | --- |
| `Scenes/FlatTerrainScene.unity` | [研究用のシーン（平らな地面）](FlatTerrainScene.md) |

## スクリプト
### SimControl（`Scripts/Control/`）
| スクリプト | 役割 | 説明 |
| --- | --- | --- |
| `SimEpisodeManager` | データ収集のエピソード管理（`/sim/episode_cmd` の指令を処理し、`/sim/episode_status` に状態を配信） | [SimEpisodeManager.md](SimEpisodeManager.md) |
| `SceneReloader` | シーンの読み込み直しによる初期化 | [SceneReloader.md](SceneReloader.md) |
| `CommandWatchdog` | 走行・排土板の指令が 0.5 s 来なければブルドーザを止める（実行時に `d37pxi_24` に付く） | [CommandWatchdog.md](CommandWatchdog.md) |
| `RosConnectionWatchdog` | ROS-TCP-Endpoint との接続を見張り、つなぎ直す（実行時に `SimControl` に付く） | [RosConnectionWatchdog.md](RosConnectionWatchdog.md) |

### MachineSensors（`Scripts/Sensors/`）
| スクリプト | 役割 | 説明 |
| --- | --- | --- |
| `BladeStatePublisher` | 排土板の状態（力・刃先の位置・角度）の配信（`/d37pxi_24/blade_state`） | [BladeStatePublisher.md](BladeStatePublisher.md) |

### SimTruth（`Scripts/Truth/`）
| スクリプト | 役割 | 説明 |
| --- | --- | --- |
| `TerrainFieldPublisher` | 地形の高さの格子の真値の配信（`/sim/terrain_truth`） | [TerrainFieldPublisher.md](TerrainFieldPublisher.md) |
| `EarthmovingTruthPublisher` | 刃の前の土の状態の真値の配信（`/sim/earthmoving_truth`） | [EarthmovingTruthPublisher.md](EarthmovingTruthPublisher.md) |

### Overlay（`Scripts/Overlay/`）
| スクリプト | 役割 | 説明 |
| --- | --- | --- |
| `EpisodeStatusOverlay` | データ収集の実行状況の表示（Game ビューの右下） | [EpisodeStatusOverlay.md](EpisodeStatusOverlay.md) |
| `AutonomousControlOverlay` | 自動制御（推定）の状態と推定値 (c, φ) の表示（Game ビューの右上） | [AutonomousControlOverlay.md](AutonomousControlOverlay.md) |

### Diagnostics（`Scripts/Diagnostics/`、検証用）
| スクリプト | 役割 | 説明 |
| --- | --- | --- |
| `ShowShovelForces` | 排土板にかかる土の反力の表示 | [ShowShovelForces.md](ShowShovelForces.md) |
| `MassReport` | 機体の質量の確認 | [MassReport.md](MassReport.md) |
| `TrackWheelReport` | 履帯の車輪と接地長の確認 | [TrackWheelReport.md](TrackWheelReport.md) |
| `ReloadDiagnostics` | シーンの読み込み直しの耐久性（メモリ・オブジェクトの数）の記録 | [ReloadDiagnostics.md](ReloadDiagnostics.md) |
| `MaterialReadout` | AGX の材料・接触材料・土の設定を Console に出す | [MaterialReadout.md](MaterialReadout.md) |

### GameObject に付けない共通の処理（`Scripts/Common/`）
| スクリプト | 役割 | 説明 |
| --- | --- | --- |
| `SoilSimUtils` | データ収集用の共通処理 | [SoilSimUtils.md](SoilSimUtils.md) |
| `PileVolume` | 刃の前の山の範囲 V_pile の、静止土の質量の増分と流動土の質量 | [PileVolume.md](PileVolume.md) |
