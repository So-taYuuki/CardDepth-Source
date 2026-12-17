using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CardDepth.TempleSample.Editor
{
    /// <summary>Integration checks driven by real Play Mode frames, not an implementation mirror.</summary>
    public static class TempleSampleRuntimeChecks
    {
        [Serializable] private sealed class Report
        {
            public bool passed;
            public List<string> checks = new List<string>();
            public List<string> failures = new List<string>();
        }
        private static EditorApplication.CallbackFunction _tick;

        public static string Begin()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            if (_tick != null) EditorApplication.update -= _tick;
            var controls = UnityEngine.Object.FindFirstObjectByType<TempleSamplePreview>();
            var visuals = UnityEngine.Object.FindFirstObjectByType<TempleDepthVisuals>();
            if (controls == null || visuals == null || controls.BattleMode) throw new InvalidOperationException("Preview mode is required.");
            var report = new Report();
            int[] requests = { 4, 1, 4, 2, 3, 1 };
            int index = 0;
            float readyAt = Time.time + 1.5f;
            Vector3 start = visuals.Pieces[0].target.localPosition;
            controls.Preview(requests[0]);
            _tick = () =>
            {
                if (!Application.isPlaying || controls == null)
                {
                    EditorApplication.update -= _tick;
                    _tick = null;
                    return;
                }
                if (Time.time < readyAt) return;
                float expected = (requests[index] - 1) / 3f;
                bool match = Mathf.Abs(visuals.VisualDepth - expected) < .002f;
                string message = "Transition to D" + requests[index] + " value=" + visuals.VisualDepth;
                if (match) report.checks.Add(message); else report.failures.Add(message);
                foreach (var piece in visuals.Pieces)
                {
                    Vector3 p = piece.target.localPosition;
                    if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) report.failures.Add("Non-finite piece transform");
                    var block = new MaterialPropertyBlock();
                    piece.renderers[0].GetPropertyBlock(block);
                    if (Mathf.Abs(block.GetFloat("_Depth") - expected) > .002f) report.failures.Add("Stone did not follow shell depth");
                    if (block.GetColor("_Tint") != new Color(.15f,.09f,.48f,1)) report.failures.Add("Hue changed");
                }
                if (index == 0)
                {
                    if (Vector3.Distance(start, visuals.Pieces[0].target.localPosition) > .1f) report.checks.Add("Geometry moves with depth");
                    else report.failures.Add("Geometry did not move with depth");
                }
                index++;
                if (index < requests.Length)
                {
                    if (index == 4)
                    {
                        // Multiple targets in the same frame must end at the last request.
                        controls.Preview(4);
                        controls.Preview(1);
                    }
                    controls.Preview(requests[index]);
                    readyAt = Time.time + 1.5f;
                    return;
                }
                report.checks.Add("Manual preview leaves battle mode off=" + !controls.BattleMode);
                if (controls.BattleMode) report.failures.Add("Manual preview started battle");
                controls.Preview(4, true);
                controls.Preview(1);
                controls.Preview(1, true);
                visuals.Refresh();
                if (Mathf.Abs(visuals.VisualDepth) < .002f) report.checks.Add("Instant same-target preview cancels an active tween");
                else report.failures.Add("Instant preview did not snap");
                controls.Preview(4, true);
                controls.Preview(1);
                controls.BeginBattle();
                visuals.Refresh();
                if (controls.BattleMode && Mathf.Abs(visuals.VisualDepth) < .002f) report.checks.Add("Start battle during ascent resets to D1 immediately");
                else report.failures.Add("Battle inherited the preview tween");
                report.passed = report.failures.Count == 0;
                string output = Path.Combine(Application.dataPath, "../Captures/TempleSubspace_v001/runtime-validation.json");
                File.WriteAllText(output, JsonUtility.ToJson(report, true));
                Debug.Log("TEMPLE_RUNTIME_CHECKS " + report.passed);
                EditorApplication.update -= _tick;
                _tick = null;
            };
            EditorApplication.update += _tick;
            return "Started D4 -> D1 -> D4 -> D2 -> rapid D4/D1/D3 -> D1 checks";
        }
    }
}
