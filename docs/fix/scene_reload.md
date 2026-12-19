# シーンの読み込み直しのための変更

データ収集では、エピソードごとにシーンを読み込み直して初期状態に戻す（[SceneReloader](../feature/SceneReloader.md)）。そのときに本家のスクリプトで起きた問題を、最小限の変更で直した。

## 1. `ImuSensor` の破棄時に `AGXUnity.Simulation` を作り直さない（`23891164`）
- ファイル：`Assets/3rdParty/AWSIM-IMU/ImuSensor.cs`
- 変更：`OnDisable` で、`Simulation.HasInstance` を確かめてから `StepCallbacks.SimulationPost` の登録を外す。
- 理由：シーンを閉じるときは `Simulation` が先に破棄されていることがあり、`Simulation.Instance` と書くと新しく作り直してしまう（「Some objects were not cleaned up」）。
- 詳しくは [Tips：シーンを閉じるときに AGXUnity.Simulation が作り直される](../tips/simulation_recreated_on_destroy.md)。

## 2. `RealTimeTracker` が読み込み直しの直後に「時間が減った」と報告しない（`2f5ca389`、T82b）
- ファイル：`Assets/Scripts/ROS/RealTimeTracker.cs`
- 現象：読み込み直しのたびに「SkippedGameTime has decreased」（Critical Timing Problem）が出ていた（50 回で 99 回）。
- 原因：
  - 2 フレーム目の判定に `Time.frameCount`（Play の開始から数える）を使っていたため、読み込み直しで作り直された後は最初のフレームから判定に入っていた。
  - 作り直された直後は、実時間は 0 から・ゲームの時刻は続きから数えるので、最初の値が大きな負になる。これは基準の取り直しで、時間が減ったのではない。
- 変更：
  - このコンポーネントが動き始めてからのフレーム数（`framesSinceStart`）で判定する。
  - 動き始めてから 5 フレームまでは基準を取り直し続け、前の値もそろえて「減った」と報告しない。
- 結果：50 回の読み込み直しで 99 → 0 回。`ConvertUnityTimeToRealTime` の値は変わらない（DataCollectionScene の購読は `useTimeCorrectedValues = 0` なので、もともと使っていない）。
