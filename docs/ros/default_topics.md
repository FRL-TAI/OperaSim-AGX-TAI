# 本家（OperaSim-AGX）のトピック

本家の OperaSim-AGX のスクリプトが扱うトピック。`d37pxi_24`（ブルドーザ）と `ROS/WorldClock` の GameObject に付いている

座標系・時刻、表の列の意味（「実機で取得可能か」の書き方）は [README.md](README.md) を参照。

## 1. publish：ブルドーザ（`/d37pxi_24/*`）

### 1.1 `/d37pxi_24/joint_states`
排土板の 3 つのシリンダ（リフト・チルト・アングル）の伸び・速さ・力と、左右の履帯のスプロケットの回転角・角速度・トルク

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `lift_joint` の position | float64 | m | 排土板を上げ下げするシリンダ（`bladeLift`）のロッドの伸び（初期位置からの変位） | ストロークセンサ付きシリンダ（iMC の標準装備） |
| `lift_joint` の velocity | float64 | m/s | リフトシリンダの伸びの速さ | ストロークセンサ付きシリンダ（iMC の標準装備）の値を時間で微分する |
| `lift_joint` の effort | float64 | N | リフトシリンダが出している力（拘束を保つのに要った力） | シリンダの両室（ヘッド側・ロッド側）に圧力センサを付け、p_head·A_head − p_rod·A_rod で求める。iMC の公表された装備に圧力センサはない（排土板の負荷を自動で制御する機能があるので、何らかの負荷の計測はあると思われる）【推】 |
| `tilt_joint` の position | float64 | m | 排土板の左右の傾き（チルト）のシリンダ（`bladeTilt`）のロッドの伸び（初期位置からの変位） | ストロークセンサ付きシリンダ（iMC の標準装備） |
| `tilt_joint` の velocity | float64 | m/s | チルトシリンダの伸びの速さ | ストロークセンサ付きシリンダ（iMC の標準装備）の値を時間で微分する |
| `tilt_joint` の effort | float64 | N | チルトシリンダが出している力（拘束を保つのに要った力） | シリンダの両室（ヘッド側・ロッド側）に圧力センサを付け、p_head·A_head − p_rod·A_rod で求める。iMC の公表された装備に圧力センサはない（排土板の負荷を自動で制御する機能があるので、何らかの負荷の計測はあると思われる）【推】 |
| `angle_joint` の position | float64 | m | 排土板の左右の向き（アングル）の右のシリンダ（`bladeAngleRight`。左は逆向きに同じ量）のロッドの伸び（初期位置からの変位） | アングルシリンダのストロークセンサ（D37PXi-24 の排土板は PAT。アングルにストロークセンサが付くかは未確認【推】） |
| `angle_joint` の velocity | float64 | m/s | アングルシリンダ（右）の伸びの速さ | アングルシリンダのストロークセンサ（D37PXi-24 の排土板は PAT。アングルにストロークセンサが付くかは未確認【推】）の値を時間で微分する |
| `angle_joint` の effort | float64 | N | アングルシリンダ（右）が出している力（拘束を保つのに要った力） | シリンダの両室（ヘッド側・ロッド側）に圧力センサを付け、p_head·A_head − p_rod·A_rod で求める。iMC の公表された装備に圧力センサはない（排土板の負荷を自動で制御する機能があるので、何らかの負荷の計測はあると思われる）【推】 |
| `right_track` の position | float64 | rad | 右のスプロケットの回転角（累積） | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】を積分する |
| `right_track` の velocity | float64 | rad/s | 右のスプロケットの角速度 | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】 |
| `right_track` の effort | float64 | N·m | 右のスプロケットを回すトルク（走行の駆動力 ÷ スプロケットの半径に当たる） | HST の回路の圧力センサ × 走行モータの押しのけ容積 ÷ 2π（× 減速比）、または駆動軸のトルク計【推】 |
| `left_track` の position | float64 | rad | 左のスプロケットの回転角（累積） | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】を積分する |
| `left_track` の velocity | float64 | rad/s | 左のスプロケットの角速度 | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】 |
| `left_track` の effort | float64 | N·m | 左のスプロケットを回すトルク（走行の駆動力 ÷ スプロケットの半径に当たる） | HST の回路の圧力センサ × 走行モータの押しのけ容積 ÷ 2π（× 減速比）、または駆動軸のトルク計【推】 |

