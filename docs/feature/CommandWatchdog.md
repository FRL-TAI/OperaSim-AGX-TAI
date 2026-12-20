# CommandWatchdog：走行・排土板の指令の見張り

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Control/CommandWatchdog.cs` |
| 取り付け先 | シーンには置かない。シーンを読み込むたびに、`BulldozerInput` のある GameObject（`d37pxi_24`）に自分で付く |
| 見張る指令 | `/d37pxi_24/cmd_vel`（走行）、`/d37pxi_24/blade_cmd`（排土板） |


## 2. 目的
ROS 側が停止の指令を送らずに落ちても（ノードの強制終了・ROS-TCP-Endpoint の停止・TCP の切断など）、ブルドーザが走り続けないようにする（T83a3）。

本家の `BulldozerInput` は、ROS から最後に受け取った指令を、新しい指令が来るまで毎ステップ使い続ける（`MessageSubscriptionHandler` が最後のメッセージを持っている）。そのため、最後の指令が走行中のものだと、指令が来なくなっても走り続ける。


## 3. 実装の内容

### 仕組み
- `FixedUpdate` ごとに、`BulldozerInput` の購読が持つ最後の指令（`trackSubscriber.VelocityCmd`・`BladeSubscriber.BladeCmd`）を見る。オブジェクトが替わっていれば、新しい指令が来たとみなす。
- 最後の指令が「動いている」のに、新しい指令が `timeout`（シミュレーション時刻）来なければ、その指令を 0 にする。
  - 走行：`linear`・`angular` のすべてが 0 でなければ「動いている」。0 にすると、速度 0・旋回 0 になる。
  - 排土板：速度の指令（`control_type` = 1）で 0 でない要素があれば「動いている」。0 にすると、その場で保つ。位置の指令は、その位置で止まるので見張らない。
- 0 にするやり方：購読が持つ最後のメッセージと同じオブジェクトの中身を書き換える。新しい指令が来れば、それに置き換わる。本家のスクリプトは変えていない（シーンの購読は `useTimeCorrectedValues` = 0 で、最後のメッセージをそのまま使う）。
- 最後の指令が 0 のとき（エピソードの間・setup 中など）は何もしない。
- 時刻はシミュレーション時刻（`Time.fixedTimeAsDouble`）で数える。Unity が重くて物理が進まない間は働かない。

### 設定
| 欄 | 内容 | 既定値 |
| --- | --- | --- |
| `timeout` | 指令が来ないまま止めるまでの時間 [s]（シミュレーション時刻） | 0.5（`bull_ope` の制御周期 0.05 s の 10 倍） |

シーンに置かないので、値を変えるときはスクリプトの既定値を変える。

### ログ
| 行 | 出る時 | 内容 |
| --- | --- | --- |
| `[CommandWatchdog] TRIPPED cmd_vel: …`・`TRIPPED blade_cmd: …`（警告） | 指令を 0 にした時 | 指令が来なかった時間、その時のシミュレーション時刻、最後の指令の値 |
| `[CommandWatchdog] after trip: …` | 働いた後、0・0.5・1・2・3 s 後 | 機体の水平の速さ（`TrackTwistCommandConvertor.trackLink` の位置の変化）。止まったかの確かめ |
| `[CommandWatchdog] stats: …` | 読み込み直し（このコンポーネントが消える時） | 動いている間の指令の間隔の最大、受け取った指令の数、働いた回数 |


## 4. 使い方
付ける作業はいらない（`RuntimeInitializeOnLoadMethod` でシーンの読み込みを見張り、自分で付く）。

普通の収集では働かない。`bull_ope` は走行中・排土板を動かしている間、指令を 0.05 s（シミュレーション時刻）ごとに送り、止める前に必ず 0 を送るため。働いたかは、収集の後に WS-Bulldozer の `analysis/validation/check_watchdog.py` で Editor.log の `TRIPPED` の行を数えて確かめる（エピソードとの対応は [MaterialReadout](MaterialReadout.md) の setup の行で取る）。


## 5. 注意点
- 確かめた止まり方（T83a3、dirt_1）：`collect_data` の Ctrl-C では ROS 側の停止の指令で 0.14 s、kill -9 では見張りで 0.82 s、Endpoint の停止では約 1 s で止まった（シミュレーション時刻）。
- `estimate_demo` の指令の間隔の最大は 0.28 s で、`timeout` までの余裕は約 1.8 倍（T83a4）。
