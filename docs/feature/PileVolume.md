# PileVolume：刃の前の山の範囲の土の質量

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Common/PileVolume.cs` |
| 依存するファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Common/SoilSimUtils.cs` |
| 使う側 | [EarthmovingTruthPublisher](EarthmovingTruthPublisher.md)（`pile_static_mass`・`pile_flow_mass`） |
| 取り付け先 | なし（GameObject に付けないクラス） |


## 2. 目的
排土板の前の山の範囲 V_pile にある土の質量を、静止土（地形のボクセル）と流動土（粒子）に分けて求める。`/sim/earthmoving_truth` の `pile_static_mass`・`pile_flow_mass` になる。


## 3. 実装の内容

### V_pile の範囲
刃先の中点を原点とし、水平の前方を lx、左方を ly とする。
- 後ろの端：排土板の上端の水平位置（lx = −`BackOffset`。`BackOffset` は刃先から上端までの水平距離）
- 前の端：lx = `FrontLength`
- 横：|ly| ≤ `HalfWidth`

マス（地形の頂点）の中心が範囲に入るものを数える。

### 静止土の質量の増分（`StaticMass`）
StaticMass = Σ（範囲のマス）max(M_col − M0_col, 0)

- M_col：そのマスの柱の静止土の質量の和（`TerrainGridControl.getMass(Vec2i, z)` を z で足す）。
- M0_col：最初のステップ（シーンを読み込んだ直後。setup で山を積む前）の同じ値。最初の呼び出しのときに、地形全体（257 × 257 柱）で持つ。
- 柱の全部の深さを読むと重いので、最初のステップの地表のボクセル s0 から `ColumnBandBelow` 個下までの帯だけを読む。帯より下のボクセルは変わらない（削る深さ・沈下がボクセル `ColumnBandBelow` 個より小さい）ことを前提にしている。
- 締固めは質量を変えない（同じ質量で体積が縮む）ので、履帯で締め固めたマスの増分は 0 のまま。
- `AGX_GRID_CONTROL` が定義されていないときは NaN。

### 流動土の質量（`FlowMass`）
範囲の中のマスの上にある粒子の質量の和 [kg]。粒子の位置を最寄りのマスに割り当てる。fluid mass は、種類を指定してボクセルの質量を読む関数がないので数えない（T15 の試しでは粒子の 0.1% 未満）。

### 値
| フィールド | 内容 | 既定値 |
| --- | --- | --- |
| `FrontLength` | 範囲の前の端 [m] | 2.0 |
| `HalfWidth` | 範囲の横の幅 [m] | 1.48 |
| `ColumnBandBelow` | 柱の質量を読む帯の、最初の地表のボクセルから下の数 | 2 |
| `TimingLogInterval` | この回数ごとに処理時間を Console に出す（0 で出さない） | 250 |
| `BackOffset` | 刃先から排土板の上端までの水平距離 [m]（`Update` で求める） | — |
| `StaticMass`・`FlowMass` | 上の 2 つの質量 [kg]（`Update` で求める） | — |
| `Valid` | `Update` で値を求められたか | — |

`FrontLength`・`HalfWidth` は、使う側（`EarthmovingTruthPublisher` の Pile Front Length・Pile Half Width）が毎回入れる。


## 4. 使い方
```csharp
var pile = new PileVolume(terrain);
pile.Update(edgeMid, topMid, forward);   // 刃先の中点、排土板の上端の中点、前方の向き
if (pile.Valid) { double m = pile.StaticMass + pile.FlowMass; }
```


## 5. 注意点
- 最初の `Update` で地形全体の柱の初期値を読むので、この 1 回は 15〜18 ms かかる。ふだんの 1 回は約 0.14 ms（T83b8）。
- 初期値は、このオブジェクトを作った後の最初の `Update` の時点の値。シーンを読み込み直すと使う側ごと作り直されるので、読み込み直しの直後の地形が基準になる。
- 2026-12-21（T83b8）に、debug/soil_truth のためだけの計算（地形の高さから求める山の体積など）を消した。範囲・`StaticMass`・`FlowMass` の計算は前と同じ。