**publishするデータの例**
```yaml
header:
  stamp:
    sec: 60
    nanosec: 819998640
  frame_id: ''
name: ['lift_joint', 'tilt_joint', 'angle_joint', 'right_track', 'left_track']
position: [0.035476340670435064, 0.0004605905372071811, 0.0026759212783332887, 4.142672408347362, 4.142564540418951]
velocity: [-0.015530410481783538, 3.919847421679343e-06, -1.1559201640779995e-05, 1.4284701620198663, 1.4284099604718998]
effort: [-60665.86673394408, -20809.46422659743, -75939.50647117883, 10118.33681478997, 16172.006405123408]
```

**イメージ図**
詳細のイメージ図は、`docs/ros/images/joint_states/` に格納されている画像を参照せよ
![joint_statesのイメージ](images/joint_states/joint_overview.png)


### 1.2 `/d37pxi_24/global_pose`

機体の位置・姿勢（ワールド）と速度（車体の向き）の真値。速度（`twist`）は OperaSim-AGX-TAI で足したもの（本家では常に 0）。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `pose.pose.position.x` | float64 | m | 機体の位置の前後の座標（ワールド、FLU の並び） | GNSS（キャブ上のアンテナ、RTK）＋ IMU+ で機体の位置・向きを求める（iMC の標準装備）。アンテナの位置から、この値と同じ基準点（履帯の GameObject の原点）への換算が要る |
| `pose.pose.position.y` | float64 | m | 機体の位置の左右の座標（ワールド、FLU の並び） | GNSS（キャブ上のアンテナ、RTK）＋ IMU+ で機体の位置・向きを求める（iMC の標準装備）。アンテナの位置から、この値と同じ基準点（履帯の GameObject の原点）への換算が要る |
| `pose.pose.position.z` | float64 | m | 機体の位置の高さの座標（ワールド、FLU の並び） | GNSS（キャブ上のアンテナ、RTK）＋ IMU+ で機体の位置・向きを求める（iMC の標準装備）。アンテナの位置から、この値と同じ基準点（履帯の GameObject の原点）への換算が要る |
| `pose.pose.orientation`（x, y, z, w） | float64 × 4 | −（単位四元数） | 機体の姿勢。bull_ope は roll・pitch・yaw [rad] にして記録する | IMU+ の姿勢（ロール・ピッチ）と GNSS の向き（ヨー）（iMC の標準装備） |
| `header.stamp` | builtin_interfaces/Time | s | 物理の時刻 | 実機の時刻 |
| `header.frame_id`・`child_frame_id` | string | − | `world`・`d37pxi_24_tf/base_link` | —（座標系の名前） |
| `twist.twist.linear.x` | float64 | m/s | 機体の前後の速さ（`base_link` の前が正。後退で負）。剛体の重心の速度と角速度から v = v_cm + ω × (p − p_cm) で求めた、pose と同じ点の速度 | GNSS の速度（ドップラー）を IMU の姿勢で車体の向きに回す【推】 |
| `twist.twist.linear.y` | float64 | m/s | 機体の左右の速さ（`base_link` の左が正。横滑り） | GNSS の速度（ドップラー）を IMU の姿勢で車体の向きに回す【推】 |
| `twist.twist.linear.z` | float64 | m/s | 機体の上下の速さ（`base_link` の上が正） | GNSS の速度（ドップラー）を IMU の姿勢で車体の向きに回す【推】 |
| `twist.twist.angular.x` | float64 | rad/s | 機体のロールの角速度（`base_link` の x 軸まわり、右手の向きが正） | IMU のジャイロ（iMC の IMU+）【推】 |
| `twist.twist.angular.y` | float64 | rad/s | 機体のピッチの角速度（`base_link` の y 軸まわり。前が下がる向きが正） | IMU のジャイロ（iMC の IMU+）【推】 |
| `twist.twist.angular.z` | float64 | rad/s | 機体のヨーの角速度（`base_link` の z 軸まわり。左旋回で正） | IMU のジャイロ（iMC の IMU+）【推】 |
| `pose.covariance`・`twist.covariance` | float64 × 36 | — | 書いていない（常に 0） | — |

**publishするデータの例**

