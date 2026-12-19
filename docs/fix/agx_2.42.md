# AGX Dynamics 2.42 への載せ替え（`agx-2.42` ブランチ）

AGXUnity 5.0.1（AGX Dynamics 2.37.3.0）から AGXUnity 5.6.1（AGX Dynamics 2.42.2.1）に載せ替えた。Unity は 2022.3.16f1 のまま。
`main` ブランチは 2.37.3.0・5.0.1 のまま残している（研究では 2.37 の結果は参考とし、数値は 2.42 で出す）。

## 1. AGXUnity 5.6.1 の取り込み（`5324ca3d`）
- `Assets/AGXUnity/` を消し、`AGXDynamicsForUnity-5.6.1.unitypackage` の asset と `.meta` を pathname のとおりに置いた（GUID はパッケージのまま）。
- ライセンスファイル `agx.lic` は `.gitignore` で除外している。

## 2. AGXUnity 5.2.0 の移行のパッチ（`920a5942`）
- batchmode で `PatchHelper.ApplyPatches` を実行した。
- `DataCollectionScene`・`MainScene`：古い隠れたコンポーネント（`ElementaryConstraint`・`AttachmentPair`・`MassProperties` など）を、`Constraint`・`RigidBody` の中に移した。
- Shovel（切削の向き → 歯の向き）と Track（`FullDoF = true`、初期張力）の自動の移行も、ここで保存された。
- プレハブ（粒子・履帯のシューなど 6 個）は、Unity 2022.3 での書き直しと移行による小さな差分だけ。

## 3. Editor で開いて保存した結果（`8459bb1a`）
- 履帯の設定（`*TrackProps.asset`、3 機種）が `serializationVersion 2` に移行した。コンプライアンス・減衰が、剛性・attenuation の形になった（節の長さ 0.1 m を仮定した自動の換算）。ブルドーザの値は [bulldozer_model.md](bulldozer_model.md) §3 で直している。
- AGXUnity 5.6.1 が必要とする `com.unity.shadergraph` 14.0.9 が `Packages/manifest.json` に足された（`ProjectSettings/ShaderGraphSettings.asset` も）。

## 4. コンパイルエラーの修正（`3e724ad1`）
| ファイル | 5.6.1 での変化 | 直し方 |
| --- | --- | --- |
| `Assets/Scripts/Terrain/ExcavationArea.cs` | `DeformableTerrain.Shovels` がなくなった（Shovel は地形ではなくシミュレーション全体に足される） | シーンの有効な `DeformableTerrainShovel` を探し、同じ設定（`DEFORM_RIGHT`・`LEFT`・`BACK` を無効）をする |
| `Assets/Scripts/TerrainNoMergeZone.cs` | `removeNoMergeZoneToGeometry` がなくなり、`addNoMergeZoneToGeometry` の引数が変わった | どのシーンでも使っていないので、何もせず警告だけ出す |
| `Assets/Machines/DumpTruck/Scripts/DumpDoorLock.cs` | `LockController` が ScriptAsset ではなく `Constraint` の中の要素になった | `backDoorJoint` の有無で判定する（どのシーンでも未使用） |
| `Assets/Research/DataCollection/Scripts/Experiments/ShowShovelForces.cs`（研究用） | `TempDisplayShovelForces` がなくなった | 警告だけ出す |

## 5. 無効の `AGXUnity.RuntimeObjects` を消す（`0e8246df`）
- AGXUnity 5.6.1 は、無効のオブジェクトも含めて `AGXUnity.RuntimeObjects` を探す（5.0.1 は有効なものだけ）。
- シーンに保存されていた無効の `RuntimeObjects` が使われ、その下に作られる履帯の板（`TrackRenderer`）が描かれていなかった。
- `DataCollectionScene`・`MainScene` から消し、実行時に AGXUnity が作り直す形に戻した。見た目だけの変更で、物理と記録は変わらない。

## 6. 排土板の左右の `BallJoint` の作り直し（`32fab595`）
- `DataCollectionScene` の `blade_angle_link_L`・`R` の `BallJoint` は、部品の名前と型が 2.42 と合わず（`FV` が `RangeController` だが 2.42 では `FrictionController`）、読み込みごとに `RangeController.set_Range` で `NullReferenceException` が出て、**関節がシミュレーションに加わっていなかった**（2.37 でも同じだった見込み）。
- `Constraint.ChangeType(BallJoint)` で作り直した（SR は有効、CL・TR・摩擦はすべて無効の、ふつうの球関節）。

## 7. `SoilParticleGrowthRate` をアセットに明記（`9517e12b`）
- `Assets/Common/TerrainProperties/TerrainProperties.asset` に `m_soilParticleGrowthRate: 0.125` を書いた。
- AGX 本体の既定値は 0.05、AGXUnity 5.6.1 が送る値は 0.125。2.37 から載せ替えたときに、既定値まかせで 0.05 → 0.125 に変わっていた。
- 0.05 と 0.125 で刃の前の土・力・山の形は変わらなかったので、0.125 のままにし、既定値まかせにしないようアセットに書いた。
