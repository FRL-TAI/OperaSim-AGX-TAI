# RosConnectionWatchdog：ROS-TCP-Endpoint との接続の見張り

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Control/RosConnectionWatchdog.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Control/SceneReloader.cs`（作り直せないときの読み込み直し） |
| 取り付け先 | シーンには置かない。シーンを読み込むたびに `SimControl` オブジェクトに自分で付く（`SimControl` がなければ警告を出して付けない） |


## 2. 目的
ROS-TCP-Endpoint との接続が切れたまま、Unity が固まるのを防ぐ（T83b9 の U1）。

つなぎ直しの直後に Unity から届くバイトの区切りがずれ、Endpoint がその接続を閉じたことがあった。そのとき Unity（ROS-TCP-Connector）はつなぎ直さず、Play をやり直すまで固まった。
- 受信のスレッドは、相手が閉じても「データが来ない」と区別できず待ち続けるので、`HasConnectionError` は false のまま。
- 接続のスレッドは、失敗のログも出さずに止まっていた。

そのため、ROS-TCP-Connector の状態の値だけでは見つけられず、問い合わせに答えが返るかも見る。ROS-TCP-Connector（パッケージ）は変えていない。


## 3. 実装の内容

### 見るもの
1. `ROSConnection.HasConnectionThread`：接続のスレッドを持っているか。
2. `ROSConnection.HasConnectionError`：接続のスレッドがエラーの状態にあるか。
3. 答えが返るか：`pingInterval` ごとに `GetTopicAndTypeList`（Endpoint にトピックの一覧を問い合わせる）を送り、`ROSConnection.LastMessageReceivedRealtime`（ROS から最後に何かを受け取った時刻）が `silentTimeout` より古くないかを見る。Endpoint は問い合わせに必ず答える。

起動・作り直しの直後 `pingDelay` の間は問い合わせず、3 の判定もしない。問い合わせは、接続ができた直後の登録と同じ serializer を使うので、重ねないため。

### 作り直し方
1〜3 のどれかの異常が `errorDuration` 続いたら、次の 2 段で作り直す。

1. `Disconnect()` を呼ぶ。古い接続のスレッドは、後始末で購読の「登録を送った」印（`SentSubscriberRegistration`）を戻す。
2. 購読のあるトピックの印がすべて戻ったら、すぐ `Connect()` を呼ぶ（`[RosConnectionWatchdog] reconnect n 回目: …`）。
   - 印が戻る前に `Connect()` すると、新しい接続では配信だけが登録され、購読（`/sim/episode_cmd` など）が登録されない（T83b9 段3 で分かった）。
3. `oldThreadTimeout` たっても印が戻らなければ（古いスレッドが止まっている）、シーンを読み込み直す（`[RosConnectionWatchdog] reload n 回目: …`）。新しいシーンの `ROSConnection` は、すべてを登録し直す。ROS 側の `collect_data` は、読み込み直しの後に届く `episode_status` を見て、そのエピソードをやり直す（E3）。

時刻は実時間（`Time.realtimeSinceStartup`）で数える。接続はシミュレーションの進みと関係なく動くため。回数（`reconnect`・`reload` の n）は Play の間の通算で、読み込み直しでは 0 に戻らない。

### 設定
| 欄 | 内容 | 既定値 |
| --- | --- | --- |
| `pingInterval` | トピックの一覧を問い合わせる間隔 [s] | 1.0 |
| `pingDelay` | 起動・作り直しの直後に問い合わせを始めるまでの時間 [s] | 3.0 |
| `silentTimeout` | ROS から何も受け取らない時間がこれを超えたら、答えが返らないとみなす [s] | 2.0 |
| `errorDuration` | 異常がこの時間続いたら作り直す [s] | 5.0 |
| `oldThreadTimeout` | `Disconnect` の後、古いスレッドの後始末を待つ上限 [s]。超えたらシーンを読み込み直す | 3.0 |

シーンに置かないので、値を変えるときはスクリプトの既定値を変える。


## 4. 使い方
付ける作業はいらない。働いたかは、Editor.log の `[RosConnectionWatchdog]` の行で確かめる。

ROS 側は、Endpoint を WS-Bulldozer の `run_endpoint.sh` で起動する（Endpoint が落ちたら起動し直す。T83b9 の E2）。


## 5. 注意点
- 確かめた結果（T83b9）：読み込み直し 111 回（途中で Endpoint を 1 回 kill）で収集は止まらなかった。区切りのずれで固まった 1 回と、Unity の登録が途中で止まった 1 回は、どちらもこの見張りで戻った。