```yaml
header:
  stamp:
    sec: 634
    nanosec: 479985818
  frame_id: 'world'
child_frame_id: 'd37pxi_24_tf/base_link'
pose:
  pose:
    position:
      x: -8.16501522064209
      y: 7.001657485961914
      z: -0.004886286798864603
    orientation:
      x: -0.002529449760913849
      y: 0.004810134880244732
      z: 0.0016533470479771495
      w: 0.9999839067459106
  covariance: [0.0, …]  # 36 個すべて 0
twist:
  twist:
    linear:
      x: 0.48932692408561707
      y: -0.0011247341753914952
      z: -0.03283977136015892
    angular:
      x: 0.029067637398838997
      y: 0.051952458918094635
      z: 0.014094729907810688
  covariance: [0.0, …]  # 36 個すべて 0
```

**イメージ図**
![global_poseのイメージ](images/global_pose/global_pose_model.png)


### 1.3 `/d37pxi_24/odom_pose`

履帯の回転から推した平面の位置と向き（推測航法）。寸法の値が今の機体と合っておらず、bull_ope は使わない。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `pose.pose.position.x`・`.y` | float64 | m | 開始時を原点とした平面の位置（推測航法） | 走行モータの回転数（走行モータ（HST）の回転数センサ）を同じ式で積分する【推】。滑りの分だけずれる |
| `pose.pose.orientation` | float64 × 4 | − | yaw だけの姿勢 | 走行モータの回転数（走行モータ（HST）の回転数センサ）を同じ式で積分する【推】。滑りの分だけずれる |
| `pose.pose.position.z`・`twist` | float64 | — | 書いていない（常に 0） | — |

**publishするデータの例**

```yaml
header:
  stamp:
    sec: 60
    nanosec: 819998640
  frame_id: 'd37pxi_24/odom_pose'
child_frame_id: 'd37pxi_24/base_link'
pose:
  pose:
    position:
      x: 1.7424877660167069
      y: -0.0015067068338021183
      z: 0.0
    orientation:
      x: 0.0
      y: 0.0
      z: -0.0004300628206692636
      w: 0.9999998807907104
  covariance: [0.0, …]  # 36 個すべて 0
twist:
  twist:
    linear:
      x: 0.0
      y: 0.0
      z: 0.0
    angular:
      x: 0.0
      y: 0.0
      z: 0.0
  covariance: [0.0, …]  # 36 個すべて 0
```

**イメージ図**
![odom_poseのイメージ](images/odom_pose/odom_pose_model.png)

### 1.4 `/d37pxi_24/upper_body_rot`

車体（`body_link`）に付いた IMU の姿勢・角速度・加速度。bull_ope は加速度だけを記録する（`imu_ax`〜`imu_az`）。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `orientation` | float64 × 4 | − | センサの姿勢（ワールドに対する。積分ではなく真値） | IMU+（iMC の標準装備）の姿勢の推定値 |
| `angular_velocity`（x, y, z） | float64 | rad/s | センサの座標での角速度 | IMU+（iMC の標準装備）のジャイロ |
| `linear_acceleration`（x, y, z） | float64 | m/s² | センサの座標での加速度（重力を含む比力。静止時に上向き +9.81） | IMU+（iMC の標準装備）の加速度計 |
| `header` | std_msgs/Header | s | 物理の時刻。`frame_id` は空 | — |
| 各 `covariance` | float64 × 9 | — | 書いていない（0） | センサの仕様から与える |

**publishするデータの例**

```yaml
header:
  stamp:
    sec: 60
    nanosec: 819998640
  frame_id: ''
orientation:
  x: -0.003621647832915187
  y: -0.006335276644676924
  z: -0.0008690619142726064
  w: 0.9999729990959167
orientation_covariance: [0.0, …]  # 9 個すべて 0
angular_velocity:
  x: 0.020899930968880653
  y: 0.03785015270113945
  z: 0.00021013821242377162
angular_velocity_covariance: [0.0, …]  # 9 個すべて 0
linear_acceleration:
  x: -0.9789620637893677
  y: -0.018056493252515793
  z: 7.290700435638428
linear_acceleration_covariance: [0.0, …]  # 9 個すべて 0
```

**イメージ図**
![upper_body_rotのイメージ](images/upper_body_rot/upper_body_rot_model.png)

### 1.5 `/d37pxi_24/main_fluid_pressure`

lift・tilt・angle の各シリンダのメイン圧（作動油の回路の圧力）。シリンダの力（`*_joint_effort`）を受圧面積で割った値で、OperaSim-AGX-TAI で計算を足した（本家では常に 0）。

