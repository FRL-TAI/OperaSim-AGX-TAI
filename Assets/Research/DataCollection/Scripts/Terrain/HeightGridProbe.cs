using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using AGXUnity;
using AGXUnity.Model;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std;


namespace PWRISimulator.ROS
{
    /// <summary>
    /// 高さのグリッドの記録用（T57。notes decisions/2026-12-12_T55の結果とT56の設計の見直し.md）。
    /// ROS 側が setup 指令で record_height_grid を true にしたエピソードの間、エピソード座標系の格子の点で、
    /// 粒子を含む地表の高さと地形だけの高さを一定間隔で /sim/height_grid に送る。
    /// ファイルには書き出さない（保存は ROS 側の HeightGridRecorder が行う）。
    ///
    /// エピソード座標系：setup 指令を受けた時点の刃先の中点を原点、referenceFrame の前方（水平）を x、左方を y とする
    /// （SimEpisodeManager の地形の加工と同じ）。格子は x = xMin〜xMax、y = −yHalf〜+yHalf を step おき。
    ///
    /// 列：sim_time, phase, edge_x, edge_y, x, y, h_vis, h_terrain
    ///   edge_x, edge_y : その時点の刃先の中点（エピソード座標系）[m]
    ///   x, y           : 格子の点（エピソード座標系）[m]
    ///   h_terrain      : AGX の地形の高さ場（Terrain.getHeight）の双一次補間（ワールドの高さ [m]。blade_state の ground_terrain_* と同じ）
    ///   h_vis          : 粒子を含む高さ場（Terrain.getSoilParticleBoundedHeightField）の双一次補間と h_terrain の大きいほう
    ///                    （blade_state の ground_vis_* と同じ）。粒子を含む高さ場が取れないときは NaN
    ///
    /// 送るメッセージ（std_msgs/String, JSON）は CompactionProbe と同じ形：
    ///   {"request_id": …, "episode_name": …, "final": false, "header": "sim_time,…", "rows": "…\n…\n"}
    ///   final が true のメッセージが、そのエピソードの最後の記録。
    ///
    /// 記録の開始：SimEpisodeManager の phase が "lowering"（または "running"。T65）になり、そのエピソードの setup 指令の record_height_grid が true のとき。
    ///             このときの格子を最初の記録（開始時）として送る。
    /// 記録の間隔：sampleInterval 秒（シミュレーション時刻）ごと。
    /// 記録の終了：phase が "done"（または "idle"）になった時点で、最後の記録を final として送る。
    ///
    /// SimEpisodeManager は変えず、このコンポーネントが /sim/episode_cmd の setup 指令を自分で読む
    /// （record_height_grid は SimEpisodeManager の EpisodeCommand にない項目なので、そちらでは無視される）。
    /// </summary>
    public class HeightGridProbe : MonoBehaviour
    {
        [Header("参照")]
        [SerializeField] DeformableTerrain terrain;
        [SerializeField] DeformableTerrainShovel shovel;     // 原点（刃先）に使う。SimEpisodeManager と同じもの
        [SerializeField] Transform referenceFrame;           // 前方の向きに使う。SimEpisodeManager と同じもの（body_link など）
        [SerializeField] SimEpisodeManager episodeManager;

        [Header("格子（エピソード座標系）")]
        [SerializeField] float xMin = -1.0f;                 // 前後の範囲 [m]（前方が正）
        [SerializeField] float xMax = 17.0f;                 // 14 m 進んだ刃先の前の土の山を含める
        [SerializeField] float yHalf = 2.5f;                 // 左右の範囲 ±yHalf [m]
        [SerializeField] float step = 0.3125f;               // 格子の間隔 [m]（地形のマスと同じ）
        [SerializeField] float sampleInterval = 0.5f;        // 記録の間隔 [s]（シミュレーション時刻）

        [Header("ROS")]
        [SerializeField] string cmdTopic = "/sim/episode_cmd";
        [SerializeField] string gridTopic = "/sim/height_grid";

        [Serializable]
        class SetupCommand
        {
            public string command;
            public int request_id;
            public string episode_name;
            public bool record_height_grid;
        }

        [Serializable]
        class GridMessage
        {
            public int request_id;
            public string episode_name;
            public bool final;
            public string header;
            public string rows;
        }

        const string Header = "sim_time,phase,edge_x,edge_y,x,y,h_vis,h_terrain";

        ROSConnection ros;
        // setup 指令で受け取る値
        int pendingRequest = -1;
        string pendingName = "";
        bool pendingRecord = false;
        Vector3 origin, fwd, left;
        // 記録中の状態
        bool recording = false;
        int doneRequest = -1;               // 記録を終えたエピソードの request_id（同じエピソードで記録し直さない）
        double lastSample = double.NegativeInfinity;
        int snapshots = 0;

        void Start()
        {
            ros = ROSConnection.GetOrCreateInstance();
            ros.Subscribe<StringMsg>(cmdTopic, OnEpisodeCmd);
            ros.RegisterPublisher<StringMsg>(gridTopic);
            Simulation.Instance.StepCallbacks.PostStepForward += OnPostStep;
        }

        void OnDestroy()
        {
            if (Simulation.HasInstance)
                Simulation.Instance.StepCallbacks.PostStepForward -= OnPostStep;
        }

