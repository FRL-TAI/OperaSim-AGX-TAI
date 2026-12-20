# BladeStatePublisher：排土板まわりの状態の配信

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/ROS/BladeStatePublisher.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Terrain/SoilSimUtils.cs`、`Assets/Research/SoilAdaptiveControl/Scripts/Terrain/PileVolume.cs`（`pile_static_mass`・`pile_flow_mass`） |
| 取り付け先 | シーンの `DataCollection` オブジェクト |
| 配信するトピック | `/d37pxi_24/blade_state`・`/sim/earthmoving_truth`（どちらも `std_msgs/Float64MultiArray`、50 Hz） |


## 2. 目的
土質パラメータを推定するニューラルネットワークの学習データとして、ブルドーザの排土板が土から受ける力と、その時点の排土板の状態、刃の前の土の状態の真値（土工のマクロな量）を、ROS2 から取得できるようにする。地面の高さは、このスクリプトではなく `TerrainFieldPublisher` の `/sim/terrain_truth`（地形の高さの格子）で送る。

OperaSim-AGX の既存のトピックには排土板の反力が含まれておらず、油圧のトピック（`main_fluid_pressure`）も常に 0 であるため、AGX Dynamics の地形モジュールから直接値を取り出して配信する。


## 3. 実装の内容

### 仕組み
- AGX の1ステップの計算が終わった直後（`Simulation.Instance.StepCallbacks.PostStepForward`）に値を読み出し、`publishRate`（既定 50 Hz）の間隔で配信する。時間刻み（0.02 s）は浮動小数点の誤差でわずかに短くなることがあるため、半ステップ分の余裕を持たせて間隔を判定している（余裕がないと1ステップおきに飛ばされて 25 Hz になる）。
- 破棄されるとき（シーンの読み込み直し・Play の停止）は、`OnDestroy` で `Simulation.HasInstance` を確かめてから毎ステップの処理の登録を外す（`Simulation.Instance` と書くと、破棄済みの `Simulation` を作り直してしまうため）。
- 値を 2 つのトピックに分けて送る：排土板そのものの値（`blade_state`、24 個）と、刃の前の土の状態（`earthmoving_truth`、7 個）。2 つは同じステップで読み、同じ `sim_time` を入れて続けて送る。受信側（`bull_ope`）は `sim_time` で突き合わせて 1 行にする。
- 各トピックの値を 1 つの `Float64MultiArray` にまとめ、**各値の名前を `layout.dim[0].label` にカンマ区切りで入れる**。受信側は名前で値を取り出せるので、項目を追加しても受信側の修正は不要。
- 排土板の反力は、AGXUnity の `DeformableTerrain.ShowForces()` と同じ API で取得する。**4つの力はすべて「排土板が土から受ける力」の向きにそろえ、符号を反転しない。** AGXUnity の `ShowForces()` は Separation・Deformation・Contact の3つだけを反転して表示しているが、そのまま使うと Penetration と向きが逆になるため（関門1で、履帯の駆動力との相関から確認して修正）。

### 座標系
| 対象 | 座標系 |
| --- | --- |
| 力・トルク | 車体（`referenceFrame` = `base_link`）に固定した座標。ROS の慣例（FLU）に合わせ、**x：前方、y：左方、z：上方** |
| 位置 | ワールド座標を ROS の並びにしたもの（x = Unity の z、y = −Unity の x、z = Unity の y）。高さ（z）は Unity のワールド y と同じ値 |

### 配信する値
**`/d37pxi_24/blade_state`（24 個）**

| 名前 | 単位 | 内容 |
| --- | --- | --- |
| `sim_time` | s | シミュレーション時刻（Unity の `Time.fixedTimeAsDouble`） |
| `F_total_x/y/z` | N | 下の4つの力の合計（排土板が土から受ける力の合力）。土を押して前進中は `F_total_x` が負 |
| `F_pen_x/y/z` | N | 貫入抵抗。刃先が削られていない地面に食い込むときの抵抗 |
| `F_sep_x/y/z` | N | 分離抵抗。前方へ切削・押土するとき、排土板の前の土塊から受ける力。前進時に支配的 |
| `F_def_x/y/z` | N | 変形抵抗。後退や横方向など、切削方向以外に土を押しのけるときの力（このシーンでは常に 0。下の「注意点」を参照） |
| `F_con_x/y/z` | N | 通常の接触力。掘削モードが働いていないときに、排土板の面が地面に触れる力（このシーンでは常に 0。下の「注意点」を参照） |
| `T_pen_x/y/z` | N·m | 貫入抵抗のトルク（参考値。座標変換を力と同じ方法で行っている） |
| `edge_x/y/z` | m | 刃先（Cutting Edge）の中点の位置。`edge_z` が刃先の高さ |
| `blade_width` | m | 刃先の両端の距離（排土板の幅） |
| `blade_alpha_deg` | deg | 排土板の角度 α。刃先から上端（Top Edge）へのベクトルが、水平（車体の後ろ向き）となす角。90° で垂直 |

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

**消した値（2026-12-21、T83b8）**：`/sim/debug/soil_truth` で送っていた周りの土の値（地面の高さ `ground_below`・`ground_behind`・`ground_ahead`、前方の断面 `ground_profile_*`・`ground_terrain_*`・`ground_vis_*`・`ground_ptop_*`、締固め `state_compaction_*`・`state_cut_compaction_*`、山の体積 `pile_volume*`・`vis_net_*`・`bal_vol_*`、地形全体の動く土 `dyn_*` など）は、計算ごと消した。切削深さの基準と地形 3 成分は、WS-Bulldozer の `bull_ope` が `/sim/terrain_truth` から求める。

### オプション機能（Scripting Define Symbols）
Player Settings の Scripting Define Symbols に `AGX_GRID_CONTROL` を定義したときだけ、`pile_static_mass`（ボクセルの静止土の質量を読む `Terrain.getTerrainGridControl()`・`TerrainGridControl.getMass()`・`findSurfaceIndex()`）が計算される。定義していない場合は NaN。このプロジェクトでは定義済み（`SimEpisodeManager` の地形の加工も同じシンボルを使う）。


## 4. 使い方

### 設定
`DataCollection` オブジェクトに追加し、Inspector で次を設定する。

| 欄 | 設定 | 既定値 |
| --- | --- | --- |
| Terrain | シーンの `Terrain` | — |
| Shovel | `d37pxi_24` > `base_link` > `body_link` > `blade_arm_link` > `blade_link` | — |
| Reference Frame | `d37pxi_24` > `base_link` | — |
| Pile Front Length | V_pile の範囲の前の端（刃先から）[m] | 2.0 |
| Pile Half Width | V_pile の範囲の横の幅（排土板の中心から）[m] | 1.48 |
| Timing Log Interval | この回数の配信ごとに、配信全体の処理時間を Console に出す（0 で出さない） | 500 |
| Topic Name | 排土板の値を配信するトピック | `/d37pxi_24/blade_state` |
| Earth Topic Name | 刃の前の土の状態を配信するトピック | `/sim/earthmoving_truth` |
| Publish Rate | 配信の頻度 [Hz] | 50 |

### 確認
Play 中に次を実行する。

```
ros2 topic echo /d37pxi_24/blade_state --once
ros2 topic echo /sim/earthmoving_truth --once
ros2 topic hz /d37pxi_24/blade_state
```

`layout.dim[0].label` に値の名前の一覧が、`data` に同じ数の値が入っていれば正常。

### 受信側での取り出し方（Python）
```python
def on_blade_state(msg):
    names = msg.layout.dim[0].label.split(",")
    values = dict(zip(names, msg.data))
    fx = values["F_total_x"]
