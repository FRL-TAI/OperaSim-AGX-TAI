# 本家（OperaSim-AGX）のトピック

本家の OperaSim-AGX のスクリプトが出す（受ける）トピック。`d37pxi_24`（ブルドーザ）と `ROS/WorldClock` の GameObject に付いている。

座標系・時刻、表の列の意味（「実機で取得可能か」の書き方）は [README.md](README.md) を参照。

## 1. publish：ブルドーザ（`/d37pxi_24/*`）

### 1.1 `/d37pxi_24/joint_states`

`name` = `[lift_joint, tilt_joint, angle_joint, right_track, left_track]`。値は AGX の拘束（`ConstraintControl`）から読む：位置 `getAngle()`、速度 `getCurrentSpeed()`、力 ＝ 拘束のロック・目標速度のコントローラの `getCurrentForce()` の和。排土板の 3 つは**油圧シリンダの直動の拘束**（ロッドの伸び）、履帯の 2 つは**スプロケットのヒンジ**。`header.stamp` は物理の時刻、`frame_id` は空。bull_ope は `<name>_pos`・`_vel`・`_effort` の列で記録する。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `lift_joint` の position | float64 | m | 排土板を上げ下げするシリンダ（`bladeLift`）のロッドの伸び（初期位置からの変位） | `ConstraintControl.CurrentPosition`（直動の拘束の `getAngle()`） | ストロークセンサ付きシリンダ（iMC の標準装備） | `/d37pxi_24/joint_states` |
| `lift_joint` の velocity | float64 | m/s | リフトシリンダの伸びの速さ | `ConstraintControl.CurrentSpeed` | ストロークセンサ付きシリンダ（iMC の標準装備）の値を時間で微分する | `/d37pxi_24/joint_states` |
| `lift_joint` の effort | float64 | N | リフトシリンダが出している力（拘束を保つのに要った力） | `ConstraintControl.CurrentForce`（`setEnableComputeForces(true)`） | シリンダの両室（ヘッド側・ロッド側）に圧力センサを付け、p_head·A_head − p_rod·A_rod で求める。iMC の公表された装備に圧力センサはない（排土板の負荷を自動で制御する機能があるので、何らかの負荷の計測はあると思われる）【推】 | `/d37pxi_24/joint_states` |
| `tilt_joint` の position | float64 | m | 排土板の左右の傾き（チルト）のシリンダ（`bladeTilt`）のロッドの伸び（初期位置からの変位） | `ConstraintControl.CurrentPosition`（直動の拘束の `getAngle()`） | ストロークセンサ付きシリンダ（iMC の標準装備） | `/d37pxi_24/joint_states` |
| `tilt_joint` の velocity | float64 | m/s | チルトシリンダの伸びの速さ | `ConstraintControl.CurrentSpeed` | ストロークセンサ付きシリンダ（iMC の標準装備）の値を時間で微分する | `/d37pxi_24/joint_states` |
| `tilt_joint` の effort | float64 | N | チルトシリンダが出している力（拘束を保つのに要った力） | `ConstraintControl.CurrentForce`（`setEnableComputeForces(true)`） | シリンダの両室（ヘッド側・ロッド側）に圧力センサを付け、p_head·A_head − p_rod·A_rod で求める。iMC の公表された装備に圧力センサはない（排土板の負荷を自動で制御する機能があるので、何らかの負荷の計測はあると思われる）【推】 | `/d37pxi_24/joint_states` |
| `angle_joint` の position | float64 | m | 排土板の左右の向き（アングル）の右のシリンダ（`bladeAngleRight`。左は逆向きに同じ量）のロッドの伸び（初期位置からの変位） | `ConstraintControl.CurrentPosition`（直動の拘束の `getAngle()`） | アングルシリンダのストロークセンサ（D37PXi-24 の排土板は PAT。アングルにストロークセンサが付くかは未確認【推】） | `/d37pxi_24/joint_states` |
| `angle_joint` の velocity | float64 | m/s | アングルシリンダ（右）の伸びの速さ | `ConstraintControl.CurrentSpeed` | アングルシリンダのストロークセンサ（D37PXi-24 の排土板は PAT。アングルにストロークセンサが付くかは未確認【推】）の値を時間で微分する | `/d37pxi_24/joint_states` |
| `angle_joint` の effort | float64 | N | アングルシリンダ（右）が出している力（拘束を保つのに要った力） | `ConstraintControl.CurrentForce`（`setEnableComputeForces(true)`） | シリンダの両室（ヘッド側・ロッド側）に圧力センサを付け、p_head·A_head − p_rod·A_rod で求める。iMC の公表された装備に圧力センサはない（排土板の負荷を自動で制御する機能があるので、何らかの負荷の計測はあると思われる）【推】 | `/d37pxi_24/joint_states` |
| `right_track` の position | float64 | rad | 右のスプロケットの回転角（累積） | スプロケットのヒンジの `getAngle()` | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】を積分する | `/d37pxi_24/joint_states` |
| `right_track` の velocity | float64 | rad/s | 右のスプロケットの角速度 | `getCurrentSpeed()` | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】 | `/d37pxi_24/joint_states` |
| `right_track` の effort | float64 | N·m | 右のスプロケットを回すトルク（走行の駆動力 ÷ スプロケットの半径に当たる） | 目標速度のコントローラの `getCurrentForce()` | HST の回路の圧力センサ × 走行モータの押しのけ容積 ÷ 2π（× 減速比）、または駆動軸のトルク計【推】 | `/d37pxi_24/joint_states` |
| `left_track` の position | float64 | rad | 左のスプロケットの回転角（累積） | スプロケットのヒンジの `getAngle()` | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】を積分する | `/d37pxi_24/joint_states` |
| `left_track` の velocity | float64 | rad/s | 左のスプロケットの角速度 | `getCurrentSpeed()` | 走行モータ（HST）の回転数センサ、またはスプロケットの回転のパルス。HST の制御のため回転数は測っていると思われるが、取り出せるかは未確認【推】 | `/d37pxi_24/joint_states` |
| `left_track` の effort | float64 | N·m | 左のスプロケットを回すトルク（走行の駆動力 ÷ スプロケットの半径に当たる） | 目標速度のコントローラの `getCurrentForce()` | HST の回路の圧力センサ × 走行モータの押しのけ容積 ÷ 2π（× 減速比）、または駆動軸のトルク計【推】 | `/d37pxi_24/joint_states` |

