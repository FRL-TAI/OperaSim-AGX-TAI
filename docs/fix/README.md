# OperaSim-AGX 本体への変更

研究のために、`Assets/Research/` の外（OperaSim-AGX 本体のファイル・設定・シーンのモデル）を変えたものの一覧。
本家（[pwri-opera/OperaSim-AGX](https://github.com/pwri-opera/OperaSim-AGX)）の `1b401d7c`（Merge pull request #85）から分かれた後の変更を、`git diff 1b401d7c HEAD` で洗い出した（`agx-2.42` ブランチ、2026-12-20 時点）。

`DataCollectionScene` は `Assets/Research/` の中にあるが、その中のブルドーザ `d37pxi_24` は本家のモデルを写したものなので、モデルの変更はここに含める。

## 一覧
| 分類 | 変更 | 対象 | 詳細 |
| --- | --- | --- | --- |
| AGX の版 | AGXUnity 5.6.1（AGX Dynamics 2.42.2.1）に載せ替え、移行のパッチと保存 | `Assets/AGXUnity/`、両シーン、プレハブ、`Packages/` | [agx_2.42.md](agx_2.42.md) §1〜3 |
| AGX の版 | 5.6.1 でのコンパイルエラーを直す | `ExcavationArea.cs`・`TerrainNoMergeZone.cs`・`DumpDoorLock.cs`（と研究用の `ShowShovelForces.cs`） | [agx_2.42.md](agx_2.42.md) §4 |
| AGX の版 | シーンに残っていた無効の `AGXUnity.RuntimeObjects` を消す（履帯の板が描かれない） | 両シーン | [agx_2.42.md](agx_2.42.md) §5 |
| AGX の版 | 排土板の左右の `BallJoint` を作り直す（関節が加わっていなかった） | `DataCollectionScene` の `d37pxi_24` | [agx_2.42.md](agx_2.42.md) §6 |
| AGX の版 | `SoilParticleGrowthRate` 0.125 をアセットに明記 | `TerrainProperties.asset` | [agx_2.42.md](agx_2.42.md) §7 |
| シーンの読み込み直し | `ImuSensor` の破棄時に `Simulation` を作り直さない | `Assets/3rdParty/AWSIM-IMU/ImuSensor.cs` | [scene_reload.md](scene_reload.md) §1 |
| シーンの読み込み直し | `RealTimeTracker` が読み込み直しの直後に「時間が減った」と報告しない | `Assets/Scripts/ROS/RealTimeTracker.cs` | [scene_reload.md](scene_reload.md) §2 |
| ブルドーザのモデル | 走行を `cmd_vel` で指令する（`Twist Command`） | `DataCollectionScene` の `d37pxi_24` | [bulldozer_model.md](bulldozer_model.md) §1 |
| ブルドーザのモデル | Shovel の刃先の線・上端の線を排土板の当たり判定の箱に合わせる | 同上 | [bulldozer_model.md](bulldozer_model.md) §2 |
| ブルドーザのモデル | 履帯を実機（D37PXi-24）の諸元に合わせる・関節の剛性 | 同上、`BulldozerTrackProps.asset` | [bulldozer_model.md](bulldozer_model.md) §3 |
| プロジェクトの設定 | `AGX_GRID_CONTROL` を定義する | `ProjectSettings.asset` | [project_settings.md](project_settings.md) §1 |
| プロジェクトの設定 | ROS の接続先を `localhost` にする | `ROSConnectionPrefab.prefab` | [project_settings.md](project_settings.md) §2 |
| プロジェクトの設定 | `MainScene` をブルドーザだけにし、研究用のコンポーネントを付ける | `MainScene.unity` | [project_settings.md](project_settings.md) §3 |
| プロジェクトの設定 | VS Code の既定のソリューション名 | `.vscode/settings.json` | [project_settings.md](project_settings.md) §4 |

本家のスクリプトを変えたもの（`ImuSensor.cs`・`RealTimeTracker.cs`・`ExcavationArea.cs`・`TerrainNoMergeZone.cs`・`DumpDoorLock.cs`）は、変えた箇所にコメントで理由を書いている。
