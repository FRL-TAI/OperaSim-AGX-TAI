using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// シーンの読み込み直しの耐久性を測るための記録（T82b）。
    /// 読み込み直しの直前（SceneReloader.Reload から。エピソードは終わっていて物理は止まっている）と、
    /// Play の開始の少し後に、GC を走らせてから次を Editor.log（Console）に 1 行で書く。
    ///   [ReloadDiag] n=読み込みの回数 objects=Unity のオブジェクトの数（Resources.FindObjectsOfTypeAll）
    ///                alloc / reserved = Profiler.GetTotalAllocatedMemoryLong / GetTotalReservedMemoryLong [MB]
    ///                mono = Profiler.GetMonoUsedSizeLong [MB]、gc = System.GC.GetTotalMemory(true)（GC の後の生きている量）[MB]
    /// 前の読み込みから数が変わった型があれば、続けて「[ReloadDiag] changed:」の行に型ごとの増減を書く。
    /// GameObject はシーンに置かず、Play の開始時に自分で 1 つだけ作る（DontDestroyOnLoad、Hierarchy に出さない）。
    /// </summary>
    public class ReloadDiagnostics : MonoBehaviour
    {
        const float DelaySeconds = 3f;   // Play の開始の直後は初期化が終わっていないので待つ
        static ReloadDiagnostics instance;

        int loadCount = 0;
        Dictionary<string, int> prevCounts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("ReloadDiagnostics") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ReloadDiagnostics>();
        }

        void OnEnable()
        {
            StartCoroutine(MeasureLater());   // Play の開始時のシーン
        }

        /// <summary>読み込み直しの直前に呼ぶ（SceneReloader.Reload）</summary>
        public static void MeasureBeforeReload()
        {
            if (instance != null) instance.Measure();
        }

        IEnumerator MeasureLater()
        {
            yield return new WaitForSecondsRealtime(DelaySeconds);
            Measure();
        }

        void Measure()
        {
            loadCount++;
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();
            var all = Resources.FindObjectsOfTypeAll<Object>();
            var counts = new Dictionary<string, int>();
            foreach (var o in all)
            {
                string t = o.GetType().FullName;
                counts.TryGetValue(t, out int c);
                counts[t] = c + 1;
            }
            const double MB = 1024.0 * 1024.0;
            Debug.Log($"[ReloadDiag] n={loadCount} reloads={SceneReloader.ReloadCount} frame={Time.frameCount} objects={all.Length} "
                      + $"alloc={Profiler.GetTotalAllocatedMemoryLong() / MB:F1}MB reserved={Profiler.GetTotalReservedMemoryLong() / MB:F1}MB "
                      + $"mono={Profiler.GetMonoUsedSizeLong() / MB:F1}MB gc={System.GC.GetTotalMemory(true) / MB:F1}MB");

            if (prevCounts != null)
            {
                var sb = new StringBuilder();
                foreach (var t in counts.Keys.Union(prevCounts.Keys).OrderBy(k => k))
                {
                    counts.TryGetValue(t, out int now);
                    prevCounts.TryGetValue(t, out int before);
                    if (now != before) sb.Append($" {t} {now - before:+0;-0}({now})");
                }
                if (sb.Length > 0) Debug.Log($"[ReloadDiag] changed:{sb}");
            }
            prevCounts = counts;
        }
    }
}