### 1.2 `/d37pxi_24/global_pose`

機体の位置と姿勢（真値）。`twist` は書いていないので**常に 0**（速度は bull_ope が位置の変化から計算する。WS-Bulldozer の記録の `vx`〜`v_lateral`）。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `pose.pose.position.x` | float64 | m | 機体の位置の前後の座標（ワールド、FLU の並び） | `BulldozerJoints` の子の最初の `AGXUnity.Model.Track` の GameObject の `transform.position` を `To<FLU>()` | GNSS（キャブ上のアンテナ、RTK）＋ IMU+ で機体の位置・向きを求める（iMC の標準装備）。アンテナの位置から、この値と同じ基準点（履帯の GameObject の原点）への換算が要る | `/d37pxi_24/global_pose` |
| `pose.pose.position.y` | float64 | m | 機体の位置の左右の座標（ワールド、FLU の並び） | `BulldozerJoints` の子の最初の `AGXUnity.Model.Track` の GameObject の `transform.position` を `To<FLU>()` | GNSS（キャブ上のアンテナ、RTK）＋ IMU+ で機体の位置・向きを求める（iMC の標準装備）。アンテナの位置から、この値と同じ基準点（履帯の GameObject の原点）への換算が要る | `/d37pxi_24/global_pose` |
| `pose.pose.position.z` | float64 | m | 機体の位置の高さの座標（ワールド、FLU の並び） | `BulldozerJoints` の子の最初の `AGXUnity.Model.Track` の GameObject の `transform.position` を `To<FLU>()` | GNSS（キャブ上のアンテナ、RTK）＋ IMU+ で機体の位置・向きを求める（iMC の標準装備）。アンテナの位置から、この値と同じ基準点（履帯の GameObject の原点）への換算が要る | `/d37pxi_24/global_pose` |
| `pose.pose.orientation`（x, y, z, w） | float64 × 4 | −（単位四元数） | 機体の姿勢。bull_ope は roll・pitch・yaw [rad] にして記録する | 同じ GameObject の `transform.rotation` を `To<FLU>()` | IMU+ の姿勢（ロール・ピッチ）と GNSS の向き（ヨー）（iMC の標準装備） | `/d37pxi_24/global_pose` |
| `header.stamp` | builtin_interfaces/Time | s | 物理の時刻 | `Time.fixedTimeAsDouble` | 実機の時刻 | `/d37pxi_24/global_pose` |
| `header.frame_id`・`child_frame_id` | string | − | `world`・`d37pxi_24_tf/base_link` | 固定の文字列 | —（座標系の名前） | `/d37pxi_24/global_pose` |
| `twist`（6 成分）・`covariance` | float64 | — | 書いていない（常に 0） | — | GNSS の速度（ドップラー）・IMU で取れる | `/d37pxi_24/global_pose` |

