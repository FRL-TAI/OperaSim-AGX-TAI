# ReloadDiagnostics：シーンの読み込み直しの耐久性の記録（検証用）

## 1. 該当ファイル
| 項目 | 内容 |
| --- | --- |
| ファイル | `Assets/Research/SoilAdaptiveControl/Scripts/Diagnostics/ReloadDiagnostics.cs` |
| 呼び出し元 | `Assets/Research/SoilAdaptiveControl/Scripts/Control/SceneReloader.cs`（読み込み直しの直前に `MeasureBeforeReload()`） |
| 取り付け先 | シーンには置かない。Play の開始時に自分で GameObject を 1 つ作る（`DontDestroyOnLoad`、Hierarchy に出さない） |


## 2. 目的
シーンの読み込み直しを何度も繰り返しても、メモリと Unity のオブジェクトが増え続けないかを確かめる（T82b）。データ収集は、エピソードごとにシーンを読み込み直す（[SceneReloader](SceneReloader.md)）。


## 3. 実装の内容
次の時点に、GC を走らせてから Editor.log（Console）に 1 行書く。
- Play の開始から 3 s 後（実時間。初期化を待つ）
- 読み込み直しの直前（エピソードは終わっていて、物理は止まっている）

```
[ReloadDiag] n=読み込みの回数 reloads=SceneReloader の読み込み直しの回数 frame=フレームの番号 objects=… alloc=…MB reserved=…MB mono=…MB gc=…MB
```

| 値 | 内容 |
| --- | --- |
| `objects` | Unity のオブジェクトの数（`Resources.FindObjectsOfTypeAll`） |
| `alloc`・`reserved` | `Profiler.GetTotalAllocatedMemoryLong`・`GetTotalReservedMemoryLong` [MB] |
| `mono` | `Profiler.GetMonoUsedSizeLong` [MB] |
| `gc` | `System.GC.GetTotalMemory(true)`（GC の後の生きている量）[MB] |

前の記録から数が変わった型があれば、続けて `[ReloadDiag] changed:` の行に、型ごとの増減と今の数を書く。


## 4. 使い方
付ける作業はいらない。読み込み直しを繰り返した後、Editor.log から `[ReloadDiag]` の行を取り出して推移を見る。

基準（関門1、decisions/2026-12-16_T82bの未解決の扱い.md）：50 回の読み込み直しで、`gc` の増え方が 1 回あたり平均 1 MB 以下、`objects` と `reserved` が増えない。


## 5. 注意点
- 記録のたびに GC と全オブジェクトの列挙を行うので、その時点で少し止まる。読み込み直しの直前と Play の開始の後だけなので、エピソードの物理には影響しない。
- T82b では、50 回で `objects` は 12,649 で一定、`gc` は 1 回に約 0.5 MB 増えた（685 → 709 MB）。
