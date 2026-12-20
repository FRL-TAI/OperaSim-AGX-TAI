# Topicの詳細について
Unity（OperaSim-AGX-TAI）と ROS 2 が publish・subscribe する際の中身を記した

**調査対象**

| 対象 | 版・場所 |
| --- | --- |
| OperaSim-AGX-TAI | `agx-2.42` ブランチ（`e2b5aef8`） |
| AGX Dynamics | 2.42.2.1 |
| AGXUnity | 5.6.1 |
| シーン | `Assets/Research/DataCollection/Scenes/DataCollectionScene.unity` |
| ROS 2 側 | WS-Bulldozer `agx-2.42` ブランチの `bull_ope` |

- 中身はソースコードとシーンの設定から確かめた。
- シーンにはほかの建機（`zx200`・`zx120`・`ic120`・`mst110cr`）も置かれているが、すべて無効（`m_IsActive: 0`）なので、そのトピックは出ない。
- ROS 側が `ep*.csv` にどう記録するか（列の一覧）は、WS-Bulldozer の `docs/bull_ope/recording.md` に書く（T83b3）。

**「実機で取得可能か」の書き方**
- ○× にせず、要るセンサと方法を書く。根拠（出典）のないものには【推】を付ける。
- 実機は Komatsu D37PXi-24 を想定する。iMC（intelligent Machine Control）の装備として公表されているのは、**キャブ上の GNSS アンテナ、IMU+（強化した慣性計測装置）、ストロークセンサ付きの油圧シリンダ**である（[Komatsu Europe 製品アーカイブ D37EXi/PXi-24](https://www.komatsu.eu/en/product-archive/crawler-dozers/d37exipxi-24)、[Komatsu Europe 発表 2016](https://www.komatsu.eu/en/news/komatsu-d37exi-pxi-24-dozer)）。ストロークセンサがどのシリンダ（リフト・チルト・アングル）に付くかの内訳、圧力センサ・走行モータの回転数センサの有無は、公開資料では確かめていない【推】。
- 「シミュレーション専用」：シミュレーションの管理のための値。実機で代わりになる計測があるものは、あわせて書く。

## 1. 文書

| 文書 | 中身 |
| --- | --- |
| [default_topics.md](default_topics.md) | 本家（OperaSim-AGX）のスクリプトのトピック：`joint_states`・`global_pose`・`odom_pose`・`upper_body_rot`　など |
| [custom_topics.md](custom_topics.md) | 自作のスクリプトのトピック：`blade_state`・`/sim/terrain_truth`（地形の高さの格子）・`/sim/earthmoving_truth`（土工のマクロな状態）・`/sim/episode_status`・`/sim/height_grid`・`/sim/debug/soil_truth`（照合用）など |

## 2. トピックの一覧

`DataCollectionScene` で、どの GameObject がトピックを出す（受ける）か。

| GameObject | コンポーネント | topic 名 | 型 | 向き（Unity 視点） |
| --- | --- | --- | --- | --- |
| `d37pxi_24` | `BulldozerJointStatePublisher` | `/d37pxi_24/joint_states` | `sensor_msgs/JointState` | publish |
| `d37pxi_24` | `BulldozerGlobalPosePublisher` | `/d37pxi_24/global_pose` | `nav_msgs/Odometry` | publish |
| `d37pxi_24` | `BulldozerOdomPosePublisher` | `/d37pxi_24/odom_pose` | `nav_msgs/Odometry` | publish |
| `d37pxi_24` | `ImuPublisher` | `/d37pxi_24/upper_body_rot` | `sensor_msgs/Imu` | publish |
| `d37pxi_24` | `BulldozerMainFluidPressurePublisher` | `/d37pxi_24/main_fluid_pressure` | `com3_msgs/FluidPressureArray` | publish |
| `d37pxi_24` | `BulldozerPilotFluidPressurePublisher` | `/d37pxi_24/pilot_fluid_pressure` | `com3_msgs/FluidPressureArray` | publish |
| `d37pxi_24` | `TrackMessageSubscriber` | `/d37pxi_24/cmd_vel` | `geometry_msgs/Twist` | subscribe |
| `d37pxi_24` | `TrackMessageSubscriber` | ~~`/d37pxi_24/track_cmd`~~ | ~~`com3_msgs/JointCmd`~~ | ~~subscribe~~ |
| `d37pxi_24` | `TrackMessageSubscriber` | ~~`/d37pxi_24/track_volume_cmd`~~ | ~~`com3_msgs/JointCmd`~~ | ~~subscribe~~ |
| `d37pxi_24` | `BulldozerBladeSubscriber` | `/d37pxi_24/blade_cmd` | `com3_msgs/JointCmd` | subscribe |
| `d37pxi_24` | `BulldozerSettingSubscriber` | `/d37pxi_24/emg_stop_cmd` | `std_msgs/Bool` | subscribe |
| `ROS/WorldClock` | `ROSClockPublisher` | `/clock` | `rosgraph_msgs/Clock`（詳細は [default_topics.md §2](default_topics.md#2-publishclockrosgraph_msgsclock)） | publish |
| `DataCollection` | `BladeStatePublisher` | `/d37pxi_24/blade_state` | `std_msgs/Float64MultiArray` | publish |
| `DataCollection` | `BladeStatePublisher` | `/sim/earthmoving_truth` | `std_msgs/Float64MultiArray` | publish |
| `DataCollection` | `BladeStatePublisher` | `/sim/debug/soil_truth` | `std_msgs/Float64MultiArray` | publish |
| `DataCollection` | `TerrainFieldPublisher` | `/sim/terrain_truth` | `grid_map_msgs/GridMap` | publish |
| `DataCollection` | `SimEpisodeManager` | `/sim/episode_status` | `std_msgs/String`（JSON） | publish |
| `DataCollection` | `SimEpisodeManager` | `/sim/episode_cmd` | `std_msgs/String`（JSON） | subscribe |
| `Experiments` | `HeightGridProbe` | `/sim/height_grid` | `std_msgs/String`（JSON・CSV の行） | publish |
| `Experiments` | `HeightGridProbe` | `/sim/episode_cmd` | `std_msgs/String`（JSON） | subscribe |
| `Experiments` | `CompactionProbe` | `/sim/compaction_probe` | `std_msgs/String`（JSON・CSV の行） | publish |
| `AutonomousControlOverlay` | `AutonomousControlOverlay` | `/estimation/state` | `std_msgs/String` | subscribe |
| `AutonomousControlOverlay` | `AutonomousControlOverlay` | `/estimation/soil` | `std_msgs/Float32MultiArray` | subscribe |

- 表のトピックを持つコンポーネントは、すべてシーンに保存されている
  - `d37pxi_24`・`ROS/WorldClock` は本家（OperaSim-AGX）の GameObject
  - `DataCollection`・`Experiments`・`AutonomousControlOverlay` は自作の GameObject
- 実行時に付け足されるコンポーネント（シーンには保存されていない）
  - `ImuSensor`（本家、AWSIM）：`upper_body_rot` を出す `ImuPublisher` が動き始めるときに、`body_link` に無ければ `AddComponent` される。
  - `CommandWatchdog`（自作）：`cmd_vel`・`blade_cmd` が 0.5 s（シミュレーション時刻）来なければブルドーザを止める。
- 取り消し線の行は、付いていても使われないもの：`track_cmd` は走行を `Twist Command` にしているので読まれない。`track_volume_cmd` はどこからも読まれない。
- `blade_state`（排土板の値）、`/sim/earthmoving_truth`（土工のマクロな状態、7 個）、`/sim/debug/soil_truth`（周りの土の値 72 個と照合用の 1 個）は、同じステップで同じ `sim_time` を入れて送る。2026-12-20 の T83b5 までは 1 つの `blade_state` に 95 個を入れていた。T83b5 で分けたときは周りの土の値を `/d37pxi_24/soil_state` と呼び、T83b6 で `/sim/soil_truth`、T83b7 で `/sim/debug/soil_truth` に名前を替えた（custom_topics.md §6）。推定器に効きそうな量は `/sim/earthmoving_truth` にまとめ（custom_topics.md §3）、`/sim/debug/soil_truth` は関門（T83c）を新しい値で通したら送るのをやめる。
- `/sim/terrain_truth` は地形の場の真値で、world に固定した高さの格子（`grid_map_msgs/GridMap`、マス 0.3125 m、層 `elevation`・`elevation_initial`、10 Hz）。将来の LiDAR の地形の地図と同じ形にしてある（custom_topics.md §2）。
- `/sim/height_grid`・`/sim/compaction_probe` は、エピソードの setup で記録が求められたときだけ送る。
- 同じコンポーネントは無効の建機（`zx200`・`zx120`・`ic120`・`mst110cr`）にも付いているが、GameObject ごと無効なので動かない。


## 3. 座標系と時刻

| 対象 | 内容 |
| --- | --- |
| FLU | ROS の慣例。x：前方、y：左方、z：上方 |
| `blade_state` の力・トルク | 車体（`base_link`）に固定した FLU。AGX のワールドのベクトルを Unity の座標に直し、`base_link` の向きで回してから FLU に並べ替える（`ToBaseFLU`）。4 つの力はすべて「排土板が土から受ける力」の向き（押土中は `F_total_x` が負、`F_total_z` も負＝下向き） |
| `blade_state` の位置 | Unity のワールド座標を ROS の並びにしたもの（x = Unity の z、y = −Unity の x、z = Unity の y）。回転はしていない |
| `debug/soil_truth` の高さ（`ground_*`） | ワールドの高さ（Unity の y）[m]。地形の初期の地表は約 0 m |
| `terrain_truth`（格子） | `frame_id = world`（FLU）。`info.pose` が格子の中心、添字 (0, 0) は +x・+y の隅、行は x が減る向き・列は y が減る向き、データは列優先（grid_map の約束）。高さはワールドの z（= Unity の y）[m] |
| `global_pose` | `frame_id = world`。pose は Unity のワールドの位置・回転を ROS-TCP-Connector の `To<FLU>()` で変換したもの。twist は `child_frame_id`（`base_link`）の FLU で、AGX のワールド（右手系）から (x, y, z)_FLU = (z, x, y)_AGX で移してから `base_link` の向きで回したもの（角速度にも同じ式が使える） |
| エピソード座標系（`/sim/*`） | setup の指令を受けた時点の刃先の中点が原点、`base_link`（または `body_link`）の前方を水平にした向きが x、左方が y [m] |
| 時刻 | `header.stamp`・`sim_time`（`blade_state`・`earthmoving_truth`・`debug/soil_truth` は同じステップで同じ値。`terrain_truth` の格子の stamp も同じ時計）は Unity の物理の時刻 `Time.fixedTimeAsDouble`（1 ステップ 0.02 s）。シーンを読み込み直しても 0 には戻らない。`/clock` は `Time.timeAsDouble`（フレームの時刻）で、物理の時刻と最大 1 ステップずれる |

## 4. 実機で取れない値のまとめ

推定器の入力は「実機で計測できる量」に限る（notes の研究方針）。この表は、各文書の表の「実機で取得可能か」を、取り方の種類でまとめたもの。

| 種類 | 値 | 実機での扱い |
| --- | --- | --- |
| iMC の標準装備で取れる（出典あり） | `edge_x/y/z`、`global_pose` の位置・姿勢、`upper_body_rot`、`lift_joint`・`tilt_joint` の position・velocity | GNSS（キャブ上）・IMU+・ストロークセンサ付きシリンダ |
| センサを足せば取れる【推】 | `*_joint_effort`（シリンダの力）、`*_track_vel`・`*_track_effort`（走行の速さ・駆動力）、`*_fluid_pressure` | シリンダの圧力センサ、走行モータの回転数・回路圧のセンサ |
| LiDAR・測量を足せば取れる【推】 | `terrain_truth` の `elevation`・`elevation_initial`、`ground_vis_*`、`pile_volume_vis`・`_wide`、`vis_net_*`、`/sim/height_grid` の `h_vis` | キャブ上などの LiDAR・ステレオカメラ、作業の前後の測量 |
| 合計（またはその一部）しか取れない | `F_total_*`（間接に推定） | シリンダの力と走行の駆動力から逆算する【推】 |
| 見積もれる | `earthmoving_truth` の `cut_volume_step` | 刃先の深さ × 幅 × 進んだ距離（GNSS＋IMU＋ストローク）。flat_cut で 0.97〜0.98 倍 |
| 取れない（AGX のモデルの内部の量） | `F_pen`・`F_sep`・`F_def`・`F_con`・`T_pen`、`earthmoving_truth` の `wedge_mass`〜`pile_flow_mass`（静止土と流動土を分けられない）、`front_*`（`front_inner_volume` を除く）、`excavated_volume_step`、粒子の質量・数（`pile_vol_dynamic`・`pile_mass_particle`・`dyn_*`）、`pile_volume`（`_front150`・`_front250`・`_wide`・`_ridge`） | —（実機では分けられない・存在しない） |
| 取れない（粒子を含まない地形） | `ground_below`・`ground_behind`・`ground_ahead`・`ground_profile_*`・`ground_terrain_*`・`pile_vol_terrain`・`pile_vol_terrain_setup`・`bal_vol_*`・`h_terrain` | LiDAR が見るのは粒子を含む表面だけ（`ground_below`・`ground_behind` は見る位置も難しい） |
| 点ごとの試験でしか取れない | `state_compaction_*`・`state_cut_compaction_*`・`/sim/compaction_probe` の `c_*` | 現場密度試験【推】 |
| ラベル（実機では別の試験で求める） | `/sim/episode_status` の `cohesion`〜`youngs_modulus` | 土質試験 |
| 諸元の固定値 | `blade_width`・`front_inner_volume` | カタログの値 |

