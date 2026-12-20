# 自作のトピック

この研究で足したスクリプト（`Assets/Research/` 以下）が出す（受ける）トピック。`DataCollection`・`Experiments`・`AutonomousControlOverlay` の GameObject に付いている。

座標系・時刻、表の列の意味（「実機で取得可能か」の書き方）は [README.md](README.md) を参照。

`/sim/*` はどれもシミュレーション専用。表の実機の列には、実機で代わりになる計測があるものだけ書く。

## Publish

### DataCollection: `/d37pxi_24/blade_state`（`std_msgs/Float64MultiArray`）

排土板の値（力・刃先の位置・幅・角度）。24 個。AGX の 1 ステップの直後（`PostStepForward`）に読み、`earthmoving_truth` と同じ `sim_time` を入れて送る。

型は `std_msgs/Float64MultiArray`（値はすべて `float64`）で、値の名前を `layout.dim[0].label` にカンマ区切りで入れる。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `sim_time` | float64 | s | その値を読んだ時点のシミュレーション時刻 | 実機の時刻（ROS の時刻・GNSS の時刻）で代える |
| `F_total_x` | float64 | N | 排土板が土から受ける力の合計（下の 4 つの和）の、前後（前が正）の成分（`base_link` 基準） | 直接は測れない。代わり：(1) リフト・チルトシリンダの両室に圧力センサを付け、圧力 × 受圧面積でシリンダの力を求め、排土板のリンク（ストロークセンサで姿勢が分かる）の釣り合いから刃にかかる力を逆算する【推】。(2) 前後の成分は、走行の駆動力（HST の回路圧 × モータの押しのけ容積、または駆動軸のトルク計）から走行抵抗を引いて求める【推】。(3) 排土板の支持ピンをロードセル入りのピンに替える（研究用の改造）【推】。圧力センサ・トルク計は iMC の公表された装備にない |
| `F_total_y` | float64 | N | 排土板が土から受ける力の合計（下の 4 つの和）の、左右（左が正）の成分（`base_link` 基準） | 直接は測れない。代わり：(1) リフト・チルトシリンダの両室に圧力センサを付け、圧力 × 受圧面積でシリンダの力を求め、排土板のリンク（ストロークセンサで姿勢が分かる）の釣り合いから刃にかかる力を逆算する【推】。(2) 前後の成分は、走行の駆動力（HST の回路圧 × モータの押しのけ容積、または駆動軸のトルク計）から走行抵抗を引いて求める【推】。(3) 排土板の支持ピンをロードセル入りのピンに替える（研究用の改造）【推】。圧力センサ・トルク計は iMC の公表された装備にない。横の成分はさらに分けにくい |
| `F_total_z` | float64 | N | 排土板が土から受ける力の合計（下の 4 つの和）の、上下（上が正）の成分（`base_link` 基準） | 直接は測れない。代わり：(1) リフト・チルトシリンダの両室に圧力センサを付け、圧力 × 受圧面積でシリンダの力を求め、排土板のリンク（ストロークセンサで姿勢が分かる）の釣り合いから刃にかかる力を逆算する【推】。(2) 前後の成分は、走行の駆動力（HST の回路圧 × モータの押しのけ容積、または駆動軸のトルク計）から走行抵抗を引いて求める【推】。(3) 排土板の支持ピンをロードセル入りのピンに替える（研究用の改造）【推】。圧力センサ・トルク計は iMC の公表された装備にない |
| `F_pen_x` | float64 | N | 貫入抵抗。刃先（と歯）が削られていない地面に食い込むときの抵抗の、前後（前が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_pen_y` | float64 | N | 貫入抵抗。刃先（と歯）が削られていない地面に食い込むときの抵抗の、左右（左が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_pen_z` | float64 | N | 貫入抵抗。刃先（と歯）が削られていない地面に食い込むときの抵抗の、上下（上が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_sep_x` | float64 | N | 分離の成分。刃の前の土塊（くさび）を押し分けて削るときの力。前進中に支配的の、前後（前が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_sep_y` | float64 | N | 分離の成分。刃の前の土塊（くさび）を押し分けて削るときの力。前進中に支配的の、左右（左が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_sep_z` | float64 | N | 分離の成分。刃の前の土塊（くさび）を押し分けて削るときの力。前進中に支配的の、上下（上が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_def_x` | float64 | N | 変形の成分。後退・横など、削る向き以外に土を押しのけるときの力（このシーンでは常に 0）の、前後（前が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_def_y` | float64 | N | 変形の成分。後退・横など、削る向き以外に土を押しのけるときの力（このシーンでは常に 0）の、左右（左が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_def_z` | float64 | N | 変形の成分。後退・横など、削る向き以外に土を押しのけるときの力（このシーンでは常に 0）の、上下（上が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_con_x` | float64 | N | 掘削のモデルが働いていないときの、排土板と地形の普通の接触の力（このシーンでは常に 0）の、前後（前が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_con_y` | float64 | N | 掘削のモデルが働いていないときの、排土板と地形の普通の接触の力（このシーンでは常に 0）の、左右（左が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `F_con_z` | float64 | N | 掘削のモデルが働いていないときの、排土板と地形の普通の接触の力（このシーンでは常に 0）の、上下（上が正）の成分（`base_link` 基準） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `T_pen_x` | float64 | N·m | 貫入抵抗のトルクの前後（前が正）軸まわりの成分（参考値。力と同じ回転だけをかけている） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `T_pen_y` | float64 | N·m | 貫入抵抗のトルクの左右（左が正）軸まわりの成分（参考値。力と同じ回転だけをかけている） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `T_pen_z` | float64 | N·m | 貫入抵抗のトルクの上下（上が正）軸まわりの成分（参考値。力と同じ回転だけをかけている） | 不可：AGX の中で力を成分に分けた値。実機では合計しか測れない（分け方そのものが AGX のモデル） |
| `edge_x` | float64 | m | 刃先の中点の位置の前後の座標（ワールド。Unity の z） | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること |
| `edge_y` | float64 | m | 刃先の中点の左右の座標（ワールド。−Unity の x） | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること |
| `edge_z` | float64 | m | 刃先の中点の高さ（ワールド）。切削の深さ `depth = ground_h0 − edge_z` の元 | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること |
| `blade_width` | float64 | m | 刃先の線の両端の距離（排土板の幅。3.20 m） | 諸元の固定値（カタログの排土板の幅） |
| `blade_alpha_deg` | float64 | deg | 排土板の角度 α：刃先から上端の線の中点へのベクトルが、水平（車体の後ろ向き）となす角。90° で垂直 | リフト（とチルト）のストロークと IMU+ のピッチから、リンクの寸法を使って計算する（iMC の標準装備の組み合わせ）【推】 |