- 計算：圧力 = |拘束の軸の力| ÷ 受圧面積（本家の `HydraulicActuator` の式）。軸の力は joint_states の effort と同じ値（可動範囲の止めに当たっていないとき）。
- 力の向きで、effort > 0 なら偶数番（ヘッド側の面積 π/4·D² で割る）、effort < 0 なら奇数番（ロッド側の面積 π/4·(D² − d²) で割る）に入り、もう一方は 0。effort の正負がシリンダを押す向きか引く向きかは確かめていない。
- 寸法はシーンの値（本家の既定 D = 0.1 m・d = 0.05 m）で、D37PXi-24 の寸法ではない。圧力の大きさに実機の意味はない。
- 各要素の `header.frame_id` に下の名前が入る（名前は本家のまま）。bull_ope は 6 個とも同じ名前の列で記録する。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `array[0].fluid_pressure`（`lift_up_main_pressure`） | float64 | Pa | lift のシリンダのヘッド側の圧力。effort > 0 のときだけ値が入る | シリンダのヘッド側の室に圧力センサを付ける【推】 |
| `array[1].fluid_pressure`（`lift_down_main_pressure`） | float64 | Pa | lift のシリンダのロッド側の圧力。effort < 0 のときだけ値が入る | シリンダのロッド側の室に圧力センサを付ける【推】 |
| `array[2].fluid_pressure`（`tilt_forward_main_pressure`） | float64 | Pa | tilt のシリンダのヘッド側の圧力。effort > 0 のときだけ値が入る | シリンダのヘッド側の室に圧力センサを付ける【推】 |
| `array[3].fluid_pressure`（`tilt_back_main_pressure`） | float64 | Pa | tilt のシリンダのロッド側の圧力。effort < 0 のときだけ値が入る | シリンダのロッド側の室に圧力センサを付ける【推】 |
| `array[4].fluid_pressure`（`angle_right_main_pressure`） | float64 | Pa | angle（右）のシリンダのヘッド側の圧力。effort > 0 のときだけ値が入る | シリンダのヘッド側の室に圧力センサを付ける【推】 |
| `array[5].fluid_pressure`（`angle_left_main_pressure`） | float64 | Pa | angle（右）のシリンダのロッド側の圧力。effort < 0 のときだけ値が入る | シリンダのロッド側の室に圧力センサを付ける【推】 |

**publishするデータの例**（止まっているとき。6 個のうち最初の 2 個）

```yaml
array:
- header:
    stamp:
      sec: 68
      nanosec: 59998478
    frame_id: lift_up_main_pressure
  fluid_pressure: 0.0
  variance: 0.0
- header:
    stamp:
      sec: 68
      nanosec: 59998478
    frame_id: lift_down_main_pressure
  fluid_pressure: 6204703.018005907
  variance: 0.0
```

### 1.6 `/d37pxi_24/pilot_fluid_pressure`

**常に 0**。各シリンダのパイロット圧（操作の指令の圧力）の枠だけがあり、値は計算していない（本家のまま）。本家の `HydraulicActuator` にはメイン圧 × 0.2 で求める式があるが、負荷の力で決まる値になり、指令の圧力という意味と合わないので使っていない。シミュレーションでは指令（`blade_cmd`）がこれに当たる。各要素の `header.frame_id` に下の名前が入る。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `array[0].fluid_pressure`（`lift_up_pilot_pressure`） | float64 | Pa | lift up のパイロット（操作の指令の圧力）の油圧 | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 |
| `array[1].fluid_pressure`（`lift_down_pilot_pressure`） | float64 | Pa | lift down のパイロット（操作の指令の圧力）の油圧 | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 |
| `array[2].fluid_pressure`（`tilt_forward_pilot_pressure`） | float64 | Pa | tilt forward のパイロット（操作の指令の圧力）の油圧 | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 |
| `array[3].fluid_pressure`（`tilt_back_pilot_pressure`） | float64 | Pa | tilt back のパイロット（操作の指令の圧力）の油圧 | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 |
| `array[4].fluid_pressure`（`angle_right_pilot_pressure`） | float64 | Pa | angle right のパイロット（操作の指令の圧力）の油圧 | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 |
| `array[5].fluid_pressure`（`angle_left_pilot_pressure`） | float64 | Pa | angle left のパイロット（操作の指令の圧力）の油圧 | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 |

