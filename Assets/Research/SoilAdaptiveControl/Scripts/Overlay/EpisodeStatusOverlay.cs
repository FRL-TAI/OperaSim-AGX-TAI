using System.Collections.Generic;
using UnityEngine;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// 付ける GameObject：Overlay（シーンの「------ RESEARCH ------」の下）。
    /// Play 中、Game ビューの右下にデータ収集の実行状況を表示する。
    /// 表示する土質パラメータは、AGX 本体から読み戻した値（SimEpisodeManager.Status）。
    /// </summary>
    public class EpisodeStatusOverlay : MonoBehaviour
    {
        [SerializeField] SimEpisodeManager manager;
        [SerializeField] int fontSize = 16;
        [Tooltip("x はパネルの最小の幅。y は使わない（高さは中身に合わせる）")]
        [SerializeField] Vector2 size = new Vector2(380, 240);
        [SerializeField] float margin = 12f;

        OverlayPanel panel;
        readonly List<OverlayPanel.Row> rows = new List<OverlayPanel.Row>();

        void OnGUI()
        {
            if (manager == null) return;
            if (panel == null) panel = new OverlayPanel(fontSize);

            var s = manager.Status;
            string index = s.episode_index >= 0 ? $"{s.episode_index + 1} / {s.total_episodes}" : "-";
            string ops = SimEpisodeManager.GridControlEnabled ? "on" : "off";

            rows.Clear();
            rows.Add(OverlayPanel.Row.Item("Episode", index));
            rows.Add(OverlayPanel.Row.Item("Name", s.episode_name));
            rows.Add(OverlayPanel.Row.Item("State", $"<b>{s.phase}</b>"));
            rows.Add(OverlayPanel.Row.Item("Cohesion c", $"{s.cohesion:F0} Pa"));
            rows.Add(OverlayPanel.Row.Item("Friction angle φ", $"{s.friction_angle_deg:F1} deg"));
            rows.Add(OverlayPanel.Row.Item("Density ρ", $"{s.density:F0} kg/m³"));
            rows.Add(OverlayPanel.Row.Item("Swell factor", $"{s.swell_factor:F2}"));
            rows.Add(OverlayPanel.Row.Item("Terrain edits",
                $"{s.ops_requested} ops, {s.ops_cells} cells (compaction: {ops})"));
            rows.Add(OverlayPanel.Row.Item("Time", $"{s.sim_time:F1} s"));
            if (!string.IsNullOrEmpty(s.error))
                rows.Add(OverlayPanel.Row.Note($"<color=#ff8080>Error: {s.error}</color>"));

            panel.Draw(OverlayPanel.Corner.BottomRight, margin, size.x, "Data Collection", rows);
        }
    }

    /// <summary>
    /// 右下・右上のオーバーレイ（IMGUI）で共通の描き方。
    /// 見出し＋「ラベル｜値」の行を、ラベルの列の幅をそろえて描き、高さは中身に合わせる。
    /// </summary>
    public class OverlayPanel
    {
        public enum Corner { TopRight, BottomRight }

        public struct Row
        {
            public string label;   // 空なら note を全幅で描く
            public string value;
            public bool indent;    // ラベルを1段下げる（小見出しの下の行）
            public bool section;   // 小見出し（ラベルだけ、太字）

            public static Row Item(string label, string value, bool indent = false) =>
                new Row { label = label, value = value, indent = indent };
            public static Row Section(string label) => new Row { label = label, section = true };
            public static Row Note(string text) => new Row { label = null, value = text };
        }

        const float Pad = 12f;       // 左右の余白
        const float PadV = 10f;      // 上下の余白
        const float ColGap = 14f;    // ラベルの列と値の列の間

        readonly GUIStyle box;
        readonly GUIStyle text;
        readonly float indentWidth;

        public OverlayPanel(int fontSize)
        {
            box = new GUIStyle(GUI.skin.box);
            text = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = fontSize,
                richText = true,
                wordWrap = false,
                padding = new RectOffset(0, 0, 1, 1),
                margin = new RectOffset(0, 0, 0, 0)
            };
            text.normal.textColor = Color.white;
            indentWidth = fontSize;
        }

        /// <param name="minWidth">パネルの最小の幅</param>
        /// <param name="minValueWidth">値の列の最小の幅（値の長さで幅が揺れないようにするとき）</param>
        public void Draw(Corner corner, float margin, float minWidth, string header,
                         IList<Row> rows, float minValueWidth = 0f)
        {
            string headerText = $"<b>{header}</b>";
            float lineH = text.CalcSize(new GUIContent("Ag")).y;

            // 列の幅
            float labelW = 0f, valueW = minValueWidth, noteW = 0f;
            foreach (var r in rows)
            {
                if (r.label == null) { noteW = Mathf.Max(noteW, Width(r.value)); continue; }
                float lw = Width(r.section ? $"<b>{r.label}</b>" : r.label) + (r.indent ? indentWidth : 0f);
                labelW = Mathf.Max(labelW, lw);
                if (!r.section) valueW = Mathf.Max(valueW, Width(r.value));
            }
            float contentW = Mathf.Max(labelW + ColGap + valueW, Mathf.Max(noteW, Width(headerText)));
            float w = Mathf.Max(minWidth, contentW + 2 * Pad);
            float h = 2 * PadV + lineH * (rows.Count + 1);

            float x = Screen.width - w - margin;
            float y = corner == Corner.TopRight ? margin : Screen.height - h - margin;
            GUI.Box(new Rect(x, y, w, h), GUIContent.none, box);

            float cx = x + Pad, cy = y + PadV, valueX = cx + labelW + ColGap;
            GUI.Label(new Rect(cx, cy, w - 2 * Pad, lineH), headerText, text);
            cy += lineH;
            foreach (var r in rows)
            {
                if (r.label == null)
                    GUI.Label(new Rect(cx, cy, w - 2 * Pad, lineH), r.value, text);
                else if (r.section)
                    GUI.Label(new Rect(cx, cy, labelW, lineH), $"<b>{r.label}</b>", text);
                else
                {
                    float lx = cx + (r.indent ? indentWidth : 0f);
                    GUI.Label(new Rect(lx, cy, valueX - lx, lineH), r.label, text);
                    GUI.Label(new Rect(valueX, cy, x + w - Pad - valueX, lineH), r.value ?? "", text);
                }
                cy += lineH;
            }
        }

        public float Width(string s) =>
            string.IsNullOrEmpty(s) ? 0f : text.CalcSize(new GUIContent(s)).x;
    }
}