**publishするデータの例**

```yaml
layout:
  dim:
  - label: 'sim_time,F_total_x,F_total_y,…'  # 24 個の値の名前をカンマで区切った文字列
    size: 24
    stride: 24
  data_offset: 0
data:
- 77.93999825790524       # [0] sim_time
- -21065.716796875        # [1] F_total_x
- 995.8102416992188       # [2] F_total_y
- -277.8636474609375      # [3] F_total_z
- -2517.265380859375      # [4] F_pen_x
- -6.554788589477539      # [5] F_pen_y
- -1418.2137451171875     # [6] F_pen_z
- -18548.451171875        # [7] F_sep_x
- 1002.3650512695312      # [8] F_sep_y
- 1140.35009765625        # [9] F_sep_z
- 0.0                     # [10] F_def_x
- -0.0                    # [11] F_def_y
- 0.0                     # [12] F_def_z
- 0.0                     # [13] F_con_x
- -0.0                    # [14] F_con_y
- 0.0                     # [15] F_con_z
- -1.2594369991347776e-12 # [16] T_pen_x
- -4.547473508864641e-13  # [17] T_pen_y
- 2.2364332608049153e-12  # [18] T_pen_z
- -5.891932487487793      # [19] edge_x
- 6.994867324829102       # [20] edge_y
- -0.12054808437824249    # [21] edge_z
- 3.1999998092651367      # [22] blade_width
- 82.30537872365403       # [23] blade_alpha_deg
```

**イメージ図**

![blade_stateのイメージ図](images/blade_state/blade_state_model.png)

### DataCollection: `/sim/terrain_truth`（`grid_map_msgs/GridMap`）

地形の高さの格子の真値（粒子を含む、LiDAR で見える地表）。`TerrainFieldPublisher`（`DataCollection`）が 10 Hz で送る。将来の LiDAR の地図と同じ型にしてある。

`GridMap` は、格子の置き方（`info`）と、層ごとの値の配列（`layers`・`data`）を 1 つのメッセージに持つ。下の表は、そのフィールドを上から順に並べ、このトピックでの値を書いたもの。