**publishするデータの例**（6 個のうち最初の 1 個）

```yaml
array:
- header:
    stamp:
      sec: 68
      nanosec: 59998478
    frame_id: lift_up_pilot_pressure
  fluid_pressure: 0.0
  variance: 0.0
```

## 2. publish：`/clock`

シミュレーション専用。

| 名称 | データ型 | 単位 | 物理的意味 | 実機で取得可能か |
| --- | --- | --- | --- | --- |
| `sec`・`nanosec` | int32・uint32 | s・ns | シミュレーション時刻（Unity のフレームの時刻 `Time.timeAsDouble`）。ROS 側のノードは `use_sim_time` でこれを時刻にする | 実機では実時間（システムの時刻・GNSS の時刻）を使うので不要 |

型について：`RegisterPublisher<ClockMsg>("clock")` で `rosgraph_msgs/Clock` として登録しているが、実際に送るのは `builtin_interfaces/Time`（`TimeMsg`）。`Clock` は `Time` を 1 つ持つだけなので、送られるバイト列は同じになり、ROS 側は `Clock` として正しく受け取れている（本家のまま）。

**例**（走行中の 1 通。dirt_1、深さ 12 cm・0.5 m/s、走り出して約 3 s 後）

```yaml
clock:
  sec: 60
  nanosec: 838458185
```

## 3. subscribe：ブルドーザ（`/d37pxi_24/*`）

購読はどれも `useTimeCorrectedValues = 0` で、Unity は**最後に受け取ったメッセージ**を、新しいメッセージが来るまで毎ステップ使い続ける（`MessageSubscriptionHandler`）。このため、ROS 側が止まると最後の指令のまま動き続ける。T83a3 で `CommandWatchdog` を足し、走行・排土板の速度の指令が 0 でないのに 0.5 s（シミュレーション時刻）来なければ 0 にする（ログに `[CommandWatchdog] TRIPPED`）。bull_ope は 0.05 s ごとに指令を送り、終わるときは必ず 0 を送る（`bull_ope/ros/shutdown.py`）。

### 3.1 `/d37pxi_24/cmd_vel`（`geometry_msgs/Twist`）

`BulldozerInput` の `Movement Control Type` が `Twist Command`（シーンの設定）のときに使われる。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか |
| --- | --- | --- | --- | --- | --- | --- |
| `linear.x` | float64 | m/s | 車体の前進の速さの指令（後退は負） | `SimInterface.send_vel(v)`。エピソードの `operation()` が返す速さ（推定の作業では一定）を 0.05 s ごとに送る | `TrackTwistCommandConvertor.SetCommand`：±3 m/s で切り、vw の制限（`RadialRatio`）をかけ、左右のスプロケットの角速度 (v ∓ W/2·ω)/(r + 0.07 m) にして、スプロケットのヒンジの目標速度にする（W は左右のスプロケットの距離、r はスプロケットの半径） | 走行の速さの指令。D37PXi-24 は HST（油圧の走行）で、電子制御の走行レバー（PCCS）の倒し量がポンプ・モータの指令になる【推】。自動で走らせるには、この指令を外から入れるか、GNSS の速さで外側の制御をする【推】 |
| `angular.z` | float64 | rad/s | 車体の旋回の角速度の指令（左旋回が正） | `send_vel(v, w)` の w（直進のエピソードでは 0） | ±5°/s（0.0873 rad/s）で切り、上と同じ式で左右の差にする | 左右の履帯の速さの差（ステアリングの指令）【推】 |
| `linear.y`・`linear.z`・`angular.x`・`angular.y` | float64 | — | 使われない | 0 を送る | 使われない（`CommandWatchdog` が「動いているか」の判定にだけ使う） | — |

**例**（走行中の 1 通。dirt_1、深さ 12 cm・0.5 m/s、走り出して約 3 s 後。bull_ope が送ったもの）

```yaml
linear:
  x: 0.5
  y: 0.0
  z: 0.0
angular:
  x: 0.0
  y: 0.0
  z: 0.0
```

### 3.2 `/d37pxi_24/blade_cmd`（`com3_msgs/JointCmd`）

