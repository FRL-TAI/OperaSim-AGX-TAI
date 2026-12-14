using System.Collections.Generic;
using RosMessageTypes.Std;
using Unity.Robotics.ROSTCPConnector;
using UnityEngine;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// Play 中、Game ビューの右上に自動制御（推定）の状態と推定値 (c, φ) を表示する。
    /// GameObject は既定で無効。映像を撮るときに Inspector で有効にする。
    ///   /estimation/state : std_msgs/String（"maneuver" / "estimating" / "realtime"）
    ///   /estimation/soil  : std_msgs/Float32MultiArray（[c (Pa), φ (deg)]。表示も Pa・deg）
    /// 受け取った値は static に持ち、シーンの読み込み直しをまたいで残す。
    /// </summary>
    public class AutonomousControlOverlay : MonoBehaviour
    {
        [SerializeField] string stateTopic = "/estimation/state";
        [SerializeField] string soilTopic = "/estimation/soil";
        [SerializeField] int fontSize = 16;
        [SerializeField] float minWidth = 300f;
        [SerializeField] float margin = 12f;

        static readonly Dictionary<string, string> StateText = new Dictionary<string, string>
        {
            { "maneuver",   "Performing estimation maneuver (c, φ)" },
            { "estimating", "Estimating (c, φ)" },
            { "realtime",   "Real-time compaction & soil estimation" },   // 未実装の段（文だけ）
        };
        const string NoValue = "—";

        static string lastState;
        static bool hasSoil;
        static float lastCohesionPa, lastFrictionDeg;

        ROSConnection ros;
        OverlayPanel panel;
        float stateWidth;
        readonly List<OverlayPanel.Row> rows = new List<OverlayPanel.Row>();

        void OnEnable()
        {
            ros = ROSConnection.GetOrCreateInstance();
            ros.Subscribe<StringMsg>(stateTopic, OnState);
            ros.Subscribe<Float32MultiArrayMsg>(soilTopic, OnSoil);
        }

        // 無効にしたとき・破棄されるとき（シーンの読み込み直し）に解除する。
        // ROSConnection はシーンをまたいで残るので、解除しないと破棄された古いオブジェクトに届く
        void OnDisable()
        {
            if (ros == null) return;
            ros.Unsubscribe(stateTopic);
            ros.Unsubscribe(soilTopic);
        }

        static void OnState(StringMsg msg) => lastState = msg.data?.Trim();

        static void OnSoil(Float32MultiArrayMsg msg)
        {
            if (msg.data == null || msg.data.Length < 2) return;
            lastCohesionPa = msg.data[0];
            lastFrictionDeg = msg.data[1];
            hasSoil = true;
        }

        void OnGUI()
        {
            if (panel == null)
            {
                panel = new OverlayPanel(fontSize);
                // 状態の文の長さでパネルの幅が変わらないよう、いちばん長い文に合わせる
                foreach (var t in StateText.Values)
                    stateWidth = Mathf.Max(stateWidth, panel.Width($"<b>{t}</b>"));
            }

            string state = NoValue;
            if (!string.IsNullOrEmpty(lastState))
                state = StateText.TryGetValue(lastState, out var t) ? t : lastState;

            rows.Clear();
            rows.Add(OverlayPanel.Row.Item("State", $"<b>{state}</b>"));
            rows.Add(OverlayPanel.Row.Note(""));   // State と Estimation の間を1行あける
            rows.Add(OverlayPanel.Row.Section("Estimation"));
            // 書き方と単位は「Data Collection」のパネルにそろえる
            rows.Add(OverlayPanel.Row.Item("Cohesion c", hasSoil ? $"{lastCohesionPa:F0} Pa" : NoValue, indent: true));
            rows.Add(OverlayPanel.Row.Item("Friction angle φ", hasSoil ? $"{lastFrictionDeg:F1} deg" : NoValue, indent: true));

            panel.Draw(OverlayPanel.Corner.TopRight, margin, minWidth, "Autonomous Control", rows, stateWidth);
        }
    }
}