| 名称 | データ型 | 単位 | 物理的意味（このトピックでの値） | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `header.stamp` | builtin_interfaces/Time | s | 格子を読んだ物理のステップの時刻（`blade_state` の `sim_time` と同じ時計） | 実機の時刻（ROS の時刻・GNSS の時刻） |
| `header.frame_id` | string | — | 格子を置く座標系：`world`（FLU） | 地図の座標（GNSS の平面直角座標など） |
| `info.resolution` | float64 | m | 1 マスの大きさ：0.3125（AGX の地形のマスと同じ。マスの中心は AGX の地形の頂点で、補間しない） | 地図を作るときに決める値 |
| `info.length_x`・`length_y` | float64 | m | 格子の長さ：30.3125（97 マス）・11.875（38 マス） | 同上 |
| `info.pose` | geometry_msgs/Pose | m | 格子の中心：(0, 7.03125, 0)、向きなし。覆う範囲は x −15〜15 m・y 1.25〜12.8125 m | 同上 |
| `layers` | string[] | — | 層の名前：`["elevation", "elevation_initial"]`。`data` の順番と対応する | — |
| `basic_layers` | string[] | — | 必ず値がある層：`["elevation"]` | — |
| `data[0]`（`elevation`） | Float32MultiArray（3,686 個） | m | 見える表面の高さ（world の z）。max(粒子を含む高さ場, 地形の高さ) を頂点で読む。前の `/sim/debug/soil_truth` の `ground_vis_*`（T83b8 で消した）・`/sim/height_grid` の `h_vis` と同じ定義（あちらは双一次補間） | LiDAR・ステレオカメラで地表を測り、GNSS＋IMU の位置で地図にする【推】。機体・排土板の陰は見えない |
| `data[1]`（`elevation_initial`） | Float32MultiArray（3,686 個） | m | setup（地形の加工）の後の最初の `elevation`。次の setup まで変えない | 作業の前の測量・LiDAR の地図 |
| `data[i].layout` | MultiArrayLayout | — | 配列の並び：`dim[0]` = `column_index`（38）、`dim[1]` = `row_index`（97） | — |
| `outer_start_index`・`inner_start_index` | uint16 | — | 循環バッファの始まり：0（ずらさない） | — |

**マスと配列の対応**（grid_map の約束）
- 行 r は x の向き、列 c は y の向き。(0, 0) は +x・+y の隅で、r・c が増えるほど x・y は減る。
- 配列は列優先：マス (r, c) の値は `data[i].data[c * 97 + r]`。マスの中心は x = 15 − 0.3125·r、y = 12.8125 − 0.3125·c。

- 作ったとき（T83b6）に、当時の `/sim/soil_truth` の `ground_vis_*`・`pile_volume_vis`、`/sim/height_grid` の `h_vis` と同じ時刻の値が合うことを確かめた
- WS-Bulldozer の `bull_ope` は、この格子から切削深さの基準 h0（`ground_h0`）と (i) の地形 3 成分（`vis_net_pos`・`vis_net_neg`・`pile_volume_vis_wide`）を求める（T83b8）
- RViz で機体と重ねて見る：WS-Bulldozer の `bull_ope_viz`（`ros2 launch bull_ope_viz view_terrain.launch.py`）

**publishするデータの例**

```yaml
header:
  stamp: {sec: 72, nanosec: 639998376}
  frame_id: world
info:
  resolution: 0.3125
  length_x: 30.3125
  length_y: 11.875
  pose: {position: {x: 0.0, y: 7.03125, z: 0.0}, orientation: {x: 0.0, y: 0.0, z: 0.0, w: 1.0}}
layers: [elevation, elevation_initial]
basic_layers: [elevation]
data:
- layout:
    dim:
    - {label: column_index, size: 38, stride: 3686}
    - {label: row_index, size: 97, stride: 97}
    data_offset: 0
  data: [-0.000607, -0.000607, -0.000607, ...]   # [0] (x 15.0, y 12.8125)、[1] (x 14.6875, y 12.8125)、…
                                                 # [1901] (x −3.125, y 6.875) は溝の中で −0.0999663
- layout: {同じ}
  data: [-0.000607, -0.000607, -0.000607, ...]   # elevation_initial（平らな地面）
outer_start_index: 0
inner_start_index: 0
```

**イメージ図**

![terrain_truthの棒の図](images/terrain_truth/terrain_truth_bars_3times.png)

終わりの時刻を上から見た図（等高線は初期の地面からの差、赤は刃先の中点の軌跡）

![terrain_truthの等高線](images/terrain_truth/terrain_truth_contour_end.png)

**RViz で地形の格子を見る手順**