`joint_name` は読まず、配列の**順番** [0] lift・[1] tilt・[2] angle で読む。ROS 側は必ず 3 要素で送る。値はリンクの角度（またはその速度）で与え、Unity がシリンダの伸び（またはその速度・力）に換算してから拘束に入れる（`Blade*ToCylinderLengthConvertor`）。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか |
| --- | --- | --- | --- | --- | --- | --- |
| `control_type` | uint8 | − | 指令の種類：0 位置・1 速度・2 力 | 1（速度）に固定 | `ResolveControlType`。範囲外は位置として扱う | —（指令の方法の選択） |
| `velocity[0]` | float64 | rad/s | リフトのリンクの角速度の指令（**正で下げる**） | `send_lift_velocity(C.LIFT_SIGN · u)`。u = clip(3.0 × (目標の刃先の高さ − `edge_z`), ±0.1)、`LIFT_SIGN` = −1。lowering・running・raising で刃先の高さを P 制御する | `CalculateCylinderRodTelescopingVelocity` でシリンダの伸びの速さにし、リフトの拘束の目標速度にする。刃先の高さ（読み込み直しの直後からの変化）が +0.8 m 以上で上げる指令・−0.38 m 以下で下げる指令を 0 にする | リフトの操作（上げ下げの速さ）。作業機レバーの操作に当たる。iMC は排土板を自動で上げ下げするので、リフトシリンダの弁（EPC 弁など）を電子的に指令していると思われる【推】 |
| `velocity[1]` | float64 | rad/s | チルトの角速度の指令 | 0 | 同様にチルトシリンダの速さにする。刃の両端の高さの差が ±0.435 m を超える向きは 0 | チルトの操作。作業機レバーの操作に当たる。iMC は排土板を自動で上げ下げするので、リフトシリンダの弁（EPC 弁など）を電子的に指令していると思われる【推】 |
| `velocity[2]` | float64 | rad/s | アングルの角速度の指令 | 0 | 左右のアングルシリンダに逆向きの速さで入れる。±24° を超える向きは 0 | アングルの操作（PAT の排土板）【推】 |
| `position[0..2]` | float64 | rad | 位置の指令（`control_type` 0 のとき）：リンクの角度 | 0（使わない） | 0.5 rad/s で目標へ近づけながら、シリンダの伸びの位置にする（同じ制限） | 排土板の高さ・角度の目標（iMC の設計面に沿う制御に当たる）【推】 |
| `effort[0..2]` | float64 | N【推】 | 力の指令（`control_type` 2 のとき） | 0（使わない） | `CalculateCylinderRodTelescopingForce` でシリンダの力にして拘束に入れる | シリンダの圧力の指令（実機では普通は使わない）【推】 |
| `joint_name` | string[] | − | 参考の名前 `[lift_joint, tilt_joint, angle_joint]` | 固定 | 使われない | — |

**例**（走行中の 1 通。dirt_1、深さ 12 cm・0.5 m/s、走り出して約 3 s 後。bull_ope が送ったもの）

```yaml
joint_name: ['lift_joint', 'tilt_joint', 'angle_joint']
control_type: 1
position: [0.0, 0.0, 0.0]
velocity: [0.015533730983734118, 0.0, 0.0]
effort: [0.0, 0.0, 0.0]
```

### 3.3 `/d37pxi_24/track_cmd`・`/d37pxi_24/track_volume_cmd`・`/d37pxi_24/emg_stop_cmd`

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか |
| --- | --- | --- | --- | --- | --- | --- |
| `track_cmd` の `position`・`velocity`・`effort` の [0] 右・[1] 左 | float64 | rad・rad/s・N·m | 左右のスプロケットへの直接の指令 | 送らない | `Movement Control Type` が `Actuator Command` のときだけ使う。このシーンは `Twist Command` なので使われない（速度は 8.5 km/h に当たる角速度で切る） | 左右の走行モータへの直接の指令【推】 |
| `track_volume_cmd`（JointCmd、2 要素） | float64 | — | レバーの倒し量の指令（本家の想定） | 送らない | 購読はするが、どこでも使われない（`Volume Command` の処理が空） | 走行レバーの倒し量【推】 |
| `emg_stop_cmd` の `data` | bool | − | 非常停止 | 送らない | true の間、排土板と左右のスプロケットのすべての拘束を、その時点の位置で止める（位置の指令に切り替える） | 非常停止のスイッチ・遠隔の停止の信号 |

**例**：なし（bull_ope は送らないので、走行中にも受信されなかった）。
