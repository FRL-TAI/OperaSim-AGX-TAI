using System;
using UnityEngine;
using AGXUnity.Model;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 付ける GameObject：SimControl（シーンの「------ RESEARCH ------」の下）。
    /// データ収集のエピソード管理。
    ///
    /// 受信 /sim/episode_cmd （std_msgs/String, JSON）
    ///   {"command":"setup", "request_id":…, "run_name":…, "episode_name":…, "episode_index":…, "total_episodes":…,
    ///    "soil":{"cohesion":Pa, "friction_angle_deg":deg, "density":kg/m3, "swell_factor":…, "youngs_modulus":Pa,
    ///            "hardening_ke":…, "hardening_ne":…, "max_density":kg/m3},
    ///    "terrain_ops":[{"type":"compaction_rect", "x_start":…, "x_end":…, "y_min":…, "y_max":…, "value":…, "depth":…},
    ///                   {"type":"loose_layer_rect", "x_start":…, "x_end":…, "y_min":…, "y_max":…, "value":厚さ},
    ///                   {"type":"loose_cone", "x":…, "y":…, "height":…, "radius":…}]}
    ///     → 土質パラメータを設定 → 粒子を削除 → 地形の高さ（と締固め）をリセット → 地形を加工
    ///     soil の負の値は「変更しない」。ただし maxDensity は、max_density を指定しなければ
    ///     MaxDensityPerDensity × ρ（設定後の density）にする（締固めの上限をどの ρ でも同じ比にする。案D）。
    ///     terrain_ops の座標は開始時の刃先中点が原点、x:前方, y:左方 [m]。届いた順に加工する
    ///     （締固めと土を積む加工を組み合わせるときは「締固め → 土を積む」の順に並べる。積んだ土を締め固めないため）。
    ///     compaction_rect：範囲の地表から depth [m] までの締固めの程度を value にする。
    ///     loose_layer_rect：範囲に厚さ value [m] の緩い土（締固めの程度 1/膨張率）を積む。
    ///     loose_cone：中心 (x, y)・高さ height・底面の半径 radius [m] の円錐の形に緩い土を積む。マスの厚さは、
    ///       中心からの水平距離 r で height × max(0, 1 − r/radius)。radius は必須（0 以下はエラー）。
    ///     JsonUtility では送られなかったフィールドは 0 になるので、ROS 側は type ごとに使うフィールドだけを送る。
    ///     run_name は実行の名前（ROS 側の出力のフォルダ名、例 run_20261221_035643_reload50）。
    ///     Editor.log の setup の行に書き、check_watchdog.py が (run, request_id) で引く（R3。なくてもよい）。
    ///   {"command":"phase", "phase":"running"}  → 表示用の進行状況だけ更新
    ///   {"command":"reload"}                     → シーンを読み込み直す（SceneReloader を使う）
    ///
    /// 送信 /sim/episode_status （std_msgs/String, JSON）, 既定 5 Hz と、指令の処理直後
    ///   AGX 本体から読み戻した土質パラメータ、地形の加工の結果、直近に処理した request_id など
    ///   boot_id：シーンが立ち上がるたびに変わる番号。ROS 側はこれが変わったことで読み込み直しの完了を知る
    ///
    /// terrain_ops（締固めの操作）は Scripting Define Symbols に AGX_GRID_CONTROL を定義したときだけ有効。
    ///
    /// logMaterials が true のとき、setup の直後と phase "raising" で、材料・接触材料・粒子の値を
    /// Console に出す（MaterialReadout。読むだけで物理は変えない）。
    /// </summary>
    public class SimEpisodeManager : MonoBehaviour
    {
        [Serializable] public class SoilSpec
        {
            public double cohesion = -1, friction_angle_deg = -1, density = -1, swell_factor = -1, youngs_modulus = -1;
            public double hardening_ke = -1, hardening_ne = -1;
            public double max_density = -1;   // 締固めの上限の密度 maxDensity [kg/m3] の上書き（実験用。負なら MaxDensityPerDensity·ρ）
        }

        [Serializable] public class TerrainOp
        {
            public string type;
            public float x_start, x_end, y_min, y_max, value, depth;   // compaction_rect・loose_layer_rect
            public float x, y, height, radius;                          // loose_cone（T83b10）
        }

        [Serializable] public class EpisodeCommand
        {
            public string command;
            public int request_id;
            public string run_name;      // 実行の名前（R3。古い ROS 側は送らないので空になりうる）
            public string episode_name;
            public int episode_index;
            public int total_episodes;
            public string phase;
            public SoilSpec soil;
            public TerrainOp[] terrain_ops;
        }

        [Serializable] public class EpisodeStatus
        {
            public int boot_id;          // シーンが立ち上がるたびに変わる番号
            public int request_id;
            public string episode_name;
            public int episode_index;
            public int total_episodes;
            public string phase;
            public double cohesion, friction_angle_deg, density, swell_factor, youngs_modulus;
            public double hardening_ke, hardening_ne;
            public double max_density;
            public int ops_requested;
            public bool ops_applied;
            public int ops_cells;
            public bool grid_control_enabled;
            public int reset_count;
            public double sim_time;
            public string error;
            public string agx_version;       // AGX Dynamics の版（agx.agxSWIG.agxGetVersion）
            public string agxunity_version;  // AGXUnity の版（Assets/AGXUnity/package.json の version）
        }

        [SerializeField] DeformableTerrain terrain;
        [SerializeField] DeformableTerrainShovel shovel;   // 地形の加工の原点（刃先）に使う
        [SerializeField] Transform referenceFrame;         // base_link（前方向に使う）
        [SerializeField] string cmdTopic = "/sim/episode_cmd";
        [SerializeField] string statusTopic = "/sim/episode_status";
        [SerializeField] float statusRate = 5f;
        [SerializeField] bool logMaterials = true;         // setup のたびに材料・接触材料を Console に出す（MaterialReadout）
        [SerializeField] bool logConeColumns = false;      // loose_cone を含む setup の後に柱の締固めを Console に出す（T83b10 の確かめ用）

        /// <summary>maxDensity/ρ の比（締固めの程度の上限）。dirt_1 の maxDensity 2,000 / ρ 1,474 ≈ 1.357。
        /// 固定のパラメータで、同定の対象にしない（notes decisions/2026-11-17_maxDensityをρに比例させる.md）</summary>
        public const double MaxDensityPerDensity = 2000.0 / 1474.0;

        public EpisodeStatus Status { get; } = new EpisodeStatus { request_id = -1, episode_name = "-", episode_index = -1, phase = "idle", error = "" };

        public static bool GridControlEnabled
        {
#if AGX_GRID_CONTROL
            get { return true; }
#else
            get { return false; }
#endif
        }

        ROSConnection ros;
        float lastStatusTime = -999f;
        bool reloading = false;          // 読み込み直しを始めたら、このオブジェクトは何もしない

        static string AgxVersion()
        {
            try { return agx.agxSWIG.agxGetVersion(false); }
            catch (Exception e) { return "unknown: " + e.Message; }
        }

        static string AgxUnityVersion()
        {
            try
            {
                var json = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "AGXUnity", "package.json"));
                var m = System.Text.RegularExpressions.Regex.Match(json, "\"version\"\\s*:\\s*\"([^\"]+)\"");
                return m.Success ? m.Groups[1].Value : "unknown";
            }
            catch (Exception e) { return "unknown: " + e.Message; }
        }

        void Start()
        {
            // シーンが立ち上がるたびに新しい番号を作る（System.Random と区別するため UnityEngine. を付ける）
            Status.boot_id = UnityEngine.Random.Range(1, int.MaxValue);
            Status.agx_version = AgxVersion();
            Status.agxunity_version = AgxUnityVersion();

            ros = ROSConnection.GetOrCreateInstance();
            ros.Subscribe<StringMsg>(cmdTopic, OnEpisodeCmd);
            ros.RegisterPublisher<StringMsg>(statusTopic);
            Status.grid_control_enabled = GridControlEnabled;
        }

        void OnEpisodeCmd(StringMsg msg)
        {
            EpisodeCommand cmd = null;
            try
            {
                cmd = JsonUtility.FromJson<EpisodeCommand>(msg.data);
                switch (cmd.command)
                {
                    case "setup":
                        if (cmd.request_id == Status.request_id) return;   // 再送された同じ指令は無視
                        Setup(cmd);
                        Status.request_id = cmd.request_id;
                        break;
                    case "phase":
                        Status.phase = cmd.phase;
                        if (logMaterials && cmd.phase == "raising")   // 排土板の前に粒子が残っている時点
                            MaterialReadout.LogParticles(terrain, Status.episode_name);
                        break;
                    case "reload":                       // シーンを読み込み直す
                        if (reloading) return;           // 読み込み直しの途中に届いた指令は無視
                        reloading = true;
                        Status.phase = "reloading";
                        SceneReloader.Reload();          // 実際の読み込み直しは次のフレームで行われる
                        return;                          // このオブジェクトは破棄されるので、状態は送らない
                    default:
                        Debug.LogWarning($"SimEpisodeManager: 不明なコマンド {cmd.command}");
                        break;
                }
            }
            catch (Exception e)
            {
                Status.error = e.Message;
                // setup の失敗も、その指令の request_id を付けて返す。
                // 付けないと ROS 側はエラーの内容を受け取れず、単なる時間切れに見えてしまう
                if (cmd != null && cmd.command == "setup")
                    Status.request_id = cmd.request_id;
                Debug.LogException(e);
            }
            PublishStatus();
        }

        void Setup(EpisodeCommand cmd)
        {
            if (terrain == null || terrain.Native == null)
                throw new InvalidOperationException("地形が初期化されていません");

            Status.error = "";
            Status.episode_name = cmd.episode_name;
            Status.episode_index = cmd.episode_index;
            Status.total_episodes = cmd.total_episodes;
            Status.phase = string.IsNullOrEmpty(cmd.phase) ? "setup" : cmd.phase;

            ApplySoil(cmd.soil);
            RemoveAllParticles();
            terrain.ResetHeights();   // 内部で setHeights を呼ぶ。締固めもリセットされる（AGX マニュアル FAQ）
            Status.reset_count++;

            var ops = cmd.terrain_ops ?? new TerrainOp[0];
            Status.ops_requested = ops.Length;
            Status.ops_cells = 0;
            Status.ops_applied = ops.Length == 0 || ApplyTerrainOps(ops);

            // 材料・接触材料・土の設定を Console に出す（読むだけ。物理は変えない）
            if (logMaterials)
                MaterialReadout.LogSetup(terrain, shovel, cmd.episode_name, cmd.request_id, cmd.run_name);
        }

        void ApplySoil(SoilSpec s)
        {
            if (s == null) return;
            // Inspector の材料アセットは書き換えず、AGX 本体の材料だけを変更する（角度はラジアン）
            var bulk = terrain.Native.getTerrainMaterial().getBulkProperties();
            // maxDensity は density より先に設定する（density が古い maxDensity を超える場合に備える）。
            // 上書きがなければ、設定後の density（指定がなければ今の値）の MaxDensityPerDensity 倍にする（案D）
            double rho = s.density > 0 ? s.density : bulk.getDensity();
            bulk.setMaximumDensity(s.max_density > 0 ? s.max_density : MaxDensityPerDensity * rho);
            if (s.cohesion >= 0) bulk.setCohesion(s.cohesion);
            if (s.friction_angle_deg >= 0) bulk.setFrictionAngle(s.friction_angle_deg * Mathf.Deg2Rad);
            if (s.density > 0) bulk.setDensity(s.density);
            if (s.swell_factor > 0) bulk.setSwellFactor(s.swell_factor);
            if (s.youngs_modulus > 0) bulk.setYoungsModulus(s.youngs_modulus);

            var comp = terrain.Native.getTerrainMaterial().getCompactionProperties();
            if (s.hardening_ke >= 0) comp.setHardeningConstantKE(s.hardening_ke);
            if (s.hardening_ne >= 0) comp.setHardeningConstantNE(s.hardening_ne);
        }

        void RemoveAllParticles()
        {
            // AGX マニュアル 23.22（FAQ）の方法
            var soil = terrain.GetSoilSimulationInterface();
            var particles = terrain.GetParticles();
            if (soil == null || particles == null) return;

            // AGX の配列は size() で要素数、at(i) で i 番目の要素を取り出す
            // （AGXUnity の DeformableTerrainParticleRenderer.cs と同じ扱い）
            int n = (int)particles.size();
            for (int i = n - 1; i >= 0; i--)
                soil.removeSoilParticle(particles.at((uint)i));
        }

        bool ApplyTerrainOps(TerrainOp[] ops)
        {
#if AGX_GRID_CONTROL
            var grid = terrain.Native.getTerrainGridControl();
            Vector3 origin = SoilSimUtils.CuttingEdge(shovel, out _, out _);
            Vector3 fwd = referenceFrame.forward;
            float swell = (float)terrain.Native.getTerrainMaterial().getBulkProperties().getSwellFactor();
            foreach (var op in ops)
            {
                int n;
                switch (op.type)
                {
                    case "compaction_rect":
                        n = SoilSimUtils.ForEachCellInRect(terrain, origin, fwd, op.x_start, op.x_end, op.y_min, op.y_max,
                            idx => grid.setSurfaceCompactionToDepth(idx, op.value, op.depth));
                        break;
                    case "loose_layer_rect":
                        n = SoilSimUtils.ForEachCellInRect(terrain, origin, fwd, op.x_start, op.x_end, op.y_min, op.y_max,
                            idx => grid.addSolidOccupancyLayerInColum(idx, op.value, 1.0f / swell, true));
                        break;
                    case "loose_cone":
                        if (!(op.radius > 0f))
                        {
                            Status.error = "loose_cone の radius が 0 以下";
                            return false;
                        }
                        n = 0;
                        SoilSimUtils.ForEachCellInCircle(terrain, origin, fwd, op.x, op.y, op.radius, (idx, r) =>
                        {
                            float t = op.height * Mathf.Max(0f, 1f - r / op.radius);
                            if (t <= 0f) return;
                            grid.addSolidOccupancyLayerInColum(idx, t, 1.0f / swell, true);
                            n++;
                        });
                        break;
                    default:
                        Status.error = $"不明な地形の加工: {op.type}";
                        return false;
                }
                if (n == 0)
                {
                    Status.error = $"{op.type} の範囲に地形のマスがありません（地形の外？）";
                    return false;
                }
                Status.ops_cells += n;
            }
            if (logConeColumns && Array.Exists(ops, o => o.type == "loose_cone"))
                LogConeColumns(ops, grid, origin, fwd, swell);
            return true;
#else
            Status.error = "AGX_GRID_CONTROL が無効なため地形の加工を適用できません";
            return false;
#endif
        }

#if AGX_GRID_CONTROL
        /// <summary>
        /// logConeColumns が true のとき、loose_cone を含む setup の直後に、確かめ用に柱の締固めを Editor.log に書く
        /// （T83b10 段4。既定はオフ。加工の中身は変えない。compaction_truth ができたら消すかを決め直す）。
        /// 書く柱：各円錐の中心のマス、各 compaction_rect の中でどの円錐にも入らない代表のマス（範囲の角から 0.5 m 内側）。
        /// 1 行：[SimEpisodeManager] column <名前> (x, y) surface=<z> | z:occupancy:compaction …（地表から下へ 5 マス）
        /// </summary>
        void LogConeColumns(TerrainOp[] ops, agxTerrain.TerrainGridControl grid, Vector3 origin, Vector3 fwd, float swell)
        {
            var probes = new System.Collections.Generic.List<(string name, float x, float y)>();
            foreach (var op in ops)
            {
                if (op.type == "loose_cone")
                    probes.Add(($"cone_center", op.x, op.y));
                else if (op.type == "compaction_rect")
                {
                    foreach (var (px, py) in new[] { (op.x_start + 0.5f, op.y_max - 0.5f), (op.x_start + 0.5f, op.y_min + 0.5f),
                                                     (op.x_end - 0.5f, op.y_max - 0.5f), (op.x_end - 0.5f, op.y_min + 0.5f) })
                    {
                        bool inCone = Array.Exists(ops, c => c.type == "loose_cone"
                            && Mathf.Sqrt((px - c.x) * (px - c.x) + (py - c.y) * (py - c.y)) <= c.radius + 0.4f);
                        if (inCone) continue;
                        probes.Add(("rect_no_cone", px, py));
                        break;
                    }
                }
            }
            foreach (var (name, px, py) in probes)
            {
                agx.Vec2i best = default;
                bool found = false;   // agx.Vec2i は値型なので、見つかったかは別に持つ
                float bestR = float.MaxValue;
                SoilSimUtils.ForEachCellInCircle(terrain, origin, fwd, px, py, 0.25f, (idx, r) =>
                {
                    if (r < bestR) { bestR = r; best = idx; found = true; }
                });
                if (!found) continue;
                int zs = grid.findSurfaceIndex(best);
                var sb = new System.Text.StringBuilder();
                sb.Append($"[SimEpisodeManager] column {name} ({px:F2}, {py:F2}) surface={zs} 1/s={1f / swell:F4} |");
                for (int z = zs; z > zs - 5; z--)
                    sb.Append($" {z}:{grid.getOccupancy(best, z):F3}:{grid.getCompaction(best, z):F4}");
                Debug.Log(sb.ToString());
            }
        }