WS-Bulldozer の `bull_ope_viz` パッケージで、走っている機体と地形の格子（棒）を RViz2 で重ねて見られる。コマンドはすべて ROS のコンテナの中で打つ。RViz の画面を出すため、VS Code で Dev Container を開き、そのターミナルを使う（`docker exec` では画面が出ない）。

1. ビルドする（初回、または `bull_ope_viz` を変えたとき）。
   ```
   cd /workspaces/ws-bulldozer
   colcon build --packages-select bull_ope bull_ope_viz --symlink-install
   source install/setup.bash
   ```
2. ROS-TCP-Endpoint を起動する：`ros2 run ros_tcp_endpoint default_server_endpoint`
3. Unity で `DataCollectionScene` を開いて Play する。`ros2 topic hz /sim/terrain_truth` で約 10 Hz（シミュレーション時刻）で届くことを確かめる。
4. 別のターミナルで RViz を起動する：`ros2 launch bull_ope_viz view_terrain.launch.py`
   - 機体のモデル（`robot_state_publisher`）、`global_pose` → TF、格子 → 棒（`/bull_ope_viz/terrain_bars`）、RViz2 がまとめて起動する。すべて Unity の `/clock` で動く。
5. さらに別のターミナルでエピソードを走らせる（例：`ros2 run bull_ope test_episode ex_design_d12_base --no-record`）。走るにつれて、機体の後ろに溝、刃の前に山が記録されていく。

- 表示の切り替え：RViz の左の一覧で、`TerrainBars`（棒）・`TerrainSurface`（grid_map の面、既定で非表示）・`RobotModel`（機体）を切り替えられる。
- 棒の色を初期の地面からの差にする：起動のときに `color_mode:=change` を付ける（`ros2 launch bull_ope_viz view_terrain.launch.py color_mode:=change`）。棒の高さを強調するときは `z_scale:=3.0` など。
- 機体のモデルは排土板などの関節を 0 にした見た目だけで、実際の排土板の高さは表さない。

### DataCollection: `/sim/earthmoving_truth`（`std_msgs/Float64MultiArray`）

刃の前の土の状態の真値。7 個。`blade_state` と同じステップで、同じ `sim_time` を入れて送る。値の名前は `layout.dim[0].label` にカンマ区切りで入る。推定器の入力にはせず、推定の誤差との関係を調べるのに使う。

**言葉**
- **静止土**：止まっている土（地山・止まったほぐし土）。AGX の地形（ボクセル）。
- **流動土**：刃に押されて動いている土。AGX の粒子。止まると静止土に戻る。
- **V_pile**：刃の前の山を見る範囲。排土板の上端〜刃先の前 2.0 m、横 ±1.48 m。
- **inner shape**：排土板の曲面と、刃先と上端を結ぶ線で囲む空間。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `sim_time` | float64 | s | シミュレーション時刻 | 実機の時刻 |
| `wedge_mass` | float64 | kg | 刃が削っている土の塊（破壊くさび＋inner shape の中）の質量 | 不可 |
| `front_flow_mass` | float64 | kg | 刃が押している流動土の質量（inner shape の外も含む） | 不可 |
| `inner_fill_ratio` | float64 | − | inner shape が流動土で埋まった割合（0〜1） | 不可 |
| `pile_static_mass` | float64 | kg | V_pile の中で、最初より増えた静止土の質量（刃の前で止まった土・積んだ山） | 不可 |
| `pile_flow_mass` | float64 | kg | V_pile の中の流動土の質量 | 不可 |
| `cut_volume_step` | float64 | m³ | 1 ステップに削られた体積（地形全体。山を削った分も入る） | 刃先の深さ × 幅 × 進んだ距離で見積もれる |

- 「不可」は、実機では静止土と流動土を分けられないため。山の全体の質量なら、LiDAR で測った体積 × 密度で見積もれる。
- `pile_static_mass` ＋ `pile_flow_mass` が V_pile の中の山の質量になる。

**publishするデータの例**

```yaml
layout:
  dim:
  - label: 'sim_time,wedge_mass,front_flow_mass,inner_fill_ratio,pile_static_mass,pile_flow_mass,cut_volume_step'
    size: 7
    stride: 7
  data_offset: 0
data:
- 58.459999               # [0] sim_time
- 974.2779750291161       # [1] wedge_mass
- 393.1501128492318       # [2] front_flow_mass
- 0.2720702515806871      # [3] inner_fill_ratio
- 6.4849853515625e-05     # [4] pile_static_mass（刃の前に止まった土がまだない。丸めの残り）
- 666.9113423655004       # [5] pile_flow_mass
- 0.0                     # [6] cut_volume_step
```

