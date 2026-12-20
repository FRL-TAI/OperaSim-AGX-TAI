# MaterialReadout：AGX の材料・土の設定の読み出し（検証用）

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Diagnostics/MaterialReadout.cs` |
| 呼び出し元 | `Assets/Research/SoilAdaptiveControl/Scripts/Control/SimEpisodeManager.cs`（`logMaterials` が true のとき） |
| 取り付け先 | なし（static のクラス） |


## 2. 目的
AGX 本体が実際に使っている材料・接触材料・土の設定を、読むだけで Console に出す（物理は変えない）。フェーズ1 の T1（排土板と土の摩擦角 δ・固定のパラメータ・粒子の密度・締固めの上限）を確かめるために作った。

setup の行には実行の名前とエピソードの番号が入るので、WS-Bulldozer の `check_watchdog.py` が Editor.log の行をエピソードに対応させるのにも使う。


## 3. 実装の内容
出力の各行は `[MaterialReadout]` で始まる。

### LogSetup（setup の直後に 1 回）
- 見出しの行：`==== setup run=<run_name> episode=<名前> request_id=<番号> ====`（`run_name` が空なら `run=` を書かない）
- 土の設定：`maxDensity`・`density`・`swell` と、その比。バルク・締固め・粒子・掘削の接触の各プロパティ、地形のプロパティ（`getProperties`）。
- 材料：地形と粒子の材料の名前、排土板の形状ごとの材料と当たり判定の有無。
- 接触材料：排土板 × 地形・排土板 × 粒子・粒子 × 地形・粒子 × 粒子（明示されていればそれ、なければ 2 つの材料から計算した暗黙のもの）。地形が内部で使う接触材料、Shovel の掘削の設定（PRIMARY）と Shovel 自身の値、シミュレーションに登録されたすべての接触材料。

### LogParticles（phase が `raising` になったとき）
排土板の前に粒子が残っている時点で、次を出す。
- `density`・`swell`・`ρ/s` と、粒子の設定の密度
- 粒子の数、質量の和、球の体積の和、質量 ÷ 体積、粒子ごとの質量 ÷ 体積の最小・中央値・最大
- 地形全体の動く土の質量（`getDynamicMass`）

### 書き方
- 各オブジェクトの値は、引数のない `get*`・`is*` の関数のうち、数値・真偽・文字列・列挙・材料・摩擦モデルを返すものをすべて呼んで 1 行に出す。
- AGX の版で関数の名前や引数が違ってもコンパイルエラーにならないよう、存在が確かでない関数はリフレクションで呼ぶ。呼べなかったものは `n/a（null または関数なし）` や `err(例外の型)` と出す。
- `TerrainToolCollection`（`getToolCollection`・`getDeformController`）は 2.42 で非推奨になり呼ぶと警告が出るので、読まない（T82b）。


## 4. 使い方
`SimControl` の `SimEpisodeManager` の `Log Materials` を有効にする（シーンでは有効）。Editor.log から `[MaterialReadout]` の行を取り出して読む。

`check_watchdog.py` が setup の行を使うので、データ収集のときは有効のままにしておく。
