using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Robotics.ROSTCPConnector;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 付ける GameObject：SimControl（読み込み直しのたびに自分で付く。CommandWatchdog と同じやり方）。
    /// ROS-TCP-Endpoint との接続の見張り（U1。notes の decisions/2026-12-21_Endpointとrequest_idの直し方.md）。
    ///
    /// なぜ要るか（T83b9 段1）：
    ///   つなぎ直しの直後に Unity から届くバイトの区切りがずれ、Endpoint がその接続を閉じたことがあった。
    ///   そのとき Unity（ROS-TCP-Connector）はつなぎ直さず、Play をやり直すまで固まった。
    ///   - 受信のスレッドは、相手が閉じても「データが来ない」と区別できず待ち続けるので、HasConnectionError は false のまま。
    ///   - 接続のスレッドは、失敗のログ（"Connection to … failed"）も出さずに止まっていた（Task.Run の例外は表に出ない見込み）。
    ///   そのため HasConnectionThread・HasConnectionError だけでは見つけられない。
    ///
    /// 何を見るか（パッケージは変えず、公開されているものだけを使う）：
    ///   1. ROSConnection.HasConnectionThread：接続のスレッドを持っているか（Disconnect の後は false）。
    ///   2. ROSConnection.HasConnectionError：接続のスレッドがエラーの状態にあるか。
    ///   3. 答えが返るか：pingInterval ごとに GetTopicAndTypeList（Endpoint にトピックの一覧を問い合わせる syscommand）を送り、
    ///      ROSConnection.LastMessageReceivedRealtime（ROS から何かを受け取った最後の時刻）が silentTimeout より古くないかを見る。
    ///      Endpoint は問い合わせに必ず答えるので、つながっていれば pingInterval ごとに受け取る。
    ///   起動・作り直しの直後 pingDelay [s] は問い合わせず、3 の判定もしない（接続ができた直後の登録と重ねないため）。
    ///
    /// 判定：1〜3 のどれかの異常が errorDuration [s]（実時間）続いたら、接続を作り直す。errorDuration は異常の判定の時間で、待ちの運用ではない。
    /// 作り直し方（段3 の 1 回目で、Disconnect → すぐ Connect では購読が登録し直されないことが分かったため、2 段にした）：
    ///   a. Disconnect() を呼ぶ。古い接続のスレッドは、後始末で購読の「登録を送った」印（RosTopicState.SentSubscriberRegistration）を戻す。
    ///      戻る前に Connect() すると、新しい接続では配信だけが登録され、購読（/sim/episode_cmd など）が登録されない。
    ///   b. 購読のあるトピックの印がすべて戻ったのを見たら、すぐ Connect() を呼ぶ（"[RosConnectionWatchdog] reconnect" を 1 行ログに出す）。
    ///   c. oldThreadTimeout [s] たっても印が戻らなければ（古いスレッドが止まっている）、シーンを読み込み直す（SceneReloader）。
    ///      新しいシーンの ROSConnection は、すべてを登録し直す（"[RosConnectionWatchdog] reload" を 1 行ログに出す）。
    ///      ROS 側の collect_data は、読み込み直しの後に届く episode_status を見て、そのエピソードをやり直す（E3）。
    /// 時刻は実時間（Time.realtimeSinceStartup）。接続はシミュレーションの進みと関係なく動くため。
    /// </summary>
    public class RosConnectionWatchdog : MonoBehaviour
    {
        [Tooltip("トピックの一覧を問い合わせる間隔 [s]（実時間）")]
        public float pingInterval = 1.0f;
        [Tooltip("起動・作り直しの直後に問い合わせを始めるまでの時間 [s]（実時間）。接続ができた直後の登録と重ならないようにする")]
        public float pingDelay = 3.0f;
        [Tooltip("ROS から何も受け取らない時間がこれを超えたら、答えが返らないとみなす [s]（実時間）")]
        public float silentTimeout = 2.0f;
        [Tooltip("異常がこの時間続いたら接続を作り直す [s]（実時間）")]
        public float errorDuration = 5.0f;
        [Tooltip("Disconnect の後、古い接続のスレッドが後始末を済ませるのを待つ上限 [s]（実時間）。超えたらシーンを読み込み直す")]
        public float oldThreadTimeout = 3.0f;

        const string Tag = "[RosConnectionWatchdog]";
        const string HostName = "SimControl";

        ROSConnection ros;
        float startedAt;
        float lastPing = -1f;
        float badSince = -1f;
        float disconnectedAt = -1f;   // a の Disconnect の時刻（b・c を待っている間だけ 0 以上）
        string pendingReason;
        static int reconnects;        // Play の間の通算（読み込み直しでは 0 に戻らない）
        static int reloads;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            reconnects = 0;
            reloads = 0;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var host = GameObject.Find(HostName);
            if (host == null)
            {
                Debug.LogWarning($"{Tag} GameObject {HostName} がないので見張りを付けません（シーン {scene.name}）");
                return;
            }
            if (host.GetComponent<RosConnectionWatchdog>() == null)
                host.AddComponent<RosConnectionWatchdog>();
        }

        void Start()
        {
            ros = ROSConnection.GetOrCreateInstance();
            startedAt = Time.realtimeSinceStartup;
        }

        string When(float now) =>
            $"実時間 {now:F1} s、シミュレーション時刻 {Time.fixedTimeAsDouble:F2} s、{System.DateTime.Now:yyyy-MM-dd HH:mm:ss}";

        void Update()
        {
            if (ros == null) return;
            float now = Time.realtimeSinceStartup;

            if (disconnectedAt >= 0f)
            {
                // b・c：古いスレッドの後始末（購読の印が戻る）を待つ
                bool cleared = !ros.AllTopics.Any(t => t.HasSubscriberCallback && t.SentSubscriberRegistration);
                if (cleared)
                {
                    reconnects++;
                    Debug.Log($"{Tag} reconnect {reconnects} 回目: {pendingReason}（Disconnect から {now - disconnectedAt:F1} s で Connect。{When(now)}）");
                    ros.Connect();
                    disconnectedAt = -1f;
                    badSince = -1f;
                    startedAt = now;    // 作り直した直後も、起動の時と同じに数える
                    lastPing = -1f;
                }
                else if (now - disconnectedAt > oldThreadTimeout)
                {
                    reloads++;
                    Debug.Log($"{Tag} reload {reloads} 回目: {pendingReason}。Disconnect から {oldThreadTimeout:F1} s たっても"
                              + $" 購読の登録の印が戻らないので、シーンを読み込み直す（{When(now)}）");
                    disconnectedAt = -1f;
                    SceneReloader.Reload();   // このコンポーネントは破棄され、新しいシーンで付き直す
                }
                return;
            }

            // 問い合わせ（QueueSysCommand）は、接続ができた直後に接続のスレッドが行う登録と同じ serializer を使う。
            // (b) の区切りのずれはその競合の見込みなので、起動・作り直しの直後 pingDelay の間は送らない
            if (ros.HasConnectionThread && now - startedAt >= pingDelay && (lastPing < 0f || now - lastPing >= pingInterval))
            {
                ros.GetTopicAndTypeList(_ => { });
                lastPing = now;
            }

            // シーンが立ち上がった直後は、まだ何も受け取っていない（LastMessageReceivedRealtime は 0）ので、起動の時刻から数える
            float lastHeard = Mathf.Max(ros.LastMessageReceivedRealtime, startedAt);
            string reason = null;
            if (!ros.HasConnectionThread) reason = "接続のスレッドがない";
            else if (ros.HasConnectionError) reason = "接続のスレッドがエラーの状態";
            else if (now - startedAt >= pingDelay && now - lastHeard > silentTimeout) reason = $"ROS から {now - lastHeard:F1} s 何も届かない";

            if (reason == null)
            {
                badSince = -1f;
                return;
            }
            if (badSince < 0f) badSince = now;
            if (now - badSince < errorDuration) return;

            // a：Disconnect して、b・c に進む
            pendingReason = $"{reason}（{now - badSince:F1} s 続いた）";
            ros.Disconnect();
            disconnectedAt = now;
        }
    }
}