**イメージ図**
![earthmoving_truthのイメージ図](images/earthmoving_truth/earthmoving_truth_model.png)

### DataCollection: `/sim/episode_status`（`std_msgs/String`、JSON）

`SimEpisodeManager` の状態。5 Hz（Unity の時刻）と、指令を処理した直後に送る。土質の値は**AGX 本体から読み戻した値**で、学習データのラベルになる。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `boot_id` | int | − | シーンが立ち上がるたびに変わる番号（ROS 側は、これが変わったことで読み込み直しの完了を知る） | シミュレーション専用 |
| `request_id` | int | − | 直近に処理した setup の番号（立ち上がり直後は −1。失敗した setup も番号を返す） | シミュレーション専用 |
| `episode_name` | string | − | エピソードの名前 | シミュレーション専用 |
| `episode_index` | int | − | エピソードの番号（0 始まり） | シミュレーション専用 |
| `total_episodes` | int | − | エピソードの総数 | シミュレーション専用 |
| `phase` | string | − | 進行状況（`idle`・`reloading`・`setup`・`lowering`・`running`・`raising`・`done` など）。`HeightGridProbe`・`CompactionProbe` が記録の開始と終了に使う | シミュレーション専用（実機では制御の状態の表示に当たる） |
| `record_compaction` | bool | − | 直近の setup の `record_compaction` | シミュレーション専用 |
| `cohesion` | float64 | Pa | 粘着力 c | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる |
| `friction_angle_deg` | float64 | deg | 内部摩擦角 φ | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる |
| `density` | float64 | kg/m³ | 密度 ρ（地山のその場の密度） | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる |
| `swell_factor` | float64 | − | 膨張率 s | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる |
| `youngs_modulus` | float64 | Pa | ヤング率 | シミュレーション専用（ラベル）。実機では土質試験（一面せん断・三軸試験、現場密度試験など）で別に求める値に当たる |
| `hardening_ke` | float64 | − | 硬化の係数 KE（締固めのしやすさ） | シミュレーション専用（AGX の締固めのモデルの係数） |
| `hardening_ne` | float64 | − | 硬化の指数 NE | シミュレーション専用 |
| `max_density` | float64 | kg/m³ | 締固めの上限の密度（既定は (2000/1474)·ρ） | シミュレーション専用（最大乾燥密度に近い意味【推】） |
| `ops_requested` | int | 件 | 地形の加工の要求の件数 | シミュレーション専用 |
| `ops_applied` | bool | − | 地形の加工が成功したか | シミュレーション専用 |
| `ops_cells` | int | マス | 加工した地形のマスの数 | シミュレーション専用 |
| `grid_control_enabled` | bool | − | `AGX_GRID_CONTROL` が有効か | シミュレーション専用 |
| `reset_count` | int | 回 | このシーンで setup を処理した回数 | シミュレーション専用 |
| `sim_time` | float64 | s | 送った時点の物理の時刻 | シミュレーション専用 |
| `error` | string | − | 直近の指令のエラー（なければ空） | シミュレーション専用 |
| `agx_version` | string | − | AGX Dynamics の版（例 2.42.2.1） | シミュレーション専用 |
| `agxunity_version` | string | − | AGXUnity の版（例 5.6.1） | シミュレーション専用 |

**例**（走行中の 1 通。dirt_1、深さ 12 cm・0.5 m/s、走り出して約 3 s 後。`data` の文字列の中身を整形したもの）

```json
{
  "boot_id": 771611636,
  "request_id": 7648,
  "episode_name": "ex_design_d12_base",
  "episode_index": 0,
  "total_episodes": 1,
  "phase": "running",
  "record_compaction": false,
  "cohesion": 2100.0,
  "friction_angle_deg": 39.98000015697898,
  "density": 1474.0,
  "swell_factor": 1.28,
  "youngs_modulus": 6500000.0,
  "hardening_ke": 1.0,
  "hardening_ne": 0.08330000191926956,
  "max_density": 2000.0,
  "ops_requested": 0,
  "ops_applied": true,
  "ops_cells": 0,
  "grid_control_enabled": true,
  "reset_count": 1,
  "sim_time": 25.97999941930175,
  "error": "",
  "agx_version": "AGX-2.42.2.1",
  "agxunity_version": "5.6.1+22bd584a"
}
```

### Experiments: `/sim/height_grid`（`std_msgs/String`、JSON）