### 1.3 `/d37pxi_24/odom_pose`

スプロケットの角速度から推測航法で積分した位置。半径 0.42 m・トレッド 2.0 m・旋回の係数 0.522 はシーンとコードの固定値で、今の機体の寸法に合わせていない。滑りを考えない。bull_ope は使わない。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `pose.pose.position.x`・`.y` | float64 | m | 開始時を原点とした平面の位置（推測航法） | v = (ω_R + ω_L)·0.42/2 を yaw の向きに積分 | 走行モータの回転数（走行モータ（HST）の回転数センサ）を同じ式で積分する【推】。滑りの分だけずれる | `/d37pxi_24/odom_pose` |
| `pose.pose.orientation` | float64 × 4 | − | yaw だけの姿勢 | ω = (v_R − v_L)/2.0 × 0.522 を積分 | 走行モータの回転数（走行モータ（HST）の回転数センサ）を同じ式で積分する【推】。滑りの分だけずれる | `/d37pxi_24/odom_pose` |
| `pose.pose.position.z`・`twist` | float64 | — | 書いていない（常に 0） | — | — | `/d37pxi_24/odom_pose` |

### 1.4 `/d37pxi_24/upper_body_rot`

`body_link` に付いた AWSIM の `ImuSensor`（物理の各ステップで計算）の値。bull_ope は使わない（姿勢は `global_pose` から取る）。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `orientation` | float64 × 4 | − | センサの姿勢（ワールドに対する。積分ではなく真値） | `ImuSensor` の `transform.rotation` を `To<FLU>()` | IMU+（iMC の標準装備）の姿勢の推定値 | `/d37pxi_24/upper_body_rot` |
| `angular_velocity`（x, y, z） | float64 | rad/s | センサの座標での角速度 | `ImuSensor` の出力（剛体の角速度をセンサの座標に直したもの）を `To<FLU>()` | IMU+（iMC の標準装備）のジャイロ | `/d37pxi_24/upper_body_rot` |
| `linear_acceleration`（x, y, z） | float64 | m/s² | センサの座標での加速度（重力を含む比力。静止時に上向き +9.81） | `ImuSensor` の出力（速度の差分 ＋ 重力）の符号を反転して `To<FLU>()` | IMU+（iMC の標準装備）の加速度計 | `/d37pxi_24/upper_body_rot` |
| `header` | std_msgs/Header | s | 物理の時刻。`frame_id` は空 | `Time.fixedTimeAsDouble` | — | `/d37pxi_24/upper_body_rot` |
| 各 `covariance` | float64 × 9 | — | 書いていない（0） | — | センサの仕様から与える | `/d37pxi_24/upper_body_rot` |

### 1.5 `/d37pxi_24/main_fluid_pressure`・`/d37pxi_24/pilot_fluid_pressure`

