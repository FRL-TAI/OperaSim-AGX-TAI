# TerrainFieldPublisher：地形の高さの格子の真値の配信

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Truth/TerrainFieldPublisher.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Control/SimEpisodeManager.cs`（setup を見分ける） |
| 取り付け先 | シーンの `SimTruth` オブジェクト |
| 配信するトピック | `/sim/terrain_truth`（`grid_map_msgs/GridMap`、10 Hz） |


## 2. 目的
粒子を含む見える地表の高さを、world に固定した格子の真値として ROS2 から取得できるようにする（T83b6）。実機では LiDAR などで測った地形を同じ型の格子にしたものに当たる。`bull_ope` は、深さ制御の基準の高さ h0 と、地形の 3 成分をこの格子から求める（T83b8）。

トピック名は `/d37pxi_24/soil_state` で作り、同じ日に `/sim/terrain_truth` に替えた。


## 3. 実装の内容

### 格子
- 座標は world に固定（`frame_id` = `world`、FLU。`global_pose`・`edge_*` と同じ。FLU の x = Unity の z、y = −Unity の x、z = Unity の y）。
- マスの中心は AGX の地形の頂点（補間しない）。マスの大きさは AGX の element size。
- 範囲は FLU の x = `xMin`〜`xMax`、y = `yMin`〜`yMax` に入る頂点すべて。今のシーンでは 97 行（x −15〜15 m）× 38 列（y 1.25〜12.8125 m）。
- grid_map の約束に従う：`info.pose` は格子の中心、添字 (0, 0) は +x・+y の隅、行は x が減る向き、列は y が減る向き。データは列優先（`data[col * rows + row]`）。

### 層
| 層 | 内容 |
| --- | --- |
| `elevation` | 粒子を含む見える表面の高さ [m]（world の z）。各頂点で max(粒子を含む高さ場 `getSoilParticleBoundedHeightField`, 地形の高さ `getHeight`) を直接読む。粒子を含む高さ場が取れないときは NaN |
| `elevation_initial` | setup（地形の加工）の後の最初の物理のステップでの `elevation`。次の setup まで変えない。シーンの読み込み直しの後、最初の setup の前は、最初に読んだ `elevation` |

setup は、`SimEpisodeManager` の `Status.request_id` が変わったことで見分ける。

### 周期と時刻
- `PostStepForward`（AGX の 1 ステップの後）で、`publishInterval`（シミュレーション時刻）ごとに送る。0.02 s を足した時刻は 0.1 にわずかに届かないことがあるので、半ステップの余裕を見る。setup の後の最初のステップは、間隔によらず読んで送る。
- `header.stamp` は `Time.fixedTimeAsDouble`（`blade_state` の `sim_time` と同じ時計）。

フィールドごとの値と例のメッセージは [custom_topics.md](../ros/custom_topics.md) の `/sim/terrain_truth` の節。


## 4. 使い方

### 設定
`SimTruth` オブジェクトに追加し、Inspector で次を設定する。

| 欄 | 設定 | 既定値（シーンの値も同じ） |
| --- | --- | --- |
| Terrain | シーンの `Terrain` | — |
| Episode Manager | `SimControl` の `SimEpisodeManager` | — |
| X Min・X Max | 格子の x の範囲 [m]（world、FLU） | −15・15 |
| Y Min・Y Max | 格子の y の範囲 [m]（world、FLU） | 1・13 |
| Resolution | マスの大きさ [m]。AGX の element size と同じにする | 0.3125 |
| Publish Interval | 配信の間隔 [s]（シミュレーション時刻） | 0.1 |
| Timing Log Interval | この回数の配信ごとに、読み出しの処理時間を Console に出す（0 で出さない） | 100 |
| Topic Name | 配信するトピック | `/sim/terrain_truth` |
| Frame Id | `header.frame_id` | `world` |

### 確認
```
ros2 topic hz /sim/terrain_truth
ros2 topic echo /sim/terrain_truth --once --no-arr
```
RViz で機体と格子を重ねて見るには、WS-Bulldozer の `bull_ope_viz` を使う。


## 5. 注意点
- `Resolution` が AGX の element size と違う、`TerrainData` のマスが element size と違う、範囲が地形の外（2 行・2 列に満たない）のどれかのときは、エラーを出して配信しない。
- 読み出しとメッセージづくりは 1 回平均 0.2〜0.4 ms（T83b6）。
- 格子の `elevation_initial` は setup の後の地形なので、setup で土を積むエピソード（pile_push など）では、積んだ山も初期の地形に入る。