setup の `record_height_grid` が true のエピソードだけ、`phase` が `lowering`（または `running`）になってから `done`（または `idle`）になるまで、0.5 s ごとに格子の高さを送る（`HeightGridProbe`）。格子はエピソード座標系の x −1〜17 m・y ±2.5 m、0.3125 m おき（58 × 17 = 986 点）。1 つのメッセージの `rows` に、その時刻の 986 行が入る。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `request_id` | int | − | このエピソードの setup の番号（ROS 側は一致するものだけ保存する） | シミュレーション専用 |
| `episode_name` | string | − | エピソードの名前 | シミュレーション専用 |
| `final` | bool | − | true ならそのエピソードの最後の記録 | シミュレーション専用 |
| `header` | string | − | `rows` の列の名前 `sim_time,phase,edge_x,edge_y,x,y,h_vis,h_terrain` | シミュレーション専用 |
| rows の `sim_time` | float64（CSV の文字） | s | 記録の時刻（AGX のシミュレーションの時刻。シーンを読み込み直すと AGX のシミュレーションが作り直されるので、`blade_state`・`earthmoving_truth`・`episode_status` の `sim_time`（Unity の `Time.fixedTimeAsDouble`）とは値が違う） | 実機の時刻 |
| rows の `phase` | string | − | その時点の進行状況 | シミュレーション専用 |
| rows の `edge_x`・`edge_y` | float64 | m | その時点の刃先の中点（エピソード座標系） | GNSS（キャブ上、RTK）＋ IMU+ ＋ ストロークセンサ付きシリンダから、機体の形（リンクの寸法）を使って刃先の位置を計算する（iMC の標準装備。iMC が刃先を制御するのに使う量）。シミュレーションの刃先は AGX の刃先の線（排土板の当たり判定の箱の下の前の角。T83b）なので、実機の刃先（カッティングエッジ）と同じ点を取ること |
| rows の `x`・`y` | float64 | m | 格子の点（エピソード座標系） | LiDAR の点群を、機体の位置（GNSS）で同じ格子に並べ直す【推】 |
| rows の `h_vis` | float64 | m | 粒子を含む地表の高さ（ワールド）。前の `ground_vis_*`（T83b8 で消した）と同じ計算 | LiDAR・ドローンの測量で地表を測る（見える表面）【推】。研究では「入力は模擬 LiDAR、正解は AGX の地形」としている |
| rows の `h_terrain` | float64 | m | AGX の地形の高さ場の高さ（粒子を含まない） | 実機では区別できない：LiDAR が見るのは、こぼれた土（粒子）を含む表面（`ground_vis_*` に当たる）。粒子の下の地形だけの高さは測れない |

**例**（走行中の 1 通。dirt_1、深さ 12 cm・0.5 m/s、走り出して約 3 s 後。`data` の文字列の中身を整形したもの）

```json
{
  "request_id": 7648,
  "episode_name": "ex_design_d12_base",
  "final": false,
  "header": "sim_time,phase,edge_x,edge_y,x,y,h_vis,h_terrain",
  "rows": "9.72,running,1.988454,0.02162123,-1,-2.5,-0.0006065369,-0.0006065369\n9.72,running,1.988454,0.02162123,-1,-2.1875,-0.0006065369,-0.0006065369\n9.72,running,1.988454,0.02162123,-1,-1.875,-0.0006065369,-0.0006065369"
}
```
（`rows` は実際には 986 行。最初の 3 行だけ載せた。行は `\n` で区切られる）

### Experiments: `/sim/compaction_probe`（`std_msgs/String`、JSON）

setup の `record_compaction` が true のエピソードだけ、1 s ごとに、履帯の走路（左右、履帯の幅 0.6 m の中のマスすべて）・機体の中心・対照（左 3.5 m）の列に沿ったマスの地表の高さと締固めの程度を送る（`CompactionProbe`）。前後は開始時の `body_link` から −1〜14 m。JSON の形は `/sim/height_grid` と同じ（`request_id`・`episode_name`・`final`・`header`・`rows`）。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| rows の `sim_time` | float64 | s | 記録の時刻（AGX のシミュレーションの時刻。`height_grid` と同じく、`blade_state`・`earthmoving_truth` の `sim_time` とは値が違う） | 実機の時刻 |
| rows の `phase` | string | − | 進行状況 | シミュレーション専用 |
| rows の `machine_x` | float64 | m | 開始時からの機体（`body_link`）の前への移動 | GNSS の位置から求める（iMC の標準装備） |
| rows の `lane` | string | − | 列の名前（`track_L+0.16` のように、履帯の中心線からのマスの横の位置を付ける。`center`・`control`） | シミュレーション専用 |
| rows の `lane_y` | float64 | m | マスの中心の横の位置（左が正） | シミュレーション専用 |
| rows の `x` | float64 | m | マスの中心の前後の位置（開始時の原点から） | シミュレーション専用 |
| rows の `unity_ix・unity_iy` | int | − | Unity の地形のマス番号 | シミュレーション専用 |
| rows の `height` | float64 | m | マスの中心の地表の高さ（ワールド。粒子を含まない） | LiDAR・測量で履帯の跡の高さを測る（沈下）【推】 |
| rows の `c_surface` | float64 | − | 地表の締固めの程度 | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 |
| rows の `surface_z` | int | − | 地表のボクセルの番号 | シミュレーション専用 |
| rows の `c_z0〜c_z5` | float64 | − | 地表から k 層下（k = 0〜5）のボクセルの締固めの程度 | 不可：AGX の締固めの程度（ボクセルの値）。実機では現場密度試験（砂置換法・RI 計器）で点ごとに測れるだけで、走行中に連続しては測れない【推】 |

