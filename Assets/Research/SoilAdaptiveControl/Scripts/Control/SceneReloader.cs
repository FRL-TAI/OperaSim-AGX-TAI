using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Robotics.ROSTCPConnector;
using System.Reflection;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 付ける GameObject：SimControl（シーンの「------ RESEARCH ------」の下）。
    /// Play 中に今のシーンを読み込み直して、機体・地形・AGX の状態をすべて初期状態に戻す。
    ///
    /// 使い方：
    ///   試作の確認：Inspector の「⋮」→「Reload Scene」
    ///   ROS から：SimEpisodeManager が {"command":"reload"} を受け取ると SceneReloader.Reload() を呼ぶ
    ///
    /// static の変数はシーンを読み込み直しても残るので、読み込み直しの回数と所要時間を記録できる。
    /// </summary>
    public class SceneReloader : MonoBehaviour
    {
        static float reloadStartedAt = -1f;   // 読み込み直しを始めた実時間 [s]
        static int reloadCount = 0;            // Play 開始からの読み込み直しの回数
        // AGXUnity の DeformableTerrainShovel は、Settings が未設定だと初期化のたびに "[Temporary]Shovel Settings" を
        // ScriptAsset.Create で作り、破棄しない（読み込み直しのたびに 1 個ずつ残る。T82b）。読み込み直しの後に破棄する
        const string TempShovelSettingsName = "[Temporary]Shovel Settings";
        static readonly System.Collections.Generic.List<Object> pendingDestroy = new System.Collections.Generic.List<Object>();

        public static int ReloadCount => reloadCount;

        void Start()
        {
            // 新しいシーンで Start が呼ばれた = 読み込み直しが終わった
            if (reloadStartedAt >= 0f)
            {
                float elapsed = Time.realtimeSinceStartup - reloadStartedAt;
                Debug.Log($"SceneReloader: 読み込み直しが完了しました（{reloadCount} 回目、{elapsed:F2} 秒）");
                reloadStartedAt = -1f;
            }
            // 前のシーンの Shovel が作った一時的な設定を破棄する（前のシーンの Shovel はもう破棄されている）
            foreach (var o in pendingDestroy)
                if (o != null) Destroy(o);
            pendingDestroy.Clear();
        }

        [ContextMenu("Reload Scene")]
        void ReloadFromMenu()
        {
            Reload();
        }

        /// <summary>今のシーンを読み込み直す（実際の読み込みは次のフレームで行われる）</summary>
        public static void Reload()
        {
            if (reloadStartedAt >= 0f)
            {
                Debug.LogWarning("SceneReloader: 読み込み直しの途中なので無視します");
                return;
            }
            ReloadDiagnostics.MeasureBeforeReload();   // メモリとオブジェクトの数（T82b）
            reloadStartedAt = Time.realtimeSinceStartup;
            reloadCount++;

            var scene = SceneManager.GetActiveScene();
            Debug.Log($"SceneReloader: シーン {scene.name} を読み込み直します（{reloadCount} 回目）");

            // ROSConnection（シーンの一部）は読み込み直しで破棄されるが、ROS-TCP-Connector は
            // 破棄のときに接続を閉じない（OnDestroy がなく、Disconnect は OnApplicationQuit でしか呼ばれない）。
            // 閉じないと古い接続が ROS-TCP-Endpoint に残り続け、ROS → Unity の指令が詰まることがあるので、
            // 読み込み直しの前に明示的に閉じる（関門1の段階Dで、10回の読み込み直しで接続が7本に増えることを確認）
            foreach (var ros in Object.FindObjectsOfType<ROSConnection>())
                ros.Disconnect();
            ClearHudHeaders();
            foreach (var shovel in Object.FindObjectsOfType<AGXUnity.Model.DeformableTerrainShovel>(true))
                if (shovel.Settings != null && shovel.Settings.name == TempShovelSettingsName)
                    pendingDestroy.Add(shovel.Settings);

            if (scene.buildIndex >= 0)
            {
                // Build Settings に登録されているシーン
                SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single);
            }
            else
            {
#if UNITY_EDITOR
                // Build Settings に登録されていなくても、エディタではパスで読み込める
                EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
                Debug.LogError("SceneReloader: シーンを Build Settings に登録してください");
                reloadStartedAt = -1f;
#endif
            }
        }

        static void ClearHudHeaders()
        {
            var field = typeof(HudPanel).GetField("s_HeaderContents", BindingFlags.NonPublic | BindingFlags.Static);
            if (field?.GetValue(null) is System.Collections.IDictionary headers)
                headers.Clear();
            else
                Debug.LogWarning("SceneReloader: HudPanel.s_HeaderContents が見つかりません（ROS-TCP-Connector の版が変わった可能性）");
        }

    }
}