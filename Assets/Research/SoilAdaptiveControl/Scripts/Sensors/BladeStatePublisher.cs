using System.Collections.Generic;
using UnityEngine;
using AGXUnity;
using AGXUnity.Model;
using AGXUnity.Utils;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 排土板そのものの状態を std_msgs/Float64MultiArray で配信する（MachineSensors に付ける）
    /// （notes decisions/2026-12-20_blade_stateを排土板と周りの土の2つのトピックに分ける.md）。
    ///   topicName（/d37pxi_24/blade_state） : sim_time、F_*・T_pen_*、edge_*、blade_width、blade_alpha_deg（24 個）
    /// 各値の名前を layout.dim[0].label にカンマ区切りで入れるので、受信側は名前で値を取り出せる。
    ///
    /// /sim/earthmoving_truth（シミュレーションの真値）は EarthmovingTruthPublisher（SimTruth）に分けた。
    /// どちらも PostStepForward で Time.fixedTimeAsDouble を sim_time に入れ、同じ周期の判定で送るので、
    /// 同じ publishRate なら同じステップ・同じ sim_time になる（bull_ope はこの sim_time で 2 つを突き合わせる）。
    ///
    /// 力は base_link 基準の ROS FLU 座標（x:前, y:左, z:上）。
    /// 位置は Unity のワールド座標を ROS の並び（x = Unity z, y = -Unity x, z = Unity y）にしたもの。
    /// </summary>
    public class BladeStatePublisher : MonoBehaviour
    {
        [Header("AGX")]
        [SerializeField] DeformableTerrainShovel shovel;
        [SerializeField] Transform referenceFrame;   // base_link

        [Header("ログ")]
        [SerializeField] int timingLogInterval = 500;     // この回数の配信ごとに、配信全体の処理時間を Console に出す（0 で出さない）

        [Header("ROS")]
        [SerializeField] string topicName = "/d37pxi_24/blade_state";
        [SerializeField] float publishRate = 50f;

        ROSConnection ros;
        double lastPublishTime = double.NegativeInfinity;
        readonly List<string> names = new List<string>();
        readonly List<double> values = new List<double>();
        string namesLabel = null;       // 排土板の値（blade_state）の名前

        readonly System.Diagnostics.Stopwatch totalWatch = new System.Diagnostics.Stopwatch();
        double totalTimeSum = 0, totalTimeMax = 0;
        int timeCount = 0;

        void Start()
        {
            ros = ROSConnection.GetOrCreateInstance();
            ros.RegisterPublisher<Float64MultiArrayMsg>(topicName);
            Simulation.Instance.StepCallbacks.PostStepForward += OnPostStepForward;
        }

        void OnDestroy()
        {
            if (Simulation.HasInstance)
                Simulation.Instance.StepCallbacks.PostStepForward -= OnPostStepForward;
        }

        void Add(string name, double v) { if (namesLabel == null) names.Add(name); values.Add(v); }
        void Add(string prefix, Vector3 v) { Add(prefix + "_x", v.x); Add(prefix + "_y", v.y); Add(prefix + "_z", v.z); }

        void OnPostStepForward()
        {
            var s = shovel != null ? shovel.Native : null;
            if (s == null) return;

            double time = Time.fixedTimeAsDouble;
            // 1ステップ（Time.fixedDeltaTime）は浮動小数点の誤差で 0.02 よりわずかに小さいことがあり、
            // 余裕なしで比べると1ステップおきに配信が飛ばされて 25 Hz になる
            // 半ステップ分の余裕を持たせて、50 Hz の設定なら毎ステップ配信されるようにする
            if (time - lastPublishTime < 1.0 / publishRate - 0.5 * Time.fixedDeltaTime) return;
            lastPublishTime = time;
            values.Clear();
            totalWatch.Restart();

            Add("sim_time", time);

            // ---- 排土板にかかる力（AGX 2.42 の Shovel の API。2.37 の Terrain.getXxx(shovel) とビット単位で同じ値（T82）。符号は ShowForces と同じ）----
            var fPen = new agx.Vec3();
            var tPen = new agx.Vec3();
            s.getPenetrationForce(ref fPen, ref tPen);
            // 4つとも「排土板が土から受ける力」にそろえる。AGX の API はいずれもこの向きの値を返すので、符号を反転しない。
            // AGXUnity の ShowForces は Separation / Deformation / Contact だけを反転して表示しているが、そのまま使うと Penetration と向きが逆になる
            Vector3 pen = ToBaseFLU(fPen);
            Vector3 sep = ToBaseFLU(s.getSeparationContactForce());
            Vector3 def = ToBaseFLU(s.getDeformationContactForce());
            Vector3 con = ToBaseFLU(s.getContactForce());
            Add("F_total", pen + sep + def + con);
            Add("F_pen", pen);
            Add("F_sep", sep);
            Add("F_def", def);
            Add("F_con", con);
            Add("T_pen", ToBaseFLU(tPen));

            // ---- 刃先と排土板の姿勢 ----
            Vector3 edgeMid = SoilSimUtils.CuttingEdge(shovel, out var edgeStart, out var edgeEnd);
            Vector3 bladeVec = SoilSimUtils.TopEdgeMid(shovel) - edgeMid;
            Add("edge_x", edgeMid.z); Add("edge_y", -edgeMid.x); Add("edge_z", edgeMid.y);
            Add("blade_width", Vector3.Distance(edgeStart, edgeEnd));
            Add("blade_alpha_deg", Mathf.Atan2(Vector3.Dot(bladeVec, Vector3.up),
                                               -Vector3.Dot(bladeVec, referenceFrame.forward)) * Mathf.Rad2Deg);

            if (namesLabel == null) namesLabel = string.Join(",", names);
            ros.Publish(topicName, MakeMsg(namesLabel, values.ToArray()));
            totalWatch.Stop();
            LogTiming();
        }

        static Float64MultiArrayMsg MakeMsg(string label, double[] data) => new Float64MultiArrayMsg
        {
            layout = new MultiArrayLayoutMsg
            {
                dim = new[] { new MultiArrayDimensionMsg { label = label, size = (uint)data.Length, stride = (uint)data.Length } },
                data_offset = 0
            },
            data = data
        };

        void LogTiming()
        {
            if (timingLogInterval <= 0) return;
            double a = totalWatch.Elapsed.TotalMilliseconds;
            totalTimeSum += a; totalTimeMax = System.Math.Max(totalTimeMax, a);
            if (++timeCount < timingLogInterval) return;
            Debug.Log($"BladeStatePublisher: {timeCount} 回の平均 配信全体 {totalTimeSum / timeCount:F3} ms（最大 {totalTimeMax:F3} ms）"
                      + $"（1ステップ {Time.fixedDeltaTime * 1000:F1} ms）");
            totalTimeSum = totalTimeMax = 0; timeCount = 0;
        }

        // AGX ワールド座標のベクトル → Unity → base_link 基準 → ROS FLU
        Vector3 ToBaseFLU(agx.Vec3 agxWorld)
        {
            Vector3 world = agxWorld.ToHandedVector3();
            Vector3 local = referenceFrame.InverseTransformDirection(world);
            return new Vector3(local.z, -local.x, local.y);
        }
    }
}