**例**（走行中の 1 通。締固めを記録するエピソード `ex_ident_flat_cut_base`（dirt_1）、走り出して約 3 s 後。`data` の文字列の中身を整形したもの）

```json
{
  "request_id": 7784,
  "episode_name": "ex_ident_flat_cut_base",
  "final": false,
  "header": "sim_time,phase,machine_x,lane,lane_y,x,unity_ix,unity_iy,height,c_surface,surface_z,c_z0,c_z1,c_z2,c_z3,c_z4,c_z5",
  "rows": "9.16,running,1.785427,track_L-0.05,0.8099619,-0.9399157,103,77,-0.03310776,1.134138,113,1.134138,1.056624,1,1,1,1\n9.16,running,1.785427,track_L+0.27,1.122461,-0.9404395,102,77,-0.02486801,1.105908,113,1.105908,1.035494,1.002477,1,1,1\n9.16,running,1.785427,track_L-0.04,0.8104857,-0.6274161,103,78,-0.03722763,1.146067,113,1.146067,1.068033,1,1,1,1"
}
```
（`rows` は実際には 294 行。最初の 3 行だけ載せた。行は `\n` で区切られる）

## Subscribe

### DataCollection・Experiments: `/sim/episode_cmd`（`std_msgs/String`、JSON）

`command` で 3 種類：`reload`（シーンを読み込み直す）、`setup`（土質の設定 → 粒子の削除 → 地形のリセット → 地形の加工）、`phase`（進行状況だけを更新）。`setup` は `request_id` が `episode_status` に返るまで 1 s ごとに再送し、Unity は同じ番号を無視する。どれもシミュレーション専用。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか |
| --- | --- | --- | --- | --- | --- | --- |
| `command` | string | − | 指令の種類 `reload`・`setup`・`phase` | `reload_scene`・`setup_episode`・`set_phase` | `SimEpisodeManager.OnEpisodeCmd` で分ける | シミュレーション専用 |
| `request_id` | int | − | setup の番号 | 起動時刻から作った番号に 1 ずつ足す | 処理した番号を `episode_status` に返す。同じ番号は無視 | シミュレーション専用 |
| `episode_name・episode_index・total_episodes` | string・int・int | − | エピソードの名前・番号・総数 | エピソードのクラスから | 状態と画面の表示に使う | シミュレーション専用 |
| `phase` | string | − | 進行状況（setup では `setup`、phase の指令では `lowering`・`running`・`raising`・`done`・`finished`・`idle`） | `EpisodeRunner._phase` | 状態に入れる。`HeightGridProbe`・`CompactionProbe` の記録の開始と終了、`raising` で粒子の値をログに出す（`MaterialReadout`） | シミュレーション専用 |
| `record_compaction` | bool | − | 締固めを記録するか | エピソードの `RECORD_COMPACTION` | 状態に入れ、`CompactionProbe` が読む | シミュレーション専用 |
| `record_height_grid` | bool | − | 高さのグリッドを記録するか | エピソードの `RECORD_HEIGHT_GRID` | `HeightGridProbe` が同じトピックを購読して読む（`SimEpisodeManager` は無視する） | シミュレーション専用（実機では LiDAR の記録の開始に当たる） |
| `soil.cohesion` | float64 | Pa | 粘着力 c | エピソードの土質（Sobol 列など）。負の値は「変えない」 | `setCohesion` | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） |
| `soil.friction_angle_deg` | float64 | deg | 内部摩擦角 φ | 同上 | `setFrictionAngle`（rad に直す） | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） |
| `soil.density` | float64 | kg/m³ | 密度 ρ | 同上 | `setDensity` | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） |
| `soil.swell_factor` | float64 | − | 膨張率 s | 同上 | `setSwellFactor` | シミュレーション専用（実機の土は与えられない。推定の対象 c・φ、既知とする ρ・s に当たる） |
| `soil.youngs_modulus` | float64 | Pa | ヤング率 | 同上（普通は −1） | `setYoungsModulus` | シミュレーション専用 |
| `soil.hardening_ke・soil.hardening_ne` | float64 | − | 硬化の係数・指数 | 同上（普通は −1） | `setHardeningConstantKE/NE` | シミュレーション専用 |
| `soil.max_density` | float64 | kg/m³ | 締固めの上限の密度の上書き | 同上（普通は −1） | 負なら (2000/1474)·ρ にする（ρ より先に設定） | シミュレーション専用 |
| `terrain_ops[].type` | string | − | 地形の加工 `compaction_rect`（締固めの程度を設定）・`loose_layer_rect`（緩い土の層を積む） | エピソードの `terrain_ops()` | `ApplyTerrainOps`（`AGX_GRID_CONTROL` のときだけ） | シミュレーション専用（実機の現場の状態に当たる） |
| `terrain_ops[].x_start・x_end・y_min・y_max` | float32 | m | 加工する長方形（エピソード座標系） | 同上 | その範囲のマスに加工する | シミュレーション専用 |
| `terrain_ops[].value` | float32 | −・m | 締固めの程度（compaction_rect）、または層の厚さ [m]（loose_layer_rect） | 同上 | `setSurfaceCompactionToDepth`・`addSolidOccupancyLayerInColum` | シミュレーション専用 |
| `terrain_ops[].depth` | float32 | m | 締固めを設定する深さ（compaction_rect だけ） | 同上 | 同上 | シミュレーション専用 |