#endif

        void Update()
        {
            if (reloading) return;               // 読み込み直しの途中は古い状態を送らない
            if (Time.time - lastStatusTime < 1f / statusRate) return;
            PublishStatus();
        }

        // 破棄されるとき（シーンの読み込み直し・Play の停止）にSubscribeを解除する。
        // ROSConnection はシーンをまたいで残る可能性があり、解除しないと
        // 破棄された古い SimEpisodeManager に指令が届いてエラーになる
        void OnDestroy()
        {
            if (ros != null)
                ros.Unsubscribe(cmdTopic);
        }

        void PublishStatus()
        {
            lastStatusTime = Time.time;
            ReadBack();
            ros.Publish(statusTopic, new StringMsg(JsonUtility.ToJson(Status)));
        }

        /// <summary>AGX 本体の現在の材料パラメータを Status に読み戻す</summary>
        void ReadBack()
        {
            Status.sim_time = Time.fixedTimeAsDouble;
            if (terrain == null || terrain.Native == null) return;
            var bulk = terrain.Native.getTerrainMaterial().getBulkProperties();
            Status.cohesion = bulk.getCohesion();
            Status.friction_angle_deg = bulk.getFrictionAngle() * Mathf.Rad2Deg;
            Status.density = bulk.getDensity();
            Status.swell_factor = bulk.getSwellFactor();
            Status.youngs_modulus = bulk.getYoungsModulus();
            Status.max_density = bulk.getMaximumDensity();

            var comp = terrain.Native.getTerrainMaterial().getCompactionProperties();
            Status.hardening_ke = comp.getHardeningConstantKE();
            Status.hardening_ne = comp.getHardeningConstantNE();
        }
    }
}