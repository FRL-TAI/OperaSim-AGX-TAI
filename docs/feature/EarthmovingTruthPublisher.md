# EarthmovingTruthPublisher：刃の前の土の状態の真値の配信

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Truth/EarthmovingTruthPublisher.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Common/SoilSimUtils.cs`、`Assets/Research/SoilAdaptiveControl/Scripts/Common/PileVolume.cs`（`pile_static_mass`・`pile_flow_mass`。[PileVolume](PileVolume.md)） |
| 取り付け先 | シーンの `SimTruth` オブジェクト |
| 配信するトピック | `/sim/earthmoving_truth`（`std_msgs/Float64MultiArray`、50 Hz） |


## 2. 目的
推定器に効きそうな土工のマクロな量（刃の前の土の質量など）の真値を、ROS2 から取得できるようにする。シミュレーションでしか取れない値で、正解ラベル・検証にだけ使い、制御・推定の入力には使わない。

2026-12-21 に [BladeStatePublisher](BladeStatePublisher.md) から分けた（計算は変えていない）。GameObject を用途で分けたため（[リポジトリの README](../../README.md) の「自作の GameObject の扱い方」）。


## 3. 実装の内容

### 仕組み
- `BladeStatePublisher` と同じく、AGX の 1 ステップの計算が終わった直後（`PostStepForward`）に値を読み、`Time.fixedTimeAsDouble` を `sim_time` に入れ、同じ周期の判定（半ステップ分の余裕）で送る。**`publishRate` を `BladeStatePublisher` と同じにしておけば、同じステップ・同じ `sim_time` で送られる。** 受信側（`bull_ope`）はこの `sim_time` で `blade_state` と突き合わせる（片方しか届かなかった `sim_time` は捨てる）。
- 値の名前を `layout.dim[0].label` にカンマ区切りで入れる。

### 配信する値
**`/sim/earthmoving_truth`（7 個）**

| 名前 | 単位 | 内容 | 求め方 |
| --- | --- | --- | --- |
| `sim_time` | s | `blade_state` と同じ値 | — |
| `wedge_mass` | kg | 土塊（soil aggregate）の質量。破壊くさびと inner shape の中の土 | `Shovel.getSoilAggregateMass(PRIMARY)` |
| `front_flow_mass` | kg | 刃が押している流動土の質量（範囲は AGX の内部の定義。inner shape の外も含む） | `Shovel.getDynamicMass()` |
| `inner_fill_ratio` | − | inner shape が流動土で埋まった割合（0〜1） | `Shovel.getDeadLoadFraction()` |
| `pile_static_mass` | kg | V_pile の範囲（排土板の上端〜刃先の前 `pileFrontLength`、横 ±`pileHalfWidth`）で、読み込み直しの直後より増えた静止土の質量（柱ごとの増分の和） | `PileVolume`（`TerrainGridControl.getMass`。`AGX_GRID_CONTROL` が無効なら NaN） |
| `pile_flow_mass` | kg | 同じ範囲の流動土（粒子）の質量 | `PileVolume`（粒子の位置を最寄りのマスに割り当てる） |
| `cut_volume_step` | m³ | 直前のステップに静止土から流動土に変わった体積（地形全体。積んだ山・一度止まった土を削った分も入る） | `Terrain.getLastExcavatedVolume()` |

定義と例のメッセージは `docs/ros/custom_topics.md` の `/sim/earthmoving_truth` の節。

### オプション機能（Scripting Define Symbols）
Player Settings の Scripting Define Symbols に `AGX_GRID_CONTROL` を定義したときだけ、`pile_static_mass`（ボクセルの静止土の質量を読む `Terrain.getTerrainGridControl()`・`TerrainGridControl.getMass()`・`findSurfaceIndex()`）が計算される。定義していない場合は NaN。このプロジェクトでは定義済み（`SimEpisodeManager` の地形の加工も同じシンボルを使う）。


## 4. 使い方

### 設定
`SimTruth` オブジェクトに追加し、Inspector で次を設定する。

| 欄 | 設定 | 既定値 |
| --- | --- | --- |
| Terrain | シーンの `Terrain` | — |
| Shovel | `d37pxi_24` > `base_link` > `body_link` > `blade_arm_link` > `blade_link` | — |
| Reference Frame | `d37pxi_24` > `base_link`（前方の向きに使う） | — |
| Pile Front Length | V_pile の範囲の前の端（刃先から）[m] | 2.0 |
| Pile Half Width | V_pile の範囲の横の幅（排土板の中心から）[m] | 1.48 |
| Topic Name | 配信するトピック | `/sim/earthmoving_truth` |
| Publish Rate | 配信の頻度 [Hz]。`BladeStatePublisher` と同じ値にする | 50 |

### 確認
```
ros2 topic echo /sim/earthmoving_truth --once
```


## 5. 注意点
- `pile_static_mass` の基準（柱ごとの静止土の質量の初期値）は、シーンを読み込み直した最初のステップに地形全体（257 × 257 柱）で読む。この 1 回は約 15 ms かかる。ふだんの 1 回の処理は、配信全体で平均 約 0.2 ms（T83b8）。