**例**（bull_ope の `test_episode` が 1 エピソード（dirt_1・`ex_design_d12_base`）の間に送ったものを、送った順にすべて。同じ中身の再送は 1 回にまとめた。`data` の文字列の中身）

```json
{"command": "phase", "phase": "reloading"}
{"command": "reload"}
{"command": "setup", "request_id": 7648, "episode_name": "ex_design_d12_base", "episode_index": 0, "total_episodes": 1, "phase": "setup", "soil": {"cohesion": 2100.0, "friction_angle_deg": 39.98, "density": 1474.0, "swell_factor": 1.28, "youngs_modulus": -1.0, "hardening_ke": -1.0, "hardening_ne": -1.0}, "terrain_ops": [], "record_compaction": false, "record_height_grid": true}
{"command": "phase", "phase": "lowering"}
{"command": "phase", "phase": "running"}
{"command": "phase", "phase": "raising"}
{"command": "phase", "phase": "done"}
{"command": "phase", "phase": "idle"}
```

### AutonomousControlOverlay: `/estimation/state`（`std_msgs/String`）・`/estimation/soil`（`std_msgs/Float32MultiArray`）

推論のノード `estimate_demo` が送り、Unity は右上のパネル（`AutonomousControlOverlay`）に表示するだけ（物理には何も入らない）。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか |
| --- | --- | --- | --- | --- | --- | --- |
| `/estimation/state` の `data` | string | − | 推定の状態：`maneuver`（推定の作業中）・`estimating`（刃を上げた後、推論中）・`realtime`（開始位置に着いた後）・`off`（消す） | `estimate_demo` が状態の変わり目に送る | 文に直して表示する。`maneuver` で前の推定値を消す | 実機の画面（モニタ）の表示に当たる |
| `/estimation/soil` の `data[0]` | float32 | Pa | 推定した粘着力 ĉ | (i) のモデル（5 seed の平均）で推論した値 | 表示する（Pa のまま） | 推定値の表示（実機でも同じ） |
| `/estimation/soil` の `data[1]` | float32 | deg | 推定した内部摩擦角 φ̂ | 同上 | 表示する（deg） | 同上 |

**例**（`estimate_demo --points dirt_1` が送ったものを、送った順にすべて）

```yaml
# /estimation/state（作業中）
data: 'maneuver'
# /estimation/state（刃を上げて推論を始めたとき）
data: 'estimating'
# /estimation/soil（推論の結果。[c (Pa), φ (deg)]）
layout:
  dim: []
  data_offset: 0
data: [4423.77587890625, 30.405864715576172]
# /estimation/state（開始位置に戻ったとき）
data: 'realtime'
```
（推論のモデルは 2.37 の記録で学習した t79 なので、2.42 での推定値（真値は c 2100 Pa・φ 39.98°）は参考）
