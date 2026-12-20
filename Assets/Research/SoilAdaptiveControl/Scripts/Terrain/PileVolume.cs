using UnityEngine;
using AGXUnity.Model;
using AGXUnity.Utils;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 排土板の前の山の範囲 V_pile の、静止土の質量の増分と流動土の質量を求める（/sim/earthmoving_truth の pile_static_mass・pile_flow_mass）。
    ///
    /// V_pile の範囲（T15。notes decisions/2026-11-17_土の山の体積の定義と入力の決め方.md）：
    ///   刃先の中点を原点、水平の前方 lx・左方 ly。後ろは排土板の上端の水平位置（−BackOffset）、前は FrontLength、横は ±HalfWidth。
    ///   マス（TerrainData の頂点）の中心が範囲に入るものを数える。
    ///
    /// StaticMass（T83b7。notes decisions/2026-12-20_soil_truthを推定器に効きそうなマクロな量だけにしearthmoving_truthとする.md の末尾の → の注記）：
    ///   StaticMass = Σ（範囲のマス）max(M_col − M0_col, 0)
    ///   M_col はそのマスの柱の静止土の質量の和（TerrainGridControl.getMass(Vec2i, z) を z で足す）、M0_col は最初のステップ
    ///   （シーンを読み込んだ直後。setup で山を積む前）の同じ値。
    ///   柱の全部の深さを読むと重い（257 × 257 の柱 × 約 16 ボクセル）ので、最初のステップの地表のボクセル s0 から
    ///   ColumnBandBelow 個下までの帯だけを読む：M_col − M0_col = Σ_{z = s0 − B}^{max(s, s0)} m(z) − Σ_{z = s0 − B}^{s0} m0(z)
    ///   （s は今の地表のボクセル）。帯より下のボクセルは変わらない（削る深さ・沈下がボクセル B 個より小さい）ことを前提にする。
    ///   締固めは質量を変えない（同じ質量で体積が縮む）ので、履帯で締め固めたマスは増分 0 のまま。
    ///   AGX_GRID_CONTROL が無効なときは NaN。
    ///
    /// FlowMass：範囲内のマスの上にある粒子の質量 [kg]（粒子の位置を最寄りのマスに割り当てる）。
    ///   fluid mass は種類を指定してボクセルの質量を読む関数がないため、範囲では数えない（T15 の試しでは粒子の 0.1% 未満）。
    ///
    /// T83b8 段3（notes decisions/2026-12-20_debug_soil_truthをT83cの前に消しh0をterrain_truthから求める.md の 7）で、
    /// debug/soil_truth のためだけの計算（地形の高さ・粒子を含む高さから求める山の体積、感度用の範囲、収支の窓、
    /// 道すじの出入り、地形全体の粒子・動く土の合計、前方の点の粒子の上端）を消した。範囲・StaticMass・FlowMass の計算は前と同じ。
    /// </summary>
    public class PileVolume
    {
        public float FrontLength = 2.0f;
        public float HalfWidth = 1.48f;
        const float FrontLong = 2.5f;           // マスを回る長方形の前の端 [m]（前の感度用の範囲。回るマスを前と同じにするため残す）

        public double BackOffset;               // 刃先から排土板の上端までの水平距離 [m]
        public double StaticMass = double.NaN;  // 範囲で、最初のステップより増えた静止土の質量 Σ max(M_col − M0_col, 0) [kg]
        public double FlowMass;                 // 範囲の粒子の質量 [kg]
        public int ColumnBandBelow = 2;         // 柱の質量を読む帯：最初の地表のボクセルからこの数だけ下まで
        public bool Valid;
        public int TimingLogInterval = 250;     // この回数ごとに処理時間を Console に出す（0 で出さない）

        readonly DeformableTerrain terrain;
        bool initialized;
        int[,] colS0;                           // [iy, ix] 最初のステップの地表のボクセルの添字（AGX の地形の座標）
        double[,] colM0;                        // [iy, ix] 最初のステップの帯の静止土の質量 [kg]
        readonly System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        double tStatic, tParticle, tMax; int tCount;

        public PileVolume(DeformableTerrain terrain) { this.terrain = terrain; }

        public void Update(Vector3 edgeMid, Vector3 topMid, Vector3 forward)
        {
            Valid = false;
            var t = terrain.Native;
            if (t == null) return;

            // 最初のステップの柱の質量（setup で山を積む前）
            if (!initialized)
            {
                initialized = true;
#if AGX_GRID_CONTROL
                SnapshotColumns(t);
#endif
            }

            Vector3 fwd = SoilSimUtils.Flat(forward);
            Vector3 left = -Vector3.Cross(Vector3.up, fwd);   // Unity は左手系
            BackOffset = System.Math.Max(0.0, -Vector3.Dot(topMid - edgeMid, fwd));

            int res = terrain.TerrainDataResolution;
            var size = terrain.TerrainData.size;
            double dx = size.x / (res - 1), dz = size.z / (res - 1);
            float cell = (float)System.Math.Max(dx, dz);
            float wideHalf = HalfWidth + cell;
            Vector3 tpos = terrain.Terrain.transform.position;
            // Unity のマス番号 → 刃先を原点とした前方 lx・左方 ly（UnityIndexToWorld と同じ式。Unity の呼び出しを減らすため手で書く）
            void Local(int ix, int iy, out float lx, out float ly)
            {
                var d = new Vector3(tpos.x + size.x * ix / (res - 1) - edgeMid.x, 0f, tpos.z + size.z * iy / (res - 1) - edgeMid.z);
                lx = Vector3.Dot(d, fwd); ly = Vector3.Dot(d, left);
            }
            float back = (float)-BackOffset;
            bool InRange(float lx, float ly) => lx >= back - 1e-4f && lx <= FrontLength && System.Math.Abs(ly) <= HalfWidth;

            sw.Restart();
            // ---- 静止土の質量の増分（範囲のマスの柱）----
            StaticMass = double.NaN;
#if AGX_GRID_CONTROL
            if (colS0 != null)
            {
                var grid = t.getTerrainGridControl();
                double staticMass = 0;
                SoilSimUtils.ForEachCellInRect(terrain, edgeMid, fwd, back, FrontLong, -wideHalf, wideHalf, idx =>
                {
                    int ix = res - 1 - (int)idx.x, iy = res - 1 - (int)idx.y;
                    Local(ix, iy, out float lx, out float ly);
                    if (!InRange(lx, ly)) return;
                    int z0 = colS0[iy, ix] - ColumnBandBelow;
                    int zTop = System.Math.Max(grid.findSurfaceIndex(idx), colS0[iy, ix]);
                    double m = 0;
                    for (int z = z0; z <= zTop; z++) m += grid.getMass(idx, z);
                    staticMass += System.Math.Max(m - colM0[iy, ix], 0.0);
                });
                StaticMass = staticMass;
            }
#endif
            double t1 = sw.Elapsed.TotalMilliseconds;

            // ---- 流動土（粒子。位置を最寄りのマスに割り当てる）----
            FlowMass = 0;
            var particles = t.getSoilSimulationInterface()?.getSoilParticles();
            if (particles != null)
            {
                int n = (int)particles.size();
                for (int i = 0; i < n; i++)
                {
                    var g = particles.at((uint)i);
                    double m = g.getMass();
                    Vector3 p = g.position().ToHandedVector3();
                    g.ReturnToPool();
                    int uix = Mathf.RoundToInt((p.x - tpos.x) / size.x * (res - 1));
                    int uiy = Mathf.RoundToInt((p.z - tpos.z) / size.z * (res - 1));
                    if (uix < 0 || uiy < 0 || uix >= res || uiy >= res) continue;
                    Local(uix, uiy, out float lx, out float ly);
                    if (InRange(lx, ly)) FlowMass += m;
                }
            }
            double t2 = sw.Elapsed.TotalMilliseconds;
            LogTiming(t1, t2 - t1);
            Valid = true;
        }

#if AGX_GRID_CONTROL
        /// <summary>最初のステップの、柱ごとの地表のボクセル s0 と、s0 − ColumnBandBelow 〜 s0 の静止土の質量の和を持つ（地形全体）</summary>
        void SnapshotColumns(agxTerrain.Terrain t)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            var grid = t.getTerrainGridControl();
            int res = terrain.TerrainDataResolution;
            colS0 = new int[res, res];
            colM0 = new double[res, res];
            double total = 0;
            for (int iy = 0; iy < res; iy++)
                for (int ix = 0; ix < res; ix++)
                {
                    var a = new agx.Vec2i(res - 1 - ix, res - 1 - iy);
                    int s0 = grid.findSurfaceIndex(a);
                    double m = 0;
                    for (int z = s0 - ColumnBandBelow; z <= s0; z++) m += grid.getMass(a, z);
                    colS0[iy, ix] = s0; colM0[iy, ix] = m; total += m;
                }
            Debug.Log($"PileVolume: 柱の静止土の質量の初期値を読みました（{res}×{res} 柱、帯 {ColumnBandBelow + 1} ボクセル、帯の質量の合計 {total:F0} kg、"
                      + $"中央の柱の地表のボクセル {colS0[res / 2, res / 2]}・最下層の添字 {grid.getLowestAllowableDepthIndex()}、{w.Elapsed.TotalMilliseconds:F0} ms）");
        }
#endif

        void LogTiming(double st, double pt)
        {
            if (TimingLogInterval <= 0) return;
            tStatic += st; tParticle += pt; tMax = System.Math.Max(tMax, st + pt); tCount++;
            if (tCount < TimingLogInterval) return;
            Debug.Log($"PileVolume: {tCount} 回の平均 静止土の質量 {tStatic / tCount:F3} ms・粒子 {tParticle / tCount:F3} ms、"
                      + $"合計の最大 {tMax:F3} ms（1ステップ {Time.fixedDeltaTime * 1000:F1} ms）");
            tStatic = tParticle = tMax = 0; tCount = 0;
        }
    }
}