**常に 0**。`BulldozerFluid` の圧力の配列（`FluidPressure` の構造体）はどこからも書かれず、既定値の 0 のまま送られる（OperaSim-AGX の本家のまま。油圧の回路はモデルにない）。各要素の `header.frame_id` に下の名前が入る。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `array[0].fluid_pressure`（`lift_up_main_pressure`） | float64 | Pa | lift up のメイン（作動油の回路）の油圧 | なし（常に 0） | 各シリンダの回路に圧力センサを付ける。シリンダの力（`*_joint_effort`）を求めるのにも使う【推】 | `/d37pxi_24/main_fluid_pressure` |
| `array[1].fluid_pressure`（`lift_down_main_pressure`） | float64 | Pa | lift down のメイン（作動油の回路）の油圧 | なし（常に 0） | 各シリンダの回路に圧力センサを付ける。シリンダの力（`*_joint_effort`）を求めるのにも使う【推】 | `/d37pxi_24/main_fluid_pressure` |
| `array[2].fluid_pressure`（`tilt_forward_main_pressure`） | float64 | Pa | tilt forward のメイン（作動油の回路）の油圧 | なし（常に 0） | 各シリンダの回路に圧力センサを付ける。シリンダの力（`*_joint_effort`）を求めるのにも使う【推】 | `/d37pxi_24/main_fluid_pressure` |
| `array[3].fluid_pressure`（`tilt_back_main_pressure`） | float64 | Pa | tilt back のメイン（作動油の回路）の油圧 | なし（常に 0） | 各シリンダの回路に圧力センサを付ける。シリンダの力（`*_joint_effort`）を求めるのにも使う【推】 | `/d37pxi_24/main_fluid_pressure` |
| `array[4].fluid_pressure`（`angle_right_main_pressure`） | float64 | Pa | angle right のメイン（作動油の回路）の油圧 | なし（常に 0） | 各シリンダの回路に圧力センサを付ける。シリンダの力（`*_joint_effort`）を求めるのにも使う【推】 | `/d37pxi_24/main_fluid_pressure` |
| `array[5].fluid_pressure`（`angle_left_main_pressure`） | float64 | Pa | angle left のメイン（作動油の回路）の油圧 | なし（常に 0） | 各シリンダの回路に圧力センサを付ける。シリンダの力（`*_joint_effort`）を求めるのにも使う【推】 | `/d37pxi_24/main_fluid_pressure` |
| `array[0].fluid_pressure`（`lift_up_pilot_pressure`） | float64 | Pa | lift up のパイロット（操作の指令の圧力）の油圧 | なし（常に 0） | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 | `/d37pxi_24/pilot_fluid_pressure` |
| `array[1].fluid_pressure`（`lift_down_pilot_pressure`） | float64 | Pa | lift down のパイロット（操作の指令の圧力）の油圧 | なし（常に 0） | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 | `/d37pxi_24/pilot_fluid_pressure` |
| `array[2].fluid_pressure`（`tilt_forward_pilot_pressure`） | float64 | Pa | tilt forward のパイロット（操作の指令の圧力）の油圧 | なし（常に 0） | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 | `/d37pxi_24/pilot_fluid_pressure` |
| `array[3].fluid_pressure`（`tilt_back_pilot_pressure`） | float64 | Pa | tilt back のパイロット（操作の指令の圧力）の油圧 | なし（常に 0） | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 | `/d37pxi_24/pilot_fluid_pressure` |
| `array[4].fluid_pressure`（`angle_right_pilot_pressure`） | float64 | Pa | angle right のパイロット（操作の指令の圧力）の油圧 | なし（常に 0） | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 | `/d37pxi_24/pilot_fluid_pressure` |
| `array[5].fluid_pressure`（`angle_left_pilot_pressure`） | float64 | Pa | angle left のパイロット（操作の指令の圧力）の油圧 | なし（常に 0） | PPC 弁のパイロット圧のセンサ、または電子制御（EPC）の指令の値。オペレータ・iMC の操作の量に当たる【推】 | `/d37pxi_24/pilot_fluid_pressure` |

## 2. publish：`/clock`

