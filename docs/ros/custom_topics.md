# 自作のトピック

この研究で足したスクリプト（`Assets/Research/` 以下）が出す（受ける）トピック。`DataCollection`・`Experiments`・`AutonomousControlOverlay` の GameObject に付いている。

座標系・時刻、表の列の意味（「実機で取得可能か」の書き方）は [README.md](README.md) を参照。

## 1. publish：`/d37pxi_24/blade_state`

1 つの `Float64MultiArray` に 95 個の値を入れ、値の名前を `layout.dim[0].label` にカンマ区切りで入れる（受信側は名前で取り出す）。AGX の 1 ステップの計算が終わった直後（`PostStepForward`）に読む。データ型はすべて `float64`（`data` の要素）。締固めの値（`state_*`）は Scripting Define Symbols の `AGX_GRID_CONTROL` が有効なときだけ値が入る（このプロジェクトでは有効）。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `sim_time` | float64 | s | その値を読んだ時点のシミュレーション時刻 | `Time.fixedTimeAsDouble` | 実機の時刻（ROS の時刻・GNSS の時刻）で代える | `/d37pxi_24/blade_state` |
| `F_total_x` | float64 | N | 排土板が土から受ける力の合計（下の 4 つの和）の、前後（前が正）の成分（`base_link` 基準） | `F_pen + F_sep + F_def + F_con`、`ToBaseFLU` で変換 | 直接は測れない。代わり：(1) リフト・チルトシリンダの両室に圧力センサを付け、圧力 × 受圧面積でシリンダの力を求め、排土板のリンク（ストロークセンサで姿勢が分かる）の釣り合いから刃にかかる力を逆算する【推】。(2) 前後の成分は、走行の駆動力（HST の回路圧 × モータの押しのけ容積、または駆動軸のトルク計）から走行抵抗を引いて求める【推】。(3) 排土板の支持ピンをロードセル入りのピンに替える（研究用の改造）【推】。圧力センサ・トルク計は iMC の公表された装備にない | `/d37pxi_24/blade_state` |
| `F_total_y` | float64 | N | 排土板が土から受ける力の合計（下の 4 つの和）の、左右（左が正）の成分（`base_link` 基準） | `F_pen + F_sep + F_def + F_con`、`ToBaseFLU` で変換 | 直接は測れない。代わり：(1) リフト・チルトシリンダの両室に圧力センサを付け、圧力 × 受圧面積でシリンダの力を求め、排土板のリンク（ストロークセンサで姿勢が分かる）の釣り合いから刃にかかる力を逆算する【推】。(2) 前後の成分は、走行の駆動力（HST の回路圧 × モータの押しのけ容積、または駆動軸のトルク計）から走行抵抗を引いて求める【推】。(3) 排土板の支持ピンをロードセル入りのピンに替える（研究用の改造）【推】。圧力センサ・トルク計は iMC の公表された装備にない。横の成分はさらに分けにくい | `/d37pxi_24/blade_state` |
| `F_total_z` | float64 | N | 排土板が土から受ける力の合計（下の 4 つの和）の、上下（上が正）の成分（`base_link` 基準） | `F_pen + F_sep + F_def + F_con`、`ToBaseFLU` で変換 | 直接は測れない。代わり：(1) リフト・チルトシリンダの両室に圧力センサを付け、圧力 × 受圧面積でシリンダの力を求め、排土板のリンク（ストロークセンサで姿勢が分かる）の釣り合いから刃にかかる力を逆算する【推】。(2) 前後の成分は、走行の駆動力（HST の回路圧 × モータの押しのけ容積、または駆動軸のトルク計）から走行抵抗を引いて求める【推】。(3) 排土板の支持ピンをロードセル入りのピンに替える（研究用の改造）【推】。圧力センサ・トルク計は iMC の公表された装備にない | `/d37pxi_24/blade_state` |
| `F_pen_x` | float64 | N | 貫入抵抗。刃先（と歯）が削られていない地面に食い込むときの抵抗の、前後（前が正）の成分（`base_link` 基準） | `Shovel.getPenetrationForce`（AGX 2.42 の Shovel の API）、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_pen_y` | float64 | N | 貫入抵抗。刃先（と歯）が削られていない地面に食い込むときの抵抗の、左右（左が正）の成分（`base_link` 基準） | `Shovel.getPenetrationForce`（AGX 2.42 の Shovel の API）、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_pen_z` | float64 | N | 貫入抵抗。刃先（と歯）が削られていない地面に食い込むときの抵抗の、上下（上が正）の成分（`base_link` 基準） | `Shovel.getPenetrationForce`（AGX 2.42 の Shovel の API）、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_sep_x` | float64 | N | 分離の成分。刃の前の土塊（くさび）を押し分けて削るときの力。前進中に支配的の、前後（前が正）の成分（`base_link` 基準） | `Shovel.getSeparationContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_sep_y` | float64 | N | 分離の成分。刃の前の土塊（くさび）を押し分けて削るときの力。前進中に支配的の、左右（左が正）の成分（`base_link` 基準） | `Shovel.getSeparationContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_sep_z` | float64 | N | 分離の成分。刃の前の土塊（くさび）を押し分けて削るときの力。前進中に支配的の、上下（上が正）の成分（`base_link` 基準） | `Shovel.getSeparationContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_def_x` | float64 | N | 変形の成分。後退・横など、削る向き以外に土を押しのけるときの力（このシーンでは常に 0）の、前後（前が正）の成分（`base_link` 基準） | `Shovel.getDeformationContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_def_y` | float64 | N | 変形の成分。後退・横など、削る向き以外に土を押しのけるときの力（このシーンでは常に 0）の、左右（左が正）の成分（`base_link` 基準） | `Shovel.getDeformationContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_def_z` | float64 | N | 変形の成分。後退・横など、削る向き以外に土を押しのけるときの力（このシーンでは常に 0）の、上下（上が正）の成分（`base_link` 基準） | `Shovel.getDeformationContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_con_x` | float64 | N | 掘削のモデルが働いていないときの、排土板と地形の普通の接触の力（このシーンでは常に 0）の、前後（前が正）の成分（`base_link` 基準） | `Shovel.getContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_con_y` | float64 | N | 掘削のモデルが働いていないときの、排土板と地形の普通の接触の力（このシーンでは常に 0）の、左右（左が正）の成分（`base_link` 基準） | `Shovel.getContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `F_con_z` | float64 | N | 掘削のモデルが働いていないときの、排土板と地形の普通の接触の力（このシーンでは常に 0）の、上下（上が正）の成分（`base_link` 基準） | `Shovel.getContactForce`、`ToBaseFLU` で変換 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `T_pen_x` | float64 | N·m | 貫入抵抗のトルクの前後（前が正）軸まわりの成分（参考値。力と同じ回転だけをかけている） | `Shovel.getPenetrationForce` の第 2 引数 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `T_pen_y` | float64 | N·m | 貫入抵抗のトルクの左右（左が正）軸まわりの成分（参考値。力と同じ回転だけをかけている） | `Shovel.getPenetrationForce` の第 2 引数 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `T_pen_z` | float64 | N·m | 貫入抵抗のトルクの上下（上が正）軸まわりの成分（参考値。力と同じ回転だけをかけている） | `Shovel.getPenetrationForce` の第 2 引数 | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） | `/d37pxi_24/blade_state` |
| `edge_x` | float64 | m | 刃先の中点の位置の前後の座標（ワールド。Unity の z） | `DeformableTerrainShovel.CuttingEdge` の両端の中点（`SoilSimUtils.CuttingEdge`） | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること | `/d37pxi_24/blade_state` |
| `edge_y` | float64 | m | 刃先の中点の左右の座標（ワールド。−Unity の x） | 同上 | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること | `/d37pxi_24/blade_state` |
| `edge_z` | float64 | m | 刃先の中点の高さ（ワールド）。切削の深さ `depth = ground_h0 − edge_z` の元 | 同上 | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること | `/d37pxi_24/blade_state` |
| `blade_width` | float64 | m | 刃先の線の両端の距離（排土板の幅。3.20 m） | `CuttingEdge` の両端の距離 | 諸元の固定値（カタログの排土板の幅） | `/d37pxi_24/blade_state` |
| `blade_alpha_deg` | float64 | deg | 排土板の角度 α：刃先から上端の線の中点へのベクトルが、水平（車体の後ろ向き）となす角。90° で垂直 | `CuttingEdge`・`TopEdge` と `base_link` の向き | リフト（とチルト）のストロークと IMU+ のピッチから、リンクの寸法を使って計算する（iMC の標準装備の組み合わせ）【推】 | `/d37pxi_24/blade_state` |
| `ground_below` | float64 | m | 刃先の真下の地表の高さ（削っている間は、まだ削られていない土と刃の前の山の高さで、のこぎり波になる） | Unity の `Terrain.SampleHeight`（`TerrainData`。粒子を含まず、1 ステップ遅れる） | 刃の真下は LiDAR から見えない。履帯で踏んだ面の記録（GNSS の軌跡）から作業前の地表を推定する方法はある【推】 | `/d37pxi_24/blade_state` |
| `ground_behind` | float64 | m | 刃先の 0.3 m 後ろの地表の高さ（削った後の地面） | 同上 | 排土板の後ろは機体の下で、LiDAR から見えにくい。後ろ向きの LiDAR、または後で履帯が踏んだ高さ（GNSS＋IMU）で代える【推】 | `/d37pxi_24/blade_state` |
| `ground_ahead` | float64 | m | 刃先の 0.5 m 前の地表の高さ | 同上 | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】。ただしこの値は粒子を含まない地形の高さ | `/d37pxi_24/blade_state` |
| `ground_profile_025cm` | float64 | m | 刃先から前に 0.25 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_050cm` | float64 | m | 刃先から前に 0.50 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_075cm` | float64 | m | 刃先から前に 0.75 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_100cm` | float64 | m | 刃先から前に 1.00 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_125cm` | float64 | m | 刃先から前に 1.25 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_150cm` | float64 | m | 刃先から前に 1.50 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_175cm` | float64 | m | 刃先から前に 1.75 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_profile_200cm` | float64 | m | 刃先から前に 2.00 m の地表の高さ（地形の高さ場。粒子を含まない。これまでの記録との比較用） | Unity の `Terrain.SampleHeight`（1 ステップ遅れる） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `front_soil_mass` | float64 | kg | 刃の前で押しのけている土塊の質量（PRIMARY。削る向き） | `Shovel.getSoilAggregateMass(PRIMARY)` | 不可：AGX の土塊（モデルの内部の量）。代わりに刃の前の山の体積を LiDAR で測り、ρ/s を掛けて質量にする【推】 | `/d37pxi_24/blade_state` |
| `front_soil_mass_deform` | float64 | kg | 押しのけ・横への変形の土塊（DEFORM_BACK・RIGHT・LEFT）の質量の和 | `Shovel.getSoilAggregateMass(DEFORM_*)` の和 | 不可：AGX の土塊 | `/d37pxi_24/blade_state` |
| `front_dynamic_mass` | float64 | kg | 排土板の前の動く土（粒子と fluid mass）の質量 | `Shovel.getDynamicMass` | 不可：AGX の粒子。代わりは `front_soil_mass` と同じ | `/d37pxi_24/blade_state` |
| `front_inner_volume` | float64 | m³ | 排土板の inner shape の体積（排土板の形で決まる） | `Shovel.getInnerVolume` | 諸元（排土板の容量。カタログの値）で代える | `/d37pxi_24/blade_state` |
| `front_dead_load_fraction` | float64 | − | inner shape のうち動く土で埋まっている割合（0〜1） | `Shovel.getDeadLoadFraction` | 不可：AGX の内部の量。カメラ・LiDAR で排土板の前の土の高さを見て、容量に対する割合を出す方法はある【推】 | `/d37pxi_24/blade_state` |
| `excavated_volume_step` | float64 | m³ | 地形全体で、直前のステップに掘削された体積（再掘削も数える） | `Terrain.getLastExcavatedVolume` | 不可：AGX の内部の量。代わり：刃先の深さ × 幅 × 進んだ距離（GNSS）から削った体積を見積もる（`cut_volume` に当たる） | `/d37pxi_24/blade_state` |
| `pile_volume` | float64 | m³ | 刃の前の土の山の体積 V_pile ＝ 地形の分 ＋ 粒子の質量 ÷ (ρ/s)。範囲：後ろは排土板の上端、前は刃先の前 2.0 m、横は ±1.48 m | `PileVolume`（地形の高さ場 ＋ 範囲内の粒子） | 不可：粒子の質量を使う。見える表面からの体積は `pile_volume_vis`（LiDAR） | `/d37pxi_24/blade_state` |
| `pile_vol_terrain` | float64 | m³ | V_pile のうち地形の分 Σ max(h − h0, 0)·A（h0 は読み込み直しの直後の高さ） | `PileVolume.TerrainVol` | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `pile_vol_dynamic` | float64 | m³ | V_pile のうち粒子の分（粒子の質量 ÷ ρ/s） | `PileVolume.ParticleMass / BulkDensity` | 不可：AGX の粒子 | `/d37pxi_24/blade_state` |
| `pile_mass_particle` | float64 | kg | 範囲内の粒子の質量 | `PileVolume.ParticleMass` | 不可：AGX の粒子 | `/d37pxi_24/blade_state` |
| `pile_volume_front150` | float64 | m³ | V_pile と同じ計算で、前の範囲を 1.5 m にしたもの（感度用） | `PileVolume` | 不可：粒子の質量を使う | `/d37pxi_24/blade_state` |
| `pile_volume_front250` | float64 | m³ | 同じく前の範囲を 2.5 m にしたもの（感度用） | `PileVolume` | 不可：粒子の質量を使う | `/d37pxi_24/blade_state` |
| `pile_volume_wide` | float64 | m³ | 同じく横を 1 マス広げたもの（感度用） | `PileVolume` | 不可：粒子の質量を使う | `/d37pxi_24/blade_state` |
| `pile_volume_ridge` | float64 | m³ | 横の畝（範囲の外側 1 マス）の体積（感度用） | `PileVolume` | 不可：粒子の質量を使う | `/d37pxi_24/blade_state` |
| `pile_vol_terrain_setup` | float64 | m³ | 基本の範囲で Σ max(h − h_setup, 0)·A（h_setup は setup の地形の加工の後） | `PileVolume.TerrainVolSetup` | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `pile_back_offset` | float64 | m | 刃先から排土板の上端までの水平の距離（範囲の後ろの端） | `CuttingEdge`・`TopEdge` | ストロークセンサと IMU+ から計算できる（排土板の姿勢）【推】 | `/d37pxi_24/blade_state` |
| `pile_bulk_density` | float64 | kg/m³ | 換算に使った ρ/s（ほぐした土の密度） | AGX の地形材料の `density / swellFactor` | 実機では土質試験で求めた値を既知として与える（研究の前提：ρ・s は既知） | `/d37pxi_24/blade_state` |
| `dyn_mass_particle_near` | float64 | kg | 上端〜刃先の前 0.5 m・±1.48 m の粒子の質量（参考） | `PileVolume` | 不可：AGX の粒子 | `/d37pxi_24/blade_state` |
| `dyn_mass_particle_total` | float64 | kg | 地形全体の粒子の質量 | `PileVolume` | 不可：AGX の粒子 | `/d37pxi_24/blade_state` |
| `dyn_mass_fluid_total` | float64 | kg | 地形全体の fluid mass | `PileVolume` | 不可：AGX の内部の量 | `/d37pxi_24/blade_state` |
| `dyn_mass_total` | float64 | kg | 地形全体の動く土の質量（`calculateTotalDynamicMass`） | `PileVolume` | 不可：AGX の内部の量 | `/d37pxi_24/blade_state` |
| `dyn_num_particles` | float64 | 個 | 地形全体の粒子の数 | `PileVolume` | 不可：AGX の粒子 | `/d37pxi_24/blade_state` |
| `bal_vol_pos` | float64 | m³ | 収支の窓（刃先の後ろ 16 m〜前 3 m・±3 m）で、地形の高さが読み込み直しの直後より上がった分 Σ max(h − h0, 0)·A。0.5 s ごとに求め、間は前の値 | `PileVolume`（地形の高さ場） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `bal_vol_neg` | float64 | m³ | 収支の窓（刃先の後ろ 16 m〜前 3 m・±3 m）で、下がった分 Σ min(h − h0, 0)·A（負の値）。同上 | `PileVolume`（地形の高さ場） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `pile_volume_vis` | float64 | m³ | 粒子を含む高さ場から求めた刃の前の山の体積（V_pile と同じ範囲） | `PileVolume`（`Terrain.getSoilParticleBoundedHeightField`） | LiDAR・ステレオカメラで刃の前の表面を測り、作業前の地表（作業前の測量、または GNSS で記録した地表）との差を積分する。刃の前の山は排土板の上端より手前が排土板に隠れるので、上から見る LiDAR（キャブ上など）が要る。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `pile_volume_vis_wide` | float64 | m³ | 同じ計算を、刃先の後ろ 1 m〜前 3 m・±2 m で | 同上 | LiDAR・ステレオカメラで刃の前の表面を測り、作業前の地表（作業前の測量、または GNSS で記録した地表）との差を積分する。刃の前の山は排土板の上端より手前が排土板に隠れるので、上から見る LiDAR（キャブ上など）が要る。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `vis_net_pos` | float64 | m³ | 収支の窓（刃先の後ろ 16 m〜前 3 m・±3 m）で、粒子を含む高さが開始時より上がった分（正の値）。1 s ごと（raising の間と進行状況が変わった回は毎回）に求め、間は前の値 | `PileVolume`（粒子を含む高さ場） | 作業の前と後（または途中）の地表を LiDAR・ドローンの測量で測り、差をとる。履帯の下の沈下（`vis_net_neg` の一部）を見るには、機体が通った後の地表も測る【推】 | `/d37pxi_24/blade_state` |
| `vis_net_neg` | float64 | m³ | 同じ窓で、下がった分（正の値で表す。削った溝・履帯の下の沈下） | 同上 | 作業の前と後（または途中）の地表を LiDAR・ドローンの測量で測り、差をとる。履帯の下の沈下（`vis_net_neg` の一部）を見るには、機体が通った後の地表も測る【推】 | `/d37pxi_24/blade_state` |
| `vis_net` | float64 | m³ | `vis_net_pos − vis_net_neg`（体積の出入り。ΔV_net） | 同上 | 作業の前と後（または途中）の地表を LiDAR・ドローンの測量で測り、差をとる。履帯の下の沈下（`vis_net_neg` の一部）を見るには、機体が通った後の地表も測る【推】 | `/d37pxi_24/blade_state` |
| `ground_terrain_025cm` | float64 | m | 刃先から前に 0.25 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_050cm` | float64 | m | 刃先から前に 0.50 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_075cm` | float64 | m | 刃先から前に 0.75 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_100cm` | float64 | m | 刃先から前に 1.00 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_125cm` | float64 | m | 刃先から前に 1.25 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_150cm` | float64 | m | 刃先から前に 1.50 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_175cm` | float64 | m | 刃先から前に 1.75 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_terrain_200cm` | float64 | m | 刃先から前に 2.00 m の、AGX の地形の高さ場の高さ（粒子を含まない。遅れなし） | `Terrain.getHeight` の 4 頂点の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/d37pxi_24/blade_state` |
| `ground_vis_025cm` | float64 | m | 刃先から前に 0.25 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_050cm` | float64 | m | 刃先から前に 0.50 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_075cm` | float64 | m | 刃先から前に 0.75 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_100cm` | float64 | m | 刃先から前に 1.00 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_125cm` | float64 | m | 刃先から前に 1.25 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_150cm` | float64 | m | 刃先から前に 1.50 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_175cm` | float64 | m | 刃先から前に 1.75 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_vis_200cm` | float64 | m | 刃先から前に 2.00 m の、粒子を含む地表の高さ（見える表面） | `Terrain.getSoilParticleBoundedHeightField` の双一次補間と `ground_terrain_*` の大きいほう | LiDAR・ステレオカメラで前方の地表を測る（粒子を含む表面＝見える表面に当たる）。刃先の位置（GNSS＋IMU＋ストローク）と合わせて点を選ぶ。iMC の公表された装備にない【推】 | `/d37pxi_24/blade_state` |
| `ground_ptop_025cm` | float64 | m | 確かめ用：刃先から前に 0.25 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_050cm` | float64 | m | 確かめ用：刃先から前に 0.50 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_075cm` | float64 | m | 確かめ用：刃先から前に 0.75 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_100cm` | float64 | m | 確かめ用：刃先から前に 1.00 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_125cm` | float64 | m | 確かめ用：刃先から前に 1.25 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_150cm` | float64 | m | 確かめ用：刃先から前に 1.50 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_175cm` | float64 | m | 確かめ用：刃先から前に 1.75 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `ground_ptop_200cm` | float64 | m | 確かめ用：刃先から前に 2.00 m の点の最寄りの頂点の地形の高さと、その頂点に割り当てた粒子の上端（中心 ＋ 半径）の最大の大きいほう | `Terrain.getHeight` と粒子の位置・半径 | 確かめ用の値。実機で当たるのは `ground_vis_*`（LiDAR） | `/d37pxi_24/blade_state` |
| `state_compaction_mean` | float64 | − | 刃先の前 1 m・排土板の幅の範囲の、地表の締固めの程度の平均 | `TerrainGridControl.getSurfaceCompaction`（`AGX_GRID_CONTROL`） | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/d37pxi_24/blade_state` |
| `state_compaction_std` | float64 | − | 同じ範囲の締固めの程度の標準偏差 | 同上 | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/d37pxi_24/blade_state` |
| `state_compaction_n` | float64 | 個 | 平均に使った地形のマスの数（無効なら 0） | 同上 | 実機には当たる量がない（シミュレーションの集計の補助） | `/d37pxi_24/blade_state` |
| `state_cut_compaction_mean` | float64 | − | 刃先の前 0〜0.5 m・排土板の幅で、刃先の高さに当たるボクセル（削っている層）の締固めの程度の平均 | `TerrainGridControl.findSurfaceIndex`・`getGridElementPositionWorld`・`getCompaction`（リフレクションで呼ぶ） | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/d37pxi_24/blade_state` |
| `state_cut_compaction_min` | float64 | − | 同じく最小 | 同上 | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/d37pxi_24/blade_state` |
| `state_cut_compaction_max` | float64 | − | 同じく最大 | 同上 | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/d37pxi_24/blade_state` |
| `state_cut_compaction_n` | float64 | 個 | 読んだマスの数（削っていない行は 0 で、上の 3 つは NaN） | 同上 | 実機には当たる量がない（シミュレーションの集計の補助） | `/d37pxi_24/blade_state` |

## 2. publish：シミュレーションの管理（`/sim/*`）

どれも**シミュレーション専用**。実機の列には、実機で代わりになる計測があるものだけ書く。

### 2.1 `/sim/episode_status`（`std_msgs/String`、JSON）

`SimEpisodeManager` の状態。5 Hz（Unity の時刻）と、指令を処理した直後に送る。土質の値は**AGX 本体から読み戻した値**で、学習データのラベルになる。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `boot_id` | int | − | シーンが立ち上がるたびに変わる番号（ROS 側は、これが変わったことで読み込み直しの完了を知る） | `Start()` で乱数 | シミュレーション専用 | `/sim/episode_status` |
| `request_id` | int | − | 直近に処理した setup の番号（立ち上がり直後は −1。失敗した setup も番号を返す） | 受けた setup の `request_id` | シミュレーション専用 | `/sim/episode_status` |
| `episode_name` | string | − | エピソードの名前 | setup の値 | シミュレーション専用 | `/sim/episode_status` |
| `episode_index` | int | − | エピソードの番号（0 始まり） | setup の値 | シミュレーション専用 | `/sim/episode_status` |
| `total_episodes` | int | − | エピソードの総数 | setup の値 | シミュレーション専用 | `/sim/episode_status` |
| `phase` | string | − | 進行状況（`idle`・`reloading`・`setup`・`lowering`・`running`・`raising`・`done` など）。`HeightGridProbe`・`CompactionProbe` が記録の開始と終了に使う | phase・setup の指令 | シミュレーション専用（実機では制御の状態の表示に当たる） | `/sim/episode_status` |
| `record_compaction` | bool | − | 直近の setup の `record_compaction` | setup の値 | シミュレーション専用 | `/sim/episode_status` |
| `cohesion` | float64 | Pa | 粘着力 c | `getBulkProperties().getCohesion()` | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる | `/sim/episode_status` |
| `friction_angle_deg` | float64 | deg | 内部摩擦角 φ | `getFrictionAngle()`（rad を deg に） | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる | `/sim/episode_status` |
| `density` | float64 | kg/m³ | 密度 ρ（地山のその場の密度） | `getDensity()` | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる | `/sim/episode_status` |
| `swell_factor` | float64 | − | 膨張率 s | `getSwellFactor()` | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる | `/sim/episode_status` |
| `youngs_modulus` | float64 | Pa | ヤング率 | `getYoungsModulus()` | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる | `/sim/episode_status` |
| `hardening_ke` | float64 | − | 硬化の係数 KE（締固めのしやすさ） | `getCompactionProperties().getHardeningConstantKE()` | シミュレーション専用（AGX の締固めのモデルの係数） | `/sim/episode_status` |
| `hardening_ne` | float64 | − | 硬化の指数 NE | `getHardeningConstantNE()` | シミュレーション専用 | `/sim/episode_status` |
| `max_density` | float64 | kg/m³ | 締固めの上限の密度（既定は (2000/1474)·ρ） | `getMaximumDensity()` | シミュレーション専用（最大乾燥密度に近い意味【推】） | `/sim/episode_status` |
| `ops_requested` | int | 件 | 地形の加工の要求の件数 | setup の `terrain_ops` の数 | シミュレーション専用 | `/sim/episode_status` |
| `ops_applied` | bool | − | 地形の加工が成功したか | `ApplyTerrainOps` の結果 | シミュレーション専用 | `/sim/episode_status` |
| `ops_cells` | int | マス | 加工した地形のマスの数 | 同上 | シミュレーション専用 | `/sim/episode_status` |
| `grid_control_enabled` | bool | − | `AGX_GRID_CONTROL` が有効か | コンパイルの設定 | シミュレーション専用 | `/sim/episode_status` |
| `reset_count` | int | 回 | このシーンで setup を処理した回数 | setup のたびに +1 | シミュレーション専用 | `/sim/episode_status` |
| `sim_time` | float64 | s | 送った時点の物理の時刻 | `Time.fixedTimeAsDouble` | シミュレーション専用 | `/sim/episode_status` |
| `error` | string | − | 直近の指令のエラー（なければ空） | 例外の文 | シミュレーション専用 | `/sim/episode_status` |
| `agx_version` | string | − | AGX Dynamics の版（例 2.42.2.1） | `agx.agxSWIG.agxGetVersion` | シミュレーション専用 | `/sim/episode_status` |
| `agxunity_version` | string | − | AGXUnity の版（例 5.6.1） | `Assets/AGXUnity/package.json` | シミュレーション専用 | `/sim/episode_status` |

### 2.2 `/sim/height_grid`（`std_msgs/String`、JSON）

setup の `record_height_grid` が true のエピソードだけ、`phase` が `lowering`（または `running`）になってから `done`（または `idle`）になるまで、0.5 s ごとに格子の高さを送る（`HeightGridProbe`）。格子はエピソード座標系の x −1〜17 m・y ±2.5 m、0.3125 m おき（58 × 17 = 986 点）。1 つのメッセージの `rows` に、その時刻の 986 行が入る。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `request_id` | int | − | このエピソードの setup の番号（ROS 側は一致するものだけ保存する） | setup の値 | シミュレーション専用 | `/sim/height_grid` |
| `episode_name` | string | − | エピソードの名前 | setup の値 | シミュレーション専用 | `/sim/height_grid` |
| `final` | bool | − | true ならそのエピソードの最後の記録 | phase が done・idle | シミュレーション専用 | `/sim/height_grid` |
| `header` | string | − | `rows` の列の名前 `sim_time,phase,edge_x,edge_y,x,y,h_vis,h_terrain` | 固定 | シミュレーション専用 | `/sim/height_grid` |
| rows の `sim_time` | float64（CSV の文字） | s | 記録の時刻 | 物理の時刻 | 実機の時刻 | `/sim/height_grid` |
| rows の `phase` | string | − | その時点の進行状況 | `episode_status` の phase | シミュレーション専用 | `/sim/height_grid` |
| rows の `edge_x`・`edge_y` | float64 | m | その時点の刃先の中点（エピソード座標系） | `CuttingEdge` の中点 | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること | `/sim/height_grid` |
| rows の `x`・`y` | float64 | m | 格子の点（エピソード座標系） | 固定の格子 | LiDAR の点群を、機体の位置（GNSS）で同じ格子に並べ直す【推】 | `/sim/height_grid` |
| rows の `h_vis` | float64 | m | 粒子を含む地表の高さ（ワールド）。`ground_vis_*` と同じ計算 | `getSoilParticleBoundedHeightField` の双一次補間と `h_terrain` の大きいほう | LiDAR・ドローンの測量で地表を測る（見える表面）【推】。研究では「入力は模擬 LiDAR、正解は AGX の地形」としている | `/sim/height_grid` |
| rows の `h_terrain` | float64 | m | AGX の地形の高さ場の高さ（粒子を含まない） | `Terrain.getHeight` の双一次補間 | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない | `/sim/height_grid` |

### 2.3 `/sim/compaction_probe`（`std_msgs/String`、JSON）

setup の `record_compaction` が true のエピソードだけ、1 s ごとに、履帯の走路（左右、履帯の幅 0.6 m の中のマスすべて）・機体の中心・対照（左 3.5 m）の列に沿ったマスの地表の高さと締固めの程度を送る（`CompactionProbe`）。前後は開始時の `body_link` から −1〜14 m。JSON の形は `/sim/height_grid` と同じ（`request_id`・`episode_name`・`final`・`header`・`rows`）。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| rows の `sim_time` | float64 | s | 記録の時刻 | `Simulation.getTimeStamp()` | 実機の時刻 | `/sim/compaction_probe` |
| rows の `phase` | string | − | 進行状況 | `episode_status` の phase | シミュレーション専用 | `/sim/compaction_probe` |
| rows の `machine_x` | float64 | m | 開始時からの機体（`body_link`）の前への移動 | `referenceFrame.position` | GNSS の位置から求める（iMC の標準装備） | `/sim/compaction_probe` |
| rows の `lane` | string | − | 列の名前（`track_L+0.16` のように、履帯の中心線からのマスの横の位置を付ける。`center`・`control`） | 列の設定 | シミュレーション専用 | `/sim/compaction_probe` |
| rows の `lane_y` | float64 | m | マスの中心の横の位置（左が正） | マスの中心 | シミュレーション専用 | `/sim/compaction_probe` |
| rows の `x` | float64 | m | マスの中心の前後の位置（開始時の原点から） | マスの中心 | シミュレーション専用 | `/sim/compaction_probe` |
| rows の `unity_ix・unity_iy` | int | − | Unity の地形のマス番号 | `SoilSimUtils.WorldToUnityIndex` | シミュレーション専用 | `/sim/compaction_probe` |
| rows の `height` | float64 | m | マスの中心の地表の高さ（ワールド。粒子を含まない） | `Terrain.SampleHeight` | LiDAR・測量で履帯の跡の高さを測る（沈下）【推】 | `/sim/compaction_probe` |
| rows の `c_surface` | float64 | − | 地表の締固めの程度 | `getSurfaceCompaction` | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/sim/compaction_probe` |
| rows の `surface_z` | int | − | 地表のボクセルの番号 | `findSurfaceIndex` | シミュレーション専用 | `/sim/compaction_probe` |
| rows の `c_z0〜c_z5` | float64 | − | 地表から k 層下（k = 0〜5）のボクセルの締固めの程度 | `getCompaction(Vec3i)` | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 | `/sim/compaction_probe` |

## 3. subscribe：シミュレーションの管理と表示（`/sim/episode_cmd`・`/estimation/*`）

### 3.1 `/sim/episode_cmd`（`std_msgs/String`、JSON）

`command` で 3 種類：`reload`（シーンを読み込み直す）、`setup`（土質の設定 → 粒子の削除 → 地形のリセット → 地形の加工）、`phase`（進行状況だけを更新）。`setup` は `request_id` が `episode_status` に返るまで 1 s ごとに再送し、Unity は同じ番号を無視する。どれもシミュレーション専用。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか | topic 名 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `command` | string | − | 指令の種類 `reload`・`setup`・`phase` | `reload_scene`・`setup_episode`・`set_phase` | `SimEpisodeManager.OnEpisodeCmd` で分ける | シミュレーション専用 | `/sim/episode_cmd` |
| `request_id` | int | − | setup の番号 | 起動時刻から作った番号に 1 ずつ足す | 処理した番号を `episode_status` に返す。同じ番号は無視 | シミュレーション専用 | `/sim/episode_cmd` |
| `episode_name・episode_index・total_episodes` | string・int・int | − | エピソードの名前・番号・総数 | エピソードのクラスから | 状態と画面の表示に使う | シミュレーション専用 | `/sim/episode_cmd` |
| `phase` | string | − | 進行状況（setup では `setup`、phase の指令では `lowering`・`running`・`raising`・`done`・`finished`・`idle`） | `EpisodeRunner._phase` | 状態に入れる。`HeightGridProbe`・`CompactionProbe` の記録の開始と終了、`raising` で粒子の値をログに出す（`MaterialReadout`） | シミュレーション専用 | `/sim/episode_cmd` |
| `record_compaction` | bool | − | 締固めを記録するか | エピソードの `RECORD_COMPACTION` | 状態に入れ、`CompactionProbe` が読む | シミュレーション専用 | `/sim/episode_cmd` |
| `record_height_grid` | bool | − | 高さのグリッドを記録するか | エピソードの `RECORD_HEIGHT_GRID` | `HeightGridProbe` が同じトピックを購読して読む（`SimEpisodeManager` は無視する） | シミュレーション専用（実機では LiDAR の記録の開始に当たる） | `/sim/episode_cmd` |
| `soil.cohesion` | float64 | Pa | 粘着力 c | エピソードの土質（Sobol 列など）。負の値は「変えない」 | `setCohesion` | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） | `/sim/episode_cmd` |
| `soil.friction_angle_deg` | float64 | deg | 内部摩擦角 φ | 同上 | `setFrictionAngle`（rad に直す） | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） | `/sim/episode_cmd` |
| `soil.density` | float64 | kg/m³ | 密度 ρ | 同上 | `setDensity` | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） | `/sim/episode_cmd` |
| `soil.swell_factor` | float64 | − | 膨張率 s | 同上 | `setSwellFactor` | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） | `/sim/episode_cmd` |
| `soil.youngs_modulus` | float64 | Pa | ヤング率 | 同上（普通は −1） | `setYoungsModulus` | シミュレーション専用 | `/sim/episode_cmd` |
| `soil.hardening_ke・soil.hardening_ne` | float64 | − | 硬化の係数・指数 | 同上（普通は −1） | `setHardeningConstantKE/NE` | シミュレーション専用 | `/sim/episode_cmd` |
| `soil.max_density` | float64 | kg/m³ | 締固めの上限の密度の上書き | 同上（普通は −1） | 負なら (2000/1474)·ρ にする（ρ より先に設定） | シミュレーション専用 | `/sim/episode_cmd` |
| `terrain_ops[].type` | string | − | 地形の加工 `compaction_rect`（締固めの程度を設定）・`loose_layer_rect`（緩い土の層を積む） | エピソードの `terrain_ops()` | `ApplyTerrainOps`（`AGX_GRID_CONTROL` のときだけ） | シミュレーション専用（実機の現場の状態に当たる） | `/sim/episode_cmd` |
| `terrain_ops[].x_start・x_end・y_min・y_max` | float32 | m | 加工する長方形（エピソード座標系） | 同上 | その範囲のマスに加工する | シミュレーション専用 | `/sim/episode_cmd` |
| `terrain_ops[].value` | float32 | −・m | 締固めの程度（compaction_rect）、または層の厚さ [m]（loose_layer_rect） | 同上 | `setSurfaceCompactionToDepth`・`addSolidOccupancyLayerInColum` | シミュレーション専用 | `/sim/episode_cmd` |
| `terrain_ops[].depth` | float32 | m | 締固めを設定する深さ（compaction_rect だけ） | 同上 | 同上 | シミュレーション専用 | `/sim/episode_cmd` |

### 3.2 `/estimation/state`・`/estimation/soil`

推論のノード `estimate_demo` が送り、Unity は右上のパネル（`AutonomousControlOverlay`）に表示するだけ（物理には何も入らない）。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか | topic 名 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `/estimation/state` の `data` | string | − | 推定の状態：`maneuver`（推定の作業中）・`estimating`（刃を上げた後、推論中）・`realtime`（開始位置に着いた後）・`off`（消す） | `estimate_demo` が状態の変わり目に送る | 文に直して表示する。`maneuver` で前の推定値を消す | 実機の画面（モニタ）の表示に当たる | `/estimation/state` |
| `/estimation/soil` の `data[0]` | float32 | Pa | 推定した粘着力 ĉ | (i) のモデル（5 seed の平均）で推論した値 | 表示する（Pa のまま） | 推定値の表示（実機でも同じ） | `/estimation/soil` |
| `/estimation/soil` の `data[1]` | float32 | deg | 推定した内部摩擦角 φ̂ | 同上 | 表示する（deg） | 同上 | `/estimation/soil` |
