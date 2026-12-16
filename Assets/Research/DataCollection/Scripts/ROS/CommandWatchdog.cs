using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using RosMessageTypes.Com3;
using RosMessageTypes.Geometry;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 走行・排土板の指令の見張り（T83a3）。
    ///
    /// なぜ要るか：
    ///   BulldozerInput は、ROS から最後に受け取った指令（/…/cmd_vel、/…/blade_cmd）を、新しい指令が来るまで毎ステップ使い続ける
    ///   （MessageSubscriptionHandler が最後のメッセージを保持する）。ROS 側が停止の指令を送らずに落ちると
    ///   （ノードの強制終了・ROS-TCP-Endpoint の停止・TCP の切断など）、最後の走行の指令のままブルドーザが走り続ける。
    ///
    /// 何をするか：
    ///   最後に受け取った指令が 0 でない（走っている・排土板を動かしている）のに、新しい指令がシミュレーション時刻で
    ///   timeout [s] 来なければ、その指令を 0 にする（走行：速度 0・旋回 0、排土板：速度の指令 0 でその場に保つ）。
    ///   0 にした時は "[CommandWatchdog] TRIPPED" をログに出す。最後の指令が 0 のとき（エピソードの間・setup 中など）は何もしない。
    ///   bull_ope は走行中・排土板を動かしている間、指令を 0.05 s（シミュレーション時刻）ごとに送り、止める前に必ず 0 を送るので、
    ///   普通の収集では働かない。
    ///
    /// 0 にするやり方：
    ///   受け取った指令のメッセージ（TrackMessageSubscriber.VelocityCmd・BulldozerBladeSubscriber.BladeCmd）は、
    ///   MessageSubscriptionHandler が保持している最後のメッセージと同じオブジェクトなので、その中身を 0 に書き換える。
    ///   新しい指令が来れば、それに置き換わる。本家のスクリプトは変えない。
    ///   （DataCollectionScene の購読は useTimeCorrectedValues = 0 で、最後のメッセージをそのまま使う。）
    ///
    /// 時刻はシミュレーション時刻（Time.fixedTimeAsDouble）。Unity が重くて物理が進まない間は働かない。
    /// 読み込み直しのたびに、BulldozerInput のある GameObject に自分で付く（GameObject は増やさない）。
    /// 読み込み直し（このコンポーネントが消える時）に、動いている間の指令の間隔の最大を "[CommandWatchdog] stats" としてログに出す。
    /// 働いた後は、機体の水平の速さ（TrackTwistCommandConvertor.trackLink の位置の変化）を 0・0.5・1・2・3 s 後に
    /// "[CommandWatchdog] after trip" としてログに出す（止まったかの確かめ）。
    /// </summary>
    public class CommandWatchdog : MonoBehaviour
    {
        [Tooltip("指令が来ないまま止めるまでの時間 [s]（シミュレーション時刻）。bull_ope の制御周期 0.05 s の 10 倍")]
        public double timeout = 0.5;

        const double Eps = 1e-9;
        BulldozerInput input;
        TwistMsg lastVel;
        JointCmdMsg lastBlade;
        double lastVelTime = double.NaN, lastBladeTime = double.NaN;
        bool velArmed, bladeArmed;
        double maxVelGap, maxBladeGap;
        int nVel, nBlade, nTrips;
        Transform body;
        Vector3 lastPos;
        double tripTime = double.NaN;
        int nextReport;
        static readonly double[] ReportAt = { 0.0, 0.5, 1.0, 2.0, 3.0 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var bi in FindObjectsOfType<BulldozerInput>())
                if (bi.GetComponent<CommandWatchdog>() == null)
                    bi.gameObject.AddComponent<CommandWatchdog>();
        }

        void Awake()
        {
            input = GetComponent<BulldozerInput>();
            var conv = GetComponentInChildren<TrackTwistCommandConvertor>();
            body = conv != null && conv.trackLink != null ? conv.trackLink.transform : transform;
            lastPos = body.position;
        }

        void ReportSpeed(double now)
        {
            var p = body.position;
            var d = p - lastPos; d.y = 0f;
            double speed = d.magnitude / Time.fixedDeltaTime;
            lastPos = p;
            if (double.IsNaN(tripTime) || nextReport >= ReportAt.Length) return;
            if (now - tripTime >= ReportAt[nextReport] - 0.5 * Time.fixedDeltaTime)
            {
                Debug.Log($"[CommandWatchdog] after trip: t+{now - tripTime:F2} s (sim time {now:F2}) horizontal speed={speed:F4} m/s");
                nextReport++;
            }
        }

        static bool Moving(TwistMsg v) =>
            v != null && (Math.Abs(v.linear.x) > Eps || Math.Abs(v.linear.y) > Eps || Math.Abs(v.linear.z) > Eps ||
                          Math.Abs(v.angular.x) > Eps || Math.Abs(v.angular.y) > Eps || Math.Abs(v.angular.z) > Eps);

        static bool Moving(JointCmdMsg b)
        {
            // 速度の指令（control_type 1）で 0 でないものがあるときだけ。位置の指令はその位置で止まるので見張らない
            if (b == null || b.control_type != 1 || b.velocity == null) return false;
            foreach (var x in b.velocity) if (Math.Abs(x) > Eps) return true;
            return false;
        }

        void FixedUpdate()
        {
            if (input == null || input.trackSubscriber == null || input.BladeSubscriber == null) return;
            double now = Time.fixedTimeAsDouble;
            ReportSpeed(now);

            var v = input.trackSubscriber.VelocityCmd;
            if (!ReferenceEquals(v, lastVel))            // 新しい指令が来た
            {
                if (velArmed && !double.IsNaN(lastVelTime)) maxVelGap = Math.Max(maxVelGap, now - lastVelTime);
                lastVel = v; lastVelTime = now; nVel++;
            }
            velArmed = Moving(v);

            var b = input.BladeSubscriber.BladeCmd;
            if (!ReferenceEquals(b, lastBlade))
            {
                if (bladeArmed && !double.IsNaN(lastBladeTime)) maxBladeGap = Math.Max(maxBladeGap, now - lastBladeTime);
                lastBlade = b; lastBladeTime = now; nBlade++;
            }
            bladeArmed = Moving(b);

            if (velArmed && now - lastVelTime > timeout)
            {
                Debug.LogWarning($"[CommandWatchdog] TRIPPED cmd_vel: no command for {now - lastVelTime:F2} s (sim time {now:F2}). " +
                                 $"Last command v={v.linear.x:F3} m/s, w={v.angular.z:F4} rad/s -> set to 0");
                v.linear.x = v.linear.y = v.linear.z = 0.0;
                v.angular.x = v.angular.y = v.angular.z = 0.0;
                velArmed = false; nTrips++;
                tripTime = now; nextReport = 0;
            }
            if (bladeArmed && now - lastBladeTime > timeout)
            {
                Debug.LogWarning($"[CommandWatchdog] TRIPPED blade_cmd: no command for {now - lastBladeTime:F2} s (sim time {now:F2}). " +
                                 $"Last velocity command [{string.Join(", ", b.velocity)}] -> set to 0 (hold)");
                for (int i = 0; i < b.velocity.Length; i++) b.velocity[i] = 0.0;
                bladeArmed = false; nTrips++;
                if (double.IsNaN(tripTime)) { tripTime = now; nextReport = 0; }
            }
        }

        void OnDestroy()
        {
            Debug.Log($"[CommandWatchdog] stats: max gap while moving cmd_vel={maxVelGap:F3} s, blade_cmd={maxBladeGap:F3} s, " +
                      $"messages cmd_vel={nVel} blade_cmd={nBlade}, trips={nTrips}, timeout={timeout} s");
        }
    }
}