シミュレーション専用。

| 名称 | データ型 | 単位 | 物理的意味 | 取得経路 | 実機で取得可能か | topic 名 |
| --- | --- | --- | --- | --- | --- | --- |
| `sec`・`nanosec` | int32・uint32 | s・ns | シミュレーション時刻（Unity のフレームの時刻 `Time.timeAsDouble`）。ROS 側のノードは `use_sim_time` でこれを時刻にする | `ROSClockPublisher`（100 Hz 以下、`Update` ごと） | 実機では実時間（システムの時刻・GNSS の時刻）を使うので不要 | `/clock` |

型について：`RegisterPublisher<ClockMsg>("clock")` で `rosgraph_msgs/Clock` として登録しているが、実際に送るのは `builtin_interfaces/Time`（`TimeMsg`）。`Clock` は `Time` を 1 つ持つだけなので、送られるバイト列は同じになり、ROS 側は `Clock` として正しく受け取れている（本家のまま）。

## 3. subscribe：ブルドーザ（`/d37pxi_24/*`）

購読はどれも `useTimeCorrectedValues = 0` で、Unity は**最後に受け取ったメッセージ**を、新しいメッセージが来るまで毎ステップ使い続ける（`MessageSubscriptionHandler`）。このため、ROS 側が止まると最後の指令のまま動き続ける。T83a3 で `CommandWatchdog` を足し、走行・排土板の速度の指令が 0 でないのに 0.5 s（シミュレーション時刻）来なければ 0 にする（ログに `[CommandWatchdog] TRIPPED`）。bull_ope は 0.05 s ごとに指令を送り、終わるときは必ず 0 を送る（`bull_ope/ros/shutdown.py`）。

### 3.1 `/d37pxi_24/cmd_vel`（`geometry_msgs/Twist`）

`BulldozerInput` の `Movement Control Type` が `Twist Command`（シーンの設定）のときに使われる。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか | topic 名 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `linear.x` | float64 | m/s | 車体の前進の速さの指令（後退は負） | `SimInterface.send_vel(v)`。エピソードの `operation()` が返す速さ（推定の作業では一定）を 0.05 s ごとに送る | `TrackTwistCommandConvertor.SetCommand`：±3 m/s で切り、vw の制限（`RadialRatio`）をかけ、左右のスプロケットの角速度 (v ∓ W/2·ω)/(r + 0.07 m) にして、スプロケットのヒンジの目標速度にする（W は左右のスプロケットの距離、r はスプロケットの半径） | 走行の速さの指令。D37PXi-24 は HST（油圧の走行）で、電子制御の走行レバー（PCCS）の倒し量がポンプ・モータの指令になる【推】。自動で走らせるには、この指令を外から入れるか、GNSS の速さで外側の制御をする【推】 | `/d37pxi_24/cmd_vel` |
| `angular.z` | float64 | rad/s | 車体の旋回の角速度の指令（左旋回が正） | `send_vel(v, w)` の w（直進のエピソードでは 0） | ±5°/s（0.0873 rad/s）で切り、上と同じ式で左右の差にする | 左右の履帯の速さの差（ステアリングの指令）【推】 | `/d37pxi_24/cmd_vel` |
| `linear.y`・`linear.z`・`angular.x`・`angular.y` | float64 | — | 使われない | 0 を送る | 使われない（`CommandWatchdog` が「動いているか」の判定にだけ使う） | — | `/d37pxi_24/cmd_vel` |

### 3.2 `/d37pxi_24/blade_cmd`（`com3_msgs/JointCmd`）