        void OnEpisodeCmd(StringMsg msg)
        {
            SetupCommand cmd;
            try { cmd = JsonUtility.FromJson<SetupCommand>(msg.data); }
            catch (System.Exception) { return; }
            if (cmd == null || cmd.command != "setup" || cmd.request_id == pendingRequest) return;   // 再送は無視
            if (shovel == null || referenceFrame == null) return;
            pendingRequest = cmd.request_id;
            pendingName = cmd.episode_name;
            pendingRecord = cmd.record_height_grid;
            // SimEpisodeManager.ApplyTerrainOps と同じ原点・向き（向きは水平に投影する）
            origin = SoilSimUtils.CuttingEdge(shovel, out _, out _);
            fwd = SoilSimUtils.Flat(referenceFrame.forward);
            left = -Vector3.Cross(Vector3.up, fwd);   // SoilSimUtils と同じ（Unity は左手系）
            recording = false;
        }

        void OnPostStep()
        {
            if (episodeManager == null || terrain == null || shovel == null) return;
            var st = episodeManager.Status;

            if (!recording)
            {
                // T65：ROS 側が lowering を一瞬で終えると物理のステップが "lowering" を見ないことがあるので、"running" からも始める
                if (pendingRecord && (st.phase == "lowering" || st.phase == "running")
                    && st.request_id == pendingRequest && doneRequest != pendingRequest)
                {
                    recording = true;
                    snapshots = 0;
                    lastSample = double.NegativeInfinity;
                    Debug.Log($"HeightGridProbe: 記録を開始しました（{pendingName}、request_id {pendingRequest}、"
                              + $"x {xMin}〜{xMax} m、y ±{yHalf} m、{step} m おき）。送信先: {gridTopic}");
                }
                else return;
            }

            double t = Simulation.Instance.Native.getTimeStamp();
            bool done = st.phase == "done" || st.phase == "idle" || st.request_id != pendingRequest;
            if (t - lastSample >= sampleInterval || done)
            {
                Snapshot(t, st.phase, done);
                lastSample = t;
            }
            if (done)
            {
                recording = false;
                doneRequest = pendingRequest;
                Debug.Log($"HeightGridProbe: 記録を終了しました（{pendingName}、{snapshots} 回分を送信）");
            }
        }

        void Snapshot(double t, string phase, bool final)
        {
            var native = terrain.Native;
            int res = terrain.TerrainDataResolution;
            agxCollide.HeightField hfB = null;
            try { hfB = native.getSoilParticleBoundedHeightField(); }
            catch (System.Exception) { }
            bool hfOk = hfB != null && hfB.getResolutionX() == res && hfB.getResolutionY() == res;

            Vector3 edge = SoilSimUtils.CuttingEdge(shovel, out _, out _);
            float ex = Vector3.Dot(edge - origin, fwd), ey = Vector3.Dot(edge - origin, left);
            string pre = $"{F(t)},{phase},{F(ex)},{F(ey)},";

            int nx = Mathf.FloorToInt((xMax - xMin) / step + 1e-4f) + 1;
            int ny = Mathf.FloorToInt(2f * yHalf / step + 1e-4f) + 1;
            var sb = new StringBuilder(nx * ny * 64);
            for (int i = 0; i < nx; i++)
            {
                float x = xMin + i * step;
                for (int j = 0; j < ny; j++)
                {
                    float y = -yHalf + j * step;
                    Vector3 p = origin + x * fwd + y * left;
                    double hT = Bilinear(p, (ax, ay) => native.getHeight(new agx.Vec2i(ax, ay)));
                    double hB = hfOk ? Bilinear(p, (ax, ay) => hfB.getHeight((uint)ax, (uint)ay)) : double.NaN;
                    double hV = double.IsNaN(hB) || double.IsNaN(hT) ? double.NaN : Math.Max(hB, hT);
                    // 改行は \n に揃える（AppendLine は Windows では \r\n）
                    sb.Append(pre).Append(F(x)).Append(',').Append(F(y)).Append(',')
                      .Append(F(hV)).Append(',').Append(F(hT)).Append('\n');
                }
            }

            var msg = new GridMessage
            {
                request_id = pendingRequest,
                episode_name = pendingName,
                final = final,
                header = Header,
                rows = sb.ToString()
            };
            ros.Publish(gridTopic, new StringMsg(JsonUtility.ToJson(msg)));
            snapshots++;
        }

        /// <summary>
        /// ワールドの点 (x, z) の高さを、4つの頂点の高さ（AGX のマス番号で読む関数 h）から双一次補間で求める [ワールド y]。
        /// BladeStatePublisher.Bilinear と同じ計算。範囲外は NaN。
        /// </summary>
        double Bilinear(Vector3 world, Func<int, int, double> h)
        {
            int res = terrain.TerrainDataResolution;
            var size = terrain.TerrainData.size;
            var pos = terrain.Terrain.transform.position;
            double fx = (world.x - pos.x) / size.x * (res - 1), fz = (world.z - pos.z) / size.z * (res - 1);
            if (fx < 0 || fz < 0 || fx > res - 1 || fz > res - 1) return double.NaN;
            int ix = Math.Min((int)Math.Floor(fx), res - 2), iz = Math.Min((int)Math.Floor(fz), res - 2);
            double ux = fx - ix, uz = fz - iz;
            // Unity の番号 (ix, iz) → AGX の番号 (res − 1 − ix, res − 1 − iz)
            double h00 = h(res - 1 - ix, res - 1 - iz), h10 = h(res - 2 - ix, res - 1 - iz);
            double h01 = h(res - 1 - ix, res - 2 - iz), h11 = h(res - 2 - ix, res - 2 - iz);
            return pos.y + (1 - ux) * (1 - uz) * h00 + ux * (1 - uz) * h10 + (1 - ux) * uz * h01 + ux * uz * h11;
        }

        static string F(double v) => v.ToString("G7", CultureInfo.InvariantCulture);
    }
}
