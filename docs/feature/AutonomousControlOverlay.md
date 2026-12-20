# AutonomousControlOverlay：自動制御（推定）の状態と推定値の表示

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Overlay/AutonomousControlOverlay.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Overlay/EpisodeStatusOverlay.cs`（パネルを描く `OverlayPanel`） |
| 取り付け先 | シーンの `Overlay` オブジェクト（既定で有効） |
| 購読するトピック | `/estimation/state`（`std_msgs/String`）、`/estimation/soil`（`std_msgs/Float32MultiArray`） |


## 2. 目的
推定の作業の後に戻りながら推論する様子（WS-Bulldozer の `estimate_demo`）を映像に撮るため、Game ビューの右上に自動制御の状態と推定値 (c, φ) を表示する（T75・T76）。物理にも記録にも影響しない。


## 3. 実装の内容

### 受け取る値
| トピック | 値 | 扱い |
| --- | --- | --- |
| `/estimation/state` | `"maneuver"`・`"estimating"`・`"realtime"`・`"off"` | `maneuver` を受けたら推定値を「—」に戻す（前の回の値を作業中に残さない）。状態が変わっても推定値は消さない（`realtime` でも残す）。`off` を受けたら描かない |
| `/estimation/soil` | [c (Pa), φ (deg)] | 要素が 2 つ未満なら無視する |

### 表示
「Autonomous Control」のパネル（右上）に、次を出す。書き方と単位は、データ収集のパネル（[EpisodeStatusOverlay](EpisodeStatusOverlay.md)）にそろえている。

| 行 | 内容 |
| --- | --- |
| State | `maneuver` → `Performing estimation maneuver (c, φ)`、`estimating` → `Estimating (c, φ)`、`realtime` → `Real-time compaction & soil estimation`（未実装の段で、文だけ）。それ以外の文字列はそのまま出す |
| Estimation：Cohesion c | `{c:F0} Pa`（推定値がなければ「—」） |
| Estimation：Friction angle φ | `{φ:F1} deg`（推定値がなければ「—」） |

- `/estimation/state` を受け取るまでは何も描かない。そのため収集のときは出ない。
- パネルの幅は、状態の文のうちいちばん長いものに合わせ、状態が変わっても幅が変わらないようにしている。
- 受け取った値は static に持ち、シーンの読み込み直しをまたいで残す。Play を始めるたびに消す。
- 購読は `OnEnable` で登録し、`OnDisable`（無効にした時・読み込み直しで破棄される時）で解除する。`ROSConnection` はシーンをまたいで残るので、解除しないと破棄された古いオブジェクトに届くため。


## 4. 使い方

### 設定
| 欄 | 設定 | 既定値（シーンの値も同じ） |
| --- | --- | --- |
| State Topic | 状態のトピック | `/estimation/state` |
| Soil Topic | 推定値のトピック | `/estimation/soil` |
| Font Size | 文字の大きさ | 16 |
| Min Width | パネルの最小の幅 [px] | 300 |
| Margin | 画面の端からの距離 [px] | 12 |

### 確認
```
ros2 topic pub --once /estimation/state std_msgs/msg/String "{data: estimating}"
ros2 topic pub --once /estimation/soil std_msgs/msg/Float32MultiArray "{data: [5000.0, 35.0]}"
```