`joint_name` は読まず、配列の**順番** [0] lift・[1] tilt・[2] angle で読む。ROS 側は必ず 3 要素で送る。値はリンクの角度（またはその速度）で与え、Unity がシリンダの伸び（またはその速度・力）に換算してから拘束に入れる（`Blade*ToCylinderLengthConvertor`）。

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか | topic 名 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `control_type` | uint8 | − | 指令の種類：0 位置・1 速度・2 力 | 1（速度）に固定 | `ResolveControlType`。範囲外は位置として扱う | —（指令の方法の選択） | `/d37pxi_24/blade_cmd` |
| `velocity[0]` | float64 | rad/s | リフトのリンクの角速度の指令（**正で下げる**） | `send_lift_velocity(C.LIFT_SIGN · u)`。u = clip(3.0 × (目標の刃先の高さ − `edge_z`), ±0.1)、`LIFT_SIGN` = −1。lowering・running・raising で刃先の高さを P 制御する | `CalculateCylinderRodTelescopingVelocity` でシリンダの伸びの速さにし、リフトの拘束の目標速度にする。刃先の高さ（読み込み直しの直後からの変化）が +0.8 m 以上で上げる指令・−0.38 m 以下で下げる指令を 0 にする | リフトの操作（上げ下げの速さ）。作業機レバーの操作に当たる。iMC は排土板を自動で上げ下げするので、リフトシリンダの弁（EPC 弁など）を電子的に指令していると思われる【推】 | `/d37pxi_24/blade_cmd` |
| `velocity[1]` | float64 | rad/s | チルトの角速度の指令 | 0 | 同様にチルトシリンダの速さにする。刃の両端の高さの差が ±0.435 m を超える向きは 0 | チルトの操作。作業機レバーの操作に当たる。iMC は排土板を自動で上げ下げするので、リフトシリンダの弁（EPC 弁など）を電子的に指令していると思われる【推】 | `/d37pxi_24/blade_cmd` |
| `velocity[2]` | float64 | rad/s | アングルの角速度の指令 | 0 | 左右のアングルシリンダに逆向きの速さで入れる。±24° を超える向きは 0 | アングルの操作（PAT の排土板）【推】 | `/d37pxi_24/blade_cmd` |
| `position[0..2]` | float64 | rad | 位置の指令（`control_type` 0 のとき）：リンクの角度 | 0（使わない） | 0.5 rad/s で目標へ近づけながら、シリンダの伸びの位置にする（同じ制限） | 排土板の高さ・角度の目標（iMC の設計面に沿う制御に当たる）【推】 | `/d37pxi_24/blade_cmd` |
| `effort[0..2]` | float64 | N【推】 | 力の指令（`control_type` 2 のとき） | 0（使わない） | `CalculateCylinderRodTelescopingForce` でシリンダの力にして拘束に入れる | シリンダの圧力の指令（実機では普通は使わない）【推】 | `/d37pxi_24/blade_cmd` |
| `joint_name` | string[] | − | 参考の名前 `[lift_joint, tilt_joint, angle_joint]` | 固定 | 使われない | — | `/d37pxi_24/blade_cmd` |

### 3.3 `/d37pxi_24/track_cmd`・`/d37pxi_24/track_volume_cmd`・`/d37pxi_24/emg_stop_cmd`

| 名称 | データ型 | 単位 | 物理的意味 | ROS 側での作り方 | Unity 側での使われ方 | 実機で何に当たるか | topic 名 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `track_cmd` の `position`・`velocity`・`effort` の [0] 右・[1] 左 | float64 | rad・rad/s・N·m | 左右のスプロケットへの直接の指令 | 送らない | `Movement Control Type` が `Actuator Command` のときだけ使う。このシーンは `Twist Command` なので使われない（速度は 8.5 km/h に当たる角速度で切る） | 左右の走行モータへの直接の指令【推】 | `/d37pxi_24/track_cmd` |
| `track_volume_cmd`（JointCmd、2 要素） | float64 | — | レバーの倒し量の指令（本家の想定） | 送らない | 購読はするが、どこでも使われない（`Volume Command` の処理が空） | 走行レバーの倒し量【推】 | `/d37pxi_24/track_volume_cmd` |
| `emg_stop_cmd` の `data` | bool | − | 非常停止 | 送らない | true の間、排土板と左右のスプロケットのすべての拘束を、その時点の位置で止める（位置の指令に切り替える） | 非常停止のスイッチ・遠隔の停止の信号 | `/d37pxi_24/emg_stop_cmd` |
