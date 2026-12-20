using UnityEngine;
using AGXUnity;
using AGXUnity.Model;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 推定器に効きそうなマクロな量（シミュレーションの真値）を std_msgs/Float64MultiArray で配信する（SimTruth に付ける）
    /// （notes decisions/2026-12-20_soil_truthを推定器に効きそうなマクロな量だけにしearthmoving_truthとする.md、T83b7）。
    ///   topicName（/sim/earthmoving_truth）: 7 個
    ///     sim_time          : blade_state と同じ値 [s]
    ///     wedge_mass        : 土塊（soil aggregate）の質量 [kg]、PRIMARY（Shovel.getSoilAggregateMass）
    ///     front_flow_mass   : 刃が押している流動土の質量 [kg]（Shovel.getDynamicMass。範囲は AGX の内部の定義）
    ///     inner_fill_ratio  : inner shape が流動土で埋まった割合 [-]（Shovel.getDeadLoadFraction）
    ///     pile_static_mass  : V_pile の範囲で、最初のステップより増えた静止土の質量 [kg]（PileVolume.StaticMass）
    ///     pile_flow_mass    : V_pile の範囲の粒子の質量 [kg]（PileVolume.FlowMass）
    ///     cut_volume_step   : 直前のステップに静止土から流動土に変わった体積 [m3]（Terrain.getLastExcavatedVolume、地形全体）
    /// 名前は layout.dim[0].label にカンマ区切りで入れる。
    ///
    /// 2026-12-21 に BladeStatePublisher から分けた（計算は変えていない）。
    /// BladeStatePublisher と同じく PostStepForward で Time.fixedTimeAsDouble を sim_time に入れ、同じ周期の判定で送るので、
    /// 同じ publishRate なら blade_state と同じステップ・同じ sim_time になる（bull_ope はこの sim_time で突き合わせる）。
    /// publishRate は BladeStatePublisher と同じ値にしておくこと。
    ///
    /// pile_static_mass は Player Settings の Scripting Define Symbols の AGX_GRID_CONTROL が無効なら NaN（このプロジェクトでは定義済み）。
    /// </summary>
    public class EarthmovingTruthPublisher : MonoBehaviour
    {
        [Header("AGX")]
        [SerializeField] DeformableTerrain terrain;
        [SerializeField] DeformableTerrainShovel shovel;
        [SerializeField] Transform referenceFrame;   // base_link（前方の向きに使う）

        [Header("土の山の範囲（PileVolume）")]
        [SerializeField] float pileFrontLength = 2.0f;    // 刃先から前方の範囲 [m]
        [SerializeField] float pileHalfWidth = 1.48f;     // 横の範囲（排土板の中心から）[m]

        [Header("ROS")]
        [SerializeField] string topicName = "/sim/earthmoving_truth";
        [SerializeField] float publishRate = 50f;        // BladeStatePublisher と同じ値にする

        const string NamesLabel = "sim_time,wedge_mass,front_flow_mass,inner_fill_ratio,pile_static_mass,pile_flow_mass,cut_volume_step";

        ROSConnection ros;
        double lastPublishTime = double.NegativeInfinity;
        PileVolume pile;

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

        void OnPostStepForward()
        {
            var t = terrain != null ? terrain.Native : null;
            var s = shovel != null ? shovel.Native : null;
            if (t == null || s == null) return;

            double time = Time.fixedTimeAsDouble;
            // BladeStatePublisher と同じ判定（半ステップ分の余裕で、50 Hz の設定なら毎ステップ配信する）
            if (time - lastPublishTime < 1.0 / publishRate - 0.5 * Time.fixedDeltaTime) return;
            lastPublishTime = time;

            Vector3 edgeMid = SoilSimUtils.CuttingEdge(shovel, out _, out _);
            if (pile == null) pile = new PileVolume(terrain);
            pile.FrontLength = pileFrontLength;
            pile.HalfWidth = pileHalfWidth;
            pile.Update(edgeMid, SoilSimUtils.TopEdgeMid(shovel), referenceFrame.forward);
            bool pv = pile.Valid;
            var data = new double[]
            {
                time,
                s.getSoilAggregateMass(agxTerrain.Shovel.ExcavationMode.PRIMARY),
                s.getDynamicMass(),
                s.getDeadLoadFraction(),
                pv ? pile.StaticMass : double.NaN,
                pv ? pile.FlowMass : double.NaN,
                t.getLastExcavatedVolume(),
            };

            ros.Publish(topicName, new Float64MultiArrayMsg
            {
                layout = new MultiArrayLayoutMsg
                {
                    dim = new[] { new MultiArrayDimensionMsg { label = NamesLabel, size = (uint)data.Length, stride = (uint)data.Length } },
                    data_offset = 0
                },
                data = data
            });
        }
    }
}
