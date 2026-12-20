# BladeStatePublisher：排土板の状態の配信

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Sensors/BladeStatePublisher.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Common/SoilSimUtils.cs` |
| 取り付け先 | シーンの `MachineSensors` オブジェクト |
| 配信するトピック | `/d37pxi_24/blade_state`（`std_msgs/Float64MultiArray`、50 Hz） |


## 2. 目的
土質パラメータを推定するニューラルネットワークの学習データとして、ブルドーザの排土板が土から受ける力と、その時点の排土板の状態を、ROS2 から取得できるようにする。刃の前の土の状態の真値は [EarthmovingTruthPublisher](EarthmovingTruthPublisher.md)（`/sim/earthmoving_truth`）、地面の高さは `TerrainFieldPublisher`（`/sim/terrain_truth`）が送る（どちらも `SimTruth` オブジェクト）。

OperaSim-AGX の既存のトピックには排土板の反力が含まれておらず、油圧のトピック（`main_fluid_pressure`）も常に 0 であるため、AGX Dynamics の地形モジュールから直接値を取り出して配信する。


## 3. 実装の内容

### 仕組み
- AGX の1ステップの計算が終わった直後（`Simulation.Instance.StepCallbacks.PostStepForward`）に値を読み出し、`publishRate`（既定 50 Hz）の間隔で配信する。時間刻み（0.02 s）は浮動小数点の誤差でわずかに短くなることがあるため、半ステップ分の余裕を持たせて間隔を判定している（余裕がないと1ステップおきに飛ばされて 25 Hz になる）。
- 破棄されるとき（シーンの読み込み直し・Play の停止）は、`OnDestroy` で `Simulation.HasInstance` を確かめてから毎ステップの処理の登録を外す（`Simulation.Instance` と書くと、破棄済みの `Simulation` を作り直してしまうため）。
- `/sim/earthmoving_truth` は、2026-12-21 に [EarthmovingTruthPublisher](EarthmovingTruthPublisher.md) に分けた。どちらも `PostStepForward` で `Time.fixedTimeAsDouble` を `sim_time` に入れ、同じ周期の判定で送るので、同じ `publishRate` なら同じ `sim_time` になる。受信側（`bull_ope`）は `sim_time` で突き合わせて 1 行にする。
- 値を 1 つの `Float64MultiArray` にまとめ、**各値の名前を `layout.dim[0].label` にカンマ区切りで入れる**。受信側は名前で値を取り出せるので、項目を追加しても受信側の修正は不要。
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

**消した値（2026-12-21、T83b8）**：`/sim/debug/soil_truth` で送っていた周りの土の値（地面の高さ `ground_below`・`ground_behind`・`ground_ahead`、前方の断面 `ground_profile_*`・`ground_terrain_*`・`ground_vis_*`・`ground_ptop_*`、締固め `state_compaction_*`・`state_cut_compaction_*`、山の体積 `pile_volume*`・`vis_net_*`・`bal_vol_*`、地形全体の動く土 `dyn_*` など）は、計算ごと消した。切削深さの基準と地形 3 成分は、WS-Bulldozer の `bull_ope` が `/sim/terrain_truth` から求める。

## 4. 使い方

### 設定
`MachineSensors` オブジェクトに追加し、Inspector で次を設定する。

| 欄 | 設定 | 既定値 |
| --- | --- | --- |
| Shovel | `d37pxi_24` > `base_link` > `body_link` > `blade_arm_link` > `blade_link` | — |
| Reference Frame | `d37pxi_24` > `base_link` | — |
| Timing Log Interval | この回数の配信ごとに、配信全体の処理時間を Console に出す（0 で出さない） | 500 |
| Topic Name | 排土板の値を配信するトピック | `/d37pxi_24/blade_state` |
| Publish Rate | 配信の頻度 [Hz]。`EarthmovingTruthPublisher` と同じ値にする | 50 |

### 確認
Play 中に次を実行する。

```
ros2 topic echo /d37pxi_24/blade_state --once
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

データ収集パッケージ `bull_ope` の `sim_interface.py` がこの方法で受信し、`/sim/earthmoving_truth` と `sim_time` で突き合わせている（片方しか届かなかった `sim_time` は捨てる）。


## 5. 注意点

- 刃先の位置は AGXUnity の `DeformableTerrainShovel` の `CuttingEdge` / `TopEdge` から取得している（`SoilSimUtils.cs`）。値が排土板の実際の形と合っているかは、データの点検で確認する。
- 排土板の前でこぼれた土の粒子は、既定では排土板に力を返さない（AGX マニュアル 23.19）。そのため、反力に粒子からの力は含まれない。
- （2.37 の記録について。今は AGX 2.42.2.1）AGX Dynamics 2.37.3.0 には、締固めの程度に応じたダイレイタンシー角の計算に不具合がある可能性がある（2.38.0.0 で修正、AGX の変更履歴 `61b41b0f3a`）。削る・押すうちに締固めの程度が変わるので、反力に影響している可能性がある
- **`F_def_*` と `F_con_*` は常に 0：** 直進・旋回・後退のどの動きでも 0 だった。排土板を地面に 2 cm 当てて 5 m 以上後退しても、通った跡の地面は削られず、力の大きさの中央値は 0 N（接触点の表示でも、排土板にはまれにしか接触点が出ない）。前に削る動き（掘削のモデル）以外では、排土板が地形に入っても土はほとんど動かず、力もほとんど生じない。前に削る動きの力は `F_pen` と `F_sep` で表される。排土板の `DeformableTerrainShovel` の Settings は None（AGX の既定値）で、排土板と地形の衝突は Collision Groups で切られていない（`bull_ope` の関門3）
- `ShowShovelForces` のウィンドウとは、Separation・Deformer・Contact の符号が逆になる（上記）。比べるときは大きさで比べる。
- このスクリプトの配信はシーンの読み込み直しのたびに作り直される。読み込み直しの直後、AGX の初期化が終わるまでの短い間は配信されない（`bull_ope` は新しいシーンのトピックがそろうまで待つ）。
