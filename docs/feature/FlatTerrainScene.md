# FlatTerrainScene：研究用のシーン（平らな地面）

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| シーン | `Assets/Research/SoilAdaptiveControl/Scenes/FlatTerrainScene.unity` |
| 地形のデータ | `Assets/Research/SoilAdaptiveControl/Terrain/FlatTerrainData.asset`（OperaSim の `FlatTerrainData` を複製したもの） |
| 対になる ROS2 側 | `ws-bulldozer` リポジトリの `bull_ope` パッケージ（[docs/bull_ope/README.md](https://github.com/FRL-TAI/WS-Bulldozer/blob/main/docs/bull_ope/README.md)） |


## 2. 目的
土質適応型の自動制御の研究（土質パラメータ推定の学習データの収集と、実験）に使う、平らな地面のシーン。

- 切削深さを「元の地面の高さ − 刃先の高さ」で求めるため、ブルドーザの前方に平らな地面を用意する。
- 自作のコンポーネントは、用途ごとの 5 つの GameObject（`SimControl`・`MachineSensors`・`SimTruth`・`Overlay`・`Diagnostics`）に分けて付ける（§3）。用途の GameObject は増やさず、新しいコンポーネントはこの 5 つのどれかに付ける。
- 毎エピソード、このシーンを読み込み直すことで、機体・地形・AGX の状態をすべて同じ初期状態に戻す（[SceneReloader](SceneReloader.md)）。


## 3. シーンの構成
自作の GameObject は、Hierarchy の見出し `------ RESEARCH ------` の下に置く。どれもシーンのルートにあり、子は持たない。

### 3.0 どこに付けるか（分け方）
GameObject は「何のためにあるか」で分け、配信・購読するトピックの名前空間とそろえる。研究の方針（推定器の入力は実機で計測できる量に限り、シミュレーションの真値は正解ラベルにだけ使う）が、Hierarchy で見て分かるようにするため。

| GameObject | 用途 | トピックの目安 | スクリプトの置き場所 |
| --- | --- | --- | --- |
| `SimControl` | シミュレーションの進め方（エピソード・読み込み直し）。物理やエピソードの状態を変える | `/sim/episode_cmd`・`/sim/episode_status` | `Scripts/Control/` |
| `MachineSensors` | 機体の観測。実機ではセンサ（またはその代わり）に当たる値 | `/d37pxi_24/*` | `Scripts/Sensors/` |
| `SimTruth` | シミュレーションでしか取れない真値。正解ラベル・検証用で、制御・推定の入力には使わない | `/sim/*_truth` | `Scripts/Truth/` |
| `Overlay` | Game ビューへの表示だけ。物理にも記録にも影響しない | `/estimation/*`（受けるだけ） | `Scripts/Overlay/` |
| `Diagnostics` | 検証・調査用。外しても収集・推定は動く。普段使わないものは無効にしておく | なし（Console・Editor.log に出す） | `Scripts/Diagnostics/` |

新しいコンポーネントは、次の順に問うて付ける先を決める。

1. 物理やエピソードを動かすか → `SimControl`
2. 実機でも取れる（取れるはずの）量を送るか → `MachineSensors`
3. シミュレーションの真値を送るか → `SimTruth`
4. 描くだけか → `Overlay`
5. どれでもない（調べるため）→ `Diagnostics`

GameObject に付けない共通の処理（`SoilSimUtils`・`PileVolume`）は `Scripts/Common/` に置く。

例外（シーンに保存されず、実行時に付く・作られるもの）：
- `CommandWatchdog`（`Scripts/Control/`）：`BulldozerInput` と組で働くので、読み込み直しのたびに `d37pxi_24` に自分で付く。
- `RosConnectionWatchdog`（`Scripts/Control/`）：ROS-TCP-Endpoint との接続の見張り。読み込み直しのたびに `SimControl` に自分で付く（T83b9 の U1）。接続のスレッドがない・エラーの状態・トピックの一覧の問い合わせ（1 s ごと）に答えが返らない（2 s）、のどれかが 5 s 続いたら、`ROSConnection.Disconnect()` を呼び、購読の「登録を送った」印が古い接続のスレッドの後始末で戻ってから `Connect()` を呼ぶ（`[RosConnectionWatchdog] reconnect n 回目: …`）。印が 3 s で戻らなければ（古いスレッドが止まっている）、シーンを読み込み直す（`[RosConnectionWatchdog] reload n 回目: …`）。すぐ `Connect()` すると購読が Endpoint に登録されないことが、T83b9 段3 で分かったため。起動・作り直しの直後 3 s は問い合わせない（接続ができた直後の登録と重ねないため）。ROS-TCP-Connector（パッケージ）は変えていない。つなぎ直しの直後に Unity から届くバイトの区切りがずれて Endpoint が接続を閉じると、Unity の受信のスレッドはそれに気づけず、Play をやり直すまで固まることがあったため。
- `ReloadDiagnostics`（`Scripts/Diagnostics/`）：Play の開始時に自分で GameObject を 1 つ作る（DontDestroyOnLoad、Hierarchy に出さない）。
- `MaterialReadout`（`Scripts/Diagnostics/`）：static のクラス。`SimEpisodeManager` から呼ばれ、AGX の設定を Console に出す。

### 3.1 SimControl
| コンポーネント | 役割 | 主な設定 |
| --- | --- | --- |
| [SimEpisodeManager](SimEpisodeManager.md) | `/sim/episode_cmd` の指令（setup / phase / reload）を処理し、`/sim/episode_status` に状態を配信 | Terrain、Shovel、Reference Frame |
| [SceneReloader](SceneReloader.md) | シーンの読み込み直し | 設定する欄はない |

### 3.2 MachineSensors
| コンポーネント | 役割 | 主な設定 |
| --- | --- | --- |
| [BladeStatePublisher](BladeStatePublisher.md) | 排土板の状態（力・刃先の位置・角度）を `/d37pxi_24/blade_state` に 50 Hz で配信 | Shovel（`blade_link`）、Reference Frame（`base_link`） |

`blade_state` の力の 4 成分（F_pen など）は AGX の中で分けた値で、実機では合計しか測れない（[custom_topics.md](../ros/custom_topics.md)）。トピックの名前空間が機体のもの（`/d37pxi_24/`）なので、ここに置く。

### 3.3 SimTruth
| コンポーネント | 役割 | 主な設定 |
| --- | --- | --- |
| [TerrainFieldPublisher](../ros/custom_topics.md) | 地形の高さの格子の真値を `/sim/terrain_truth` に 10 Hz で配信 | Terrain、Episode Manager（`SimControl` の `SimEpisodeManager`）、範囲・マスの大きさ |
| [EarthmovingTruthPublisher](EarthmovingTruthPublisher.md) | 推定器に効きそうなマクロな量（7 個）を `/sim/earthmoving_truth` に 50 Hz で配信 | Terrain、Shovel、Reference Frame、土の山の範囲（前 2.0 m・横 ±1.48 m）。Publish Rate は `BladeStatePublisher` と同じにする |

`EarthmovingTruthPublisher` は 2026-12-21 に `BladeStatePublisher` から分けた（計算は変えていない）。どちらも `PostStepForward` で `Time.fixedTimeAsDouble` を `sim_time` に入れ、同じ周期の判定で送るので、同じ Publish Rate なら同じ `sim_time` になる（`bull_ope` はこれで突き合わせる）。

### 3.4 Overlay
| コンポーネント | 役割 | 主な設定 |
| --- | --- | --- |
| [EpisodeStatusOverlay](EpisodeStatusOverlay.md) | Game ビューの右下にデータ収集の実行状況を表示 | Manager（`SimControl` の `SimEpisodeManager`） |
| AutonomousControlOverlay | Game ビューの右上に自動制御（推定）の状態と推定値 (c, φ) を表示。`/estimation/state` を受け取るまで描かない | トピック名・文字の大きさ |

### 3.5 Diagnostics
普段使わないものは、コンポーネントを無効にしておく。締固めの記録の `CompactionProbe` と高さのグリッドの `HeightGridProbe` は、2026-12-21 に消した（締固めの場は今後 `/sim/compaction_truth` として `SimTruth` に作る）。

| コンポーネント | 普段の状態 | 役割 | 主な設定 |
| --- | --- | --- | --- |
| [ShowShovelForces](ShowShovelForces.md) | 有効（ウィンドウは手動で開く） | AGXUnity の反力の確認用ウィンドウを開く（デバッグ用） | Terrain |
| [MassReport](MassReport.md) | 無効 | 機体の剛体の質量と合計を Console に出す | Machine Root（`d37pxi_24`） |
| [TrackWheelReport](TrackWheelReport.md) | 無効 | 履帯の車輪と、転輪の間隔（接地長の目安）を Console に出す | Track（`TrackL`） |

### 3.6 そのほかの設定
| 対象 | 設定 | 理由 |
| --- | --- | --- |
| `d37pxi_24` の `Bulldozer Input` | `Movement Control Type` = `Twist Command` | ROS2 側から `/d37pxi_24/cmd_vel` で走らせるため（[Tips](../tips/cmd_vel.md)） |
| `AGXUnity.Simulation`（シーンに保存） | Auto Stepping Mode = Fixed Update、Time Step = 0.02、Solver Settings = `SolverSettings` アセット | シミュレーションの時間刻み（50 Hz）とソルバーの設定をシーンで固定する |
| 地形 | `FlatTerrainData` を複製した平らな地形。`DeformableTerrain` の Element Size = 0.3125 m、Maximum Depth = 5 m | 切削深さの計算の前提 |
| Scripting Define Symbols | `AGX_GRID_CONTROL` を定義（`AGX_EXTRA_TERRAIN_API` は定義しない） | 締固めの程度の記録と、地形の加工（土の山を積むなど）を使うため |
| 機体の初期位置 | 開始位置は ROS の座標でおよそ x = −10.0 m、y = 7.0 m、向き 0°（`global_pose`） | 前方に 10 m 以上の平らな地面を確保する。ROS 側の `SAFE_RADIUS`（20 m）はフィールドの端より内側に設定する |

`ROSConnectionPrefab(Clone)`（ROS-TCP-Connector の接続）は、Play の開始時に各スクリプトの `ROSConnection.GetOrCreateInstance()` が作る。シーンの一部として作られるので、読み込み直しのたびに作り直される（[Tips](../tips/scene_reload_ros_connection.md)）。


## 4. 使い方
1. プロジェクトウィンドウから `FlatTerrainScene` を開く。
2. コンテナ内で ROS-TCP-Endpoint を起動する（`ros2 run ros_tcp_endpoint default_server_endpoint`）。
3. Play を押す。Game ビューの右下に「データ収集」の枠（状態 idle）が表示される。
4. ROS2 側で `bull_ope` の `test_episode` または `collect_data` を実行する。以降は ROS2 側からの指令で自動的に進む。

### 長時間の収集のときの注意
- Unity のウィンドウを最小化しない。PC がスリープしないようにする。
- Console の「Collapse」はオフにしておくと、新しいエラーが出たかを判断しやすい。
- Unity を再起動すると `Editor.log`（`%LOCALAPPDATA%\Unity\Editor\Editor.log`）が上書きされる。収集の記録として残す場合は、再起動の前にコピーする。


## 5. 確認済みの動作（関門1）
`bull_ope` の [docs/bull_ope/validation/gate1_stress.md](https://github.com/FRL-TAI/WS-Bulldozer/blob/main/docs/bull_ope/validation/gate1_stress.md) で、次を確認した。

| 項目 | 結果 |
| --- | --- |
| 読み込み直しの時間 | 1.1〜1.4 秒（84 回の読み込み直しで増加なし） |
| 開始位置のばらつき | 最大 0.17 cm、向き 0.08° 以内 |
| 土質の入れ替わり | 要求した値と AGX から読み戻した値が一致（10 回とも） |
| メモリ | 380〜470 MB を上下（増え続けない） |
| ROS-TCP-Endpoint との接続 | 常に 1 本（`SceneReloader` での `Disconnect()` の追加後） |


## 6. 注意点
- 読み込み直しの直後に、Console に毎回次のメッセージが出る。いずれも OperaSim 本体・AGXUnity・ROS-TCP-Connector から出るもので、データ収集には影響しない。
  - `NullReferenceException … AGXUnity.Constraint.Initialize`（2件）
  - `Script 'UrdfInertial' / 'UrdfJointRevolute' on GameObject bucket_end_link has possibly missing Required Components!`
  - `Removed 2 disabled shovels from terrain Terrain.`
  - `RealTimeTracker : Unity has skipped …` と `Critical Timing Problem: SkippedGameTime has decreased.`（シミュレーション時刻が 0 に戻るため）
  - `Exception … 'cfg/settings.cfg' does not exist`（Editor.log のみ。AGX のシミュレーションを作るたびに出る）
- Play を止めた後、`FlatTerrainData.asset` などの地形のアセットが「変更あり」になることがある（`DeformableTerrain` が破棄のときに地形の高さを書き戻すため）。シーンの変更をコミットするときは、地形のアセットを混ぜない（`git restore` で戻す）。
- 記録の最初の切削深さが約 13 cm になる。シーンの初期状態で、排土板が地面に約 13 cm めり込んでいるため（刃先の高さ −0.13 m、刃先の真下の地面 0.00 m）。排土板を上げても地面はへこまず、力も最初の約 0.25 秒に 0.45 kN 以下が出るだけなので、シーンの初期状態は変えていない（`bull_ope` の関門3）
- **地形のマスの大きさ（0.3125 m）：** 前後方向に 31 cm より細かい地形の変化は表せない。刃先が1マス進むごとに、深さ・力・刃先の真下の地面の高さが変動する（0.5 m/s で周期 約 0.6 秒）。マスを小さくすると計算が重くなるため、変えていない
- 機体の質量は、剛体の Mass の合計で約 11,000 kg（`body_link` に手で入力された 9,300 kg に、腕・排土板などが別に加わる）。排土板を上げて 0.5 m/s で走るだけで、履帯の駆動力が約 32 kN かかる（転がり抵抗の係数 約 0.29）。履帯の関節の力には約 60,000 N·m の上限がある（`bull_ope` の関門5・段階7）
- 使っている AGX Dynamics は 2.37.3.0。締固めの程度に応じたダイレイタンシー角の計算に不具合がある可能性がある（2.38.0.0 で修正）
