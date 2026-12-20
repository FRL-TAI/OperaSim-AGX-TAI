using System;
using UnityEngine;
using AGXUnity;
using AGXUnity.Model;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std;
using RosMessageTypes.Geometry;
using RosMessageTypes.GridMap;
using RosMessageTypes.BuiltinInterfaces;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 付ける GameObject：SimTruth（シーンの「------ RESEARCH ------」の下）。
    /// 地形の場の真値：粒子を含む見える地表の高さの格子を grid_map_msgs/GridMap で配信する
    /// （notes decisions/2026-12-20_soil_stateを地形の場の真値の格子にする.md、T83b6）。
    /// トピック名は /d37pxi_24/soil_state で作り、同じ日に /sim/terrain_truth に替えた（decisions/2026-12-20_地形の格子のトピック名をsim_terrain_truthにする.md）。
    ///
    /// 格子：
    ///   - 座標は world に固定（frame_id = world、FLU。global_pose・edge_* と同じ。FLU の x = Unity の z、y = −Unity の x、z = Unity の y）。
    ///   - マスの中心は AGX の地形の頂点（補間しない）。マスの大きさは AGX の element size（シーンの resolution と一致しなければ配信しない）。
    ///   - 範囲は FLU の x = xMin〜xMax、y = yMin〜yMax に入る頂点すべて。
    ///   - grid_map の約束：info.pose は格子の中心、添字 (0, 0) は +x・+y の隅。行（row）は x が減る向き、列（column）は y が減る向き。
    ///     データは列優先（column-major）で data[col * rows + row]。layout.dim[0] = "column_index"、dim[1] = "row_index"。
    ///
    /// 層：
    ///   elevation         : 粒子を含む見える表面の高さ [m]（world の z）。
    ///                       max(粒子を含む高さ場 getSoilParticleBoundedHeightField, 地形の高さ getHeight) を頂点で直接読む。
    ///                       前の ground_vis_*・/sim/height_grid の h_vis（どちらも T83b8 の後に消した）と同じ定義（あちらは 4 頂点の双一次補間）。取れないときは NaN
    ///   elevation_initial : setup（地形の加工）の後の最初の物理のステップでの elevation。次の setup まで変えない。
    ///                       シーンの読み込み直しの後、最初の setup の前は、最初に読んだ elevation。
    ///
    /// 周期：publishInterval 秒（シミュレーション時刻）ごと。stamp は Time.fixedTimeAsDouble（blade_state の sim_time と同じ時計）。
    /// </summary>
    public class TerrainFieldPublisher : MonoBehaviour
    {
        [Header("参照")]
        [SerializeField] DeformableTerrain terrain;
        [SerializeField] SimEpisodeManager episodeManager;   // setup を見分ける（elevation_initial を取り直す）

        [Header("格子（world、FLU）")]
        [SerializeField] float xMin = -15f;                  // [m]
        [SerializeField] float xMax = 15f;
        [SerializeField] float yMin = 1f;
        [SerializeField] float yMax = 13f;
        [SerializeField] float resolution = 0.3125f;         // マスの大きさ [m]。AGX の element size と同じでなければならない
        [SerializeField] float publishInterval = 0.1f;       // 配信の間隔 [s]（シミュレーション時刻）
        [SerializeField] int timingLogInterval = 100;        // この回数の配信ごとに、読み出しの処理時間を Console に出す（0 で出さない）

        [Header("ROS")]
        [SerializeField] string topicName = "/sim/terrain_truth";
        [SerializeField] string frameId = "world";

        const string LayerElevation = "elevation";
        const string LayerInitial = "elevation_initial";

        ROSConnection ros;
        bool ready = false;
        int rows, cols;
        uint[] agxX, agxY;                // マスごとの AGX の頂点の番号（データの並び：col * rows + row）
        agx.Vec2i[] agxIdx;               // getHeight 用（作り直さない）
        double centerX, centerY;
        float[] initial;
        int initialRequest = int.MinValue;   // elevation_initial を取ったときの request_id
        double lastPublish = double.NegativeInfinity;

        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        double timeSum = 0, timeMax = 0;
        int timeCount = 0, nanWarned = 0;

        void Start()
        {
            ros = ROSConnection.GetOrCreateInstance();
            ros.RegisterPublisher<GridMapMsg>(topicName);
            Simulation.Instance.StepCallbacks.PostStepForward += OnPostStep;
        }

        void OnDestroy()
        {
            if (Simulation.HasInstance)
                Simulation.Instance.StepCallbacks.PostStepForward -= OnPostStep;
        }

        bool Build()
        {
            if (terrain == null || terrain.Native == null) return false;
            int res = terrain.TerrainDataResolution;
            double e = terrain.Native.getElementSize();
            if (Math.Abs(e - resolution) > 1e-6)
            {
                Debug.LogError($"TerrainFieldPublisher: resolution {resolution} m が AGX の element size {e} m と違います。配信しません");
                enabled = false;
                return false;
            }
            var size = terrain.TerrainData.size;
            var pos = terrain.Terrain.transform.position;
            double ex = size.x / (res - 1), ez = size.z / (res - 1);
            if (Math.Abs(ex - e) > 1e-6 || Math.Abs(ez - e) > 1e-6)
            {
                Debug.LogError($"TerrainFieldPublisher: TerrainData のマス {ex}×{ez} m が element size {e} m と違います。配信しません");
                enabled = false;
                return false;
            }

            // FLU の x = Unity の z（Unity の番号 iz）、FLU の y = −Unity の x（Unity の番号 ix）
            // 行 r：x が大きい側から。x_r = pos.z + izTop·e − r·e
            int izLo = (int)Math.Ceiling((xMin - pos.z) / e - 1e-6), izHi = (int)Math.Floor((xMax - pos.z) / e + 1e-6);
            // 列 c：y が大きい側から。y = −(pos.x + ix·e) が大きい ⇔ ix が小さい
            int ixLo = (int)Math.Ceiling((-yMax - pos.x) / e - 1e-6), ixHi = (int)Math.Floor((-yMin - pos.x) / e + 1e-6);
            izLo = Math.Max(izLo, 0); ixLo = Math.Max(ixLo, 0);
            izHi = Math.Min(izHi, res - 1); ixHi = Math.Min(ixHi, res - 1);
            rows = izHi - izLo + 1;
            cols = ixHi - ixLo + 1;
            if (rows < 2 || cols < 2)
            {
                Debug.LogError($"TerrainFieldPublisher: 範囲が地形の外です（rows {rows}、cols {cols}）。配信しません");
                enabled = false;
                return false;
            }

            int n = rows * cols;
            agxX = new uint[n]; agxY = new uint[n]; agxIdx = new agx.Vec2i[n];
            for (int c = 0; c < cols; c++)
            {
                int ix = ixLo + c;
                for (int r = 0; r < rows; r++)
                {
                    int iz = izHi - r;
                    int k = c * rows + r;
                    // Unity の番号 (ix, iz) → AGX の番号 (res − 1 − ix, res − 1 − iz)（SoilSimUtils.UnityToAgxIndex と同じ）
                    agxX[k] = (uint)(res - 1 - ix);
                    agxY[k] = (uint)(res - 1 - iz);
                    agxIdx[k] = new agx.Vec2i(res - 1 - ix, res - 1 - iz);
                }
            }
            double xTop = pos.z + izHi * e, yLeft = -(pos.x + ixLo * e);
            centerX = xTop - 0.5 * (rows - 1) * e;
            centerY = yLeft - 0.5 * (cols - 1) * e;
            Debug.Log($"TerrainFieldPublisher: 格子 {rows} 行（x {xTop - (rows - 1) * e:F4}〜{xTop:F4} m）× {cols} 列（y {yLeft - (cols - 1) * e:F4}〜{yLeft:F4} m）"
                      + $" = {n} マス、マス {e} m、中心 ({centerX:F5}, {centerY:F5})、{1.0 / publishInterval:F1} Hz。送信先: {topicName}");
            ready = true;
            return true;
        }

        void OnPostStep()
        {
            if (!ready && !Build()) return;
            double t = Time.fixedTimeAsDouble;

            // setup の後の最初のステップで elevation_initial を取り直す（setup は ROS の受信のときに同期して地形を加工する）
            int req = episodeManager != null ? episodeManager.Status.request_id : -1;
            bool newInitial = initial == null || req != initialRequest;
            // 0.02 s を足した時刻は 0.1 にわずかに届かないことがあるので、半ステップの余裕を見る（T83b6 の 1 回目は 0.12 s おきになった）
            if (!newInitial && t - lastPublish < publishInterval - 0.5 * Time.fixedDeltaTime) return;

            watch.Restart();
            var elev = Read();
            if (newInitial)
            {
                initial = (float[])elev.Clone();
                initialRequest = req;
            }
            var msg = MakeMsg(t, elev);
            watch.Stop();
            ros.Publish(topicName, msg);
            lastPublish = t;
            LogTiming();
        }

        float[] Read()
        {
            var native = terrain.Native;
            float baseY = terrain.Terrain.transform.position.y;   // 再生中は MaximumDepth だけ下げてある。AGX の高さ ＋ これ = world の高さ
            agxCollide.HeightField hfB = null;
            try { hfB = native.getSoilParticleBoundedHeightField(); }
            catch (System.Exception) { }
            int res = terrain.TerrainDataResolution;
            bool hfOk = hfB != null && hfB.getResolutionX() == res && hfB.getResolutionY() == res;
            var elev = new float[agxX.Length];
            if (!hfOk)
            {
                for (int k = 0; k < elev.Length; k++) elev[k] = float.NaN;
                if (nanWarned++ == 0) Debug.LogWarning("TerrainFieldPublisher: 粒子を含む高さ場が取れません。elevation は NaN になります");
                return elev;
            }
            for (int k = 0; k < elev.Length; k++)
            {
                double hT = native.getHeight(agxIdx[k]);
                double hB = hfB.getHeight(agxX[k], agxY[k]);
                elev[k] = (float)(baseY + Math.Max(hB, hT));
            }
            return elev;
        }

        GridMapMsg MakeMsg(double t, float[] elev)
        {
            long ns = (long)Math.Round(t * 1e9);
            var header = new HeaderMsg
            {
                stamp = new TimeMsg { sec = (int)(ns / 1000000000L), nanosec = (uint)(ns % 1000000000L) },
                frame_id = frameId
            };
            var info = new GridMapInfoMsg
            {
                resolution = resolution,
                length_x = rows * (double)resolution,
                length_y = cols * (double)resolution,
                pose = new PoseMsg
                {
                    position = new PointMsg { x = centerX, y = centerY, z = 0.0 },
                    orientation = new QuaternionMsg { x = 0, y = 0, z = 0, w = 1 }
                }
            };
            return new GridMapMsg
            {
                header = header,
                info = info,
                layers = new[] { LayerElevation, LayerInitial },
                basic_layers = new[] { LayerElevation },
                data = new[] { Layer(elev), Layer((float[])initial.Clone()) },
                outer_start_index = 0,
                inner_start_index = 0
            };
        }

        Float32MultiArrayMsg Layer(float[] data) => new Float32MultiArrayMsg
        {
            layout = new MultiArrayLayoutMsg
            {
                dim = new[]
                {
                    new MultiArrayDimensionMsg { label = "column_index", size = (uint)cols, stride = (uint)(rows * cols) },
                    new MultiArrayDimensionMsg { label = "row_index", size = (uint)rows, stride = (uint)rows },
                },
                data_offset = 0
            },
            data = data
        };

        void LogTiming()
        {
            if (timingLogInterval <= 0) return;
            double v = watch.Elapsed.TotalMilliseconds;
            timeSum += v; timeMax = Math.Max(timeMax, v);
            if (++timeCount < timingLogInterval) return;
            Debug.Log($"TerrainFieldPublisher: {timeCount} 回の平均 読み出しとメッセージづくり {timeSum / timeCount:F3} ms（最大 {timeMax:F3} ms）"
                      + $"（{rows * cols} マス、1ステップ {Time.fixedDeltaTime * 1000:F1} ms）");
            timeSum = timeMax = 0; timeCount = 0;
        }
    }
}