```

データ収集パッケージ `bull_ope` の `sim_interface.py` がこの方法で受信し、2 つのトピックを `sim_time` で突き合わせている（片方しか届かなかった `sim_time` は捨てる）。


## 5. 注意点

- 刃先の位置は AGXUnity の `DeformableTerrainShovel` の `CuttingEdge` / `TopEdge` から取得している（`SoilSimUtils.cs`）。値が排土板の実際の形と合っているかは、データの点検で確認する。
- 排土板の前でこぼれた土の粒子は、既定では排土板に力を返さない（AGX マニュアル 23.19）。そのため、反力に粒子からの力は含まれない。
- （2.37 の記録について。今は AGX 2.42.2.1）AGX Dynamics 2.37.3.0 には、締固めの程度に応じたダイレイタンシー角の計算に不具合がある可能性がある（2.38.0.0 で修正、AGX の変更履歴 `61b41b0f3a`）。削る・押すうちに締固めの程度が変わるので、反力に影響している可能性がある
- **`F_def_*` と `F_con_*` は常に 0：** 直進・旋回・後退のどの動きでも 0 だった。排土板を地面に 2 cm 当てて 5 m 以上後退しても、通った跡の地面は削られず、力の大きさの中央値は 0 N（接触点の表示でも、排土板にはまれにしか接触点が出ない）。前に削る動き（掘削のモデル）以外では、排土板が地形に入っても土はほとんど動かず、力もほとんど生じない。前に削る動きの力は `F_pen` と `F_sep` で表される。排土板の `DeformableTerrainShovel` の Settings は None（AGX の既定値）で、排土板と地形の衝突は Collision Groups で切られていない（`bull_ope` の関門3）
- `ShowShovelForces` のウィンドウとは、Separation・Deformer・Contact の符号が逆になる（上記）。比べるときは大きさで比べる。
- `pile_static_mass` の基準（柱ごとの静止土の質量の初期値）は、シーンを読み込み直した最初のステップに地形全体（257 × 257 柱）で読む。この 1 回は約 15 ms かかる。ふだんの 1 回の処理は、配信全体で平均 約 0.2 ms（T83b8）。
- このスクリプトの配信はシーンの読み込み直しのたびに作り直される。読み込み直しの直後、AGX の初期化が終わるまでの短い間は配信されない（`bull_ope` は新しいシーンのトピックがそろうまで待つ）。
