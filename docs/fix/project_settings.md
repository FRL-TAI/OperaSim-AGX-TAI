# プロジェクトの設定・本家のシーンの変更

## 1. `AGX_GRID_CONTROL` を定義する（`630c86b3`）
- ファイル：`ProjectSettings/ProjectSettings.asset`
- 変更：Player Settings の Scripting Define Symbols（Standalone）を `ROS2` → `ROS2;AGX_GRID_CONTROL` にする。
- 理由：AGX の地形のグリッド（締固めの程度）を読み書きする研究用のコードを有効にするため。
  - `BladeStatePublisher` の `pile_static_mass`（ボクセルの静止土の質量。前は `state_compaction_*`・`state_cut_compaction_*` も）
  - `SimEpisodeManager` の地形の加工（`terrain_ops`）
  - （前は `CompactionProbe` も。2026-12-21 に消した）
- 定義しないと、これらの値は NaN（または加工が失敗）になる。

## 2. ROS の接続先を `localhost` にする（`cbe62157`）
- ファイル：`Assets/Resources/ROSConnectionPrefab.prefab`
- 変更：`m_RosIPAddress` を `192.168.0.3` → `localhost`（ポート 10000 はそのまま）。
- 理由：ROS 2 を同じ PC の WSL の Docker コンテナで動かし、ポート 10000 を転送して接続するため。

## 3. `MainScene` をブルドーザだけにし、研究用のコンポーネントを付ける（`cbe62157`・`ee1c6875`）
- ファイル：`Assets/Scenes/MainScene.unity`
- 変更：
  - ブルドーザ `d37pxi_24` 以外の建機（`zx200`・`zx120`・`ic120`・`mst110cr`）を無効にした。
  - `BladeStatePublisher`・`SimEpisodeManager`・`EpisodeStatusOverlay` を付けた（データ収集を作り始めたときのもの）。
- データ収集には `MainScene` ではなく [DataCollectionScene](../feature/DataCollectionScene.md) を使う。

## 4. VS Code の既定のソリューション名（`cbe62157`）
- ファイル：`.vscode/settings.json`
- 変更：`dotnet.defaultSolution` を `OperaSim-AGX.sln` → `OperaSim-AGX-TAI.sln`（リポジトリ名に合わせた）。
