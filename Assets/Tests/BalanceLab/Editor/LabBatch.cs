using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChaosDice.BalanceLab
{
    [Serializable] public sealed class LabBatchEntry
    {
        public int number, seed, completedWave, hp, hits, gambles, ultimates;
        public string termination, kills, damage, maxHitDamage, runFolder, error, commanderName;
    }

    [Serializable] public sealed class LabBatchSummary
    {
        public string status, configSource, startedUtc, finishedUtc, error;
        public int requested, completed, startingSeed;
        public List<LabBatchEntry> runs = new List<LabBatchEntry>();
    }

    public sealed class LabBatchSession
    {
        public const int MaximumRuns = 100;
        public const string ExampleConfig = "tools/balance-lab/examples/auto-survival.json";
        public readonly string Folder;
        public readonly LabBatchSummary Summary;
        private readonly LabConfig template;

        public bool IsRunning => Summary.status == "running";

        public LabBatchSession(int count, int startingSeed, string configPath = ExampleConfig)
        {
            if (count < 1 || count > MaximumRuns) throw new ArgumentOutOfRangeException(nameof(count), "Run count must be 1 to 100.");
            if ((long)startingSeed + count - 1 > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(startingSeed), "Seed range exceeds Int32.MaxValue.");
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Run only in idle EditMode.");
            template = JsonUtility.FromJson<LabConfig>(File.ReadAllText(configPath));
            if (template == null || !template.autoPlay) throw new ArgumentException("Batch config must enable autoPlay.");
            Folder = Path.GetFullPath(Path.Combine(LabRunner.OutputRoot, "batches",
                DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + "-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(Folder);
            Summary = new LabBatchSummary {
                status = "running", requested = count, startingSeed = startingSeed,
                configSource = Path.GetFullPath(configPath), startedUtc = DateTime.UtcNow.ToString("O")
            };
            File.WriteAllText(Path.Combine(Folder, "template.json"), JsonUtility.ToJson(template, true));
            Save();
        }

        public void RunNext()
        {
            if (!IsRunning) throw new InvalidOperationException("Batch is no longer running.");
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Finish("failed", "Unity left idle EditMode.");
                return;
            }
            var number = Summary.completed + 1;
            var seed = Summary.startingSeed + number - 1;
            try
            {
                // A fresh runner and serialized config isolate every game. The runner saves its own input and replay.
                var config = JsonUtility.FromJson<LabConfig>(JsonUtility.ToJson(template));
                config.seed = seed;
                var output = new LabRunner().RunJson(JsonUtility.ToJson(config, true), Summary.configSource);
                var result = JsonUtility.FromJson<LabResult>(File.ReadAllText(Path.Combine(output, "result.json")));
                Summary.runs.Add(new LabBatchEntry {
                    number = number, seed = seed, runFolder = output, termination = result.termination,
                    completedWave = result.completedWave, hp = result.hp, kills = result.kills,
                    damage = result.damage, hits = result.hits, gambles = result.gambles, ultimates = result.ultimates,
                    commanderName = result.commanderName, maxHitDamage = result.maxHitDamage,
                    error = result.error
                });
                Summary.completed++;
                LabBatchDetailReport.Write(output);
                if (Summary.completed == Summary.requested) Finish("completed", null);
                else Save();
            }
            catch (Exception exception)
            {
                Finish("failed", exception.ToString());
            }
        }

        public void Cancel()
        {
            if (IsRunning) Finish("canceled", null);
        }

        private void Finish(string status, string error)
        {
            Summary.status = status;
            Summary.error = error;
            Summary.finishedUtc = DateTime.UtcNow.ToString("O");
            Save();
        }

        private void Save()
        {
            File.WriteAllText(Path.Combine(Folder, "summary.json"), JsonUtility.ToJson(Summary, true));
            var html = new StringBuilder("<!doctype html><html lang=\"ko\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Balance Lab Batch</title>");
            html.Append("<style>body{font:16px system-ui,'Malgun Gothic',sans-serif;margin:0;padding:24px;background:#101827;color:#e9eef9}main{max-width:1300px;margin:auto}h1{margin:0 0 8px}.muted{color:#aab8ca}.tabs{display:flex;gap:8px;overflow:auto;padding:12px 0 16px}.tab{flex:none;background:#1a2738;color:#e9eef9;border:1px solid #34435a;border-radius:10px;padding:10px 15px;cursor:pointer}.tab[aria-selected=true]{background:#176b68;border-color:#80dfcc;font-weight:700}.tab:hover{border-color:#80dfcc}iframe{display:block;width:100%;min-height:1000px;height:80vh;border:1px solid #34435a;border-radius:12px;background:#101827}pre{white-space:pre-wrap;overflow-wrap:anywhere}</style></head><body><main>");
            html.Append("<h1>Balance Lab 여러 판 결과</h1><p class=\"muted\">상태: ").Append(E(Summary.status)).Append(" · 완료: ")
                .Append(Summary.completed).Append(" / ").Append(Summary.requested).Append(" · 시작 시드: ").Append(Summary.startingSeed).Append("</p>");
            if (!string.IsNullOrEmpty(Summary.error)) html.Append("<pre>").Append(E(Summary.error)).Append("</pre>");
            html.Append("<nav class=\"tabs\" role=\"tablist\" aria-label=\"실행별 상세\">");
            foreach (var run in Summary.runs)
            {
                var relative = "../../" + Uri.EscapeDataString(Path.GetFileName(run.runFolder)) + "/batch-detail.html";
                html.Append("<button type=\"button\" class=\"tab\" role=\"tab\" aria-selected=\"")
                    .Append(run.number == 1 ? "true" : "false").Append("\" data-url=\"").Append(E(relative))
                    .Append("\">").Append(run.number).Append("판 · 시드 ").Append(run.seed).Append(" · ")
                    .Append(E(run.termination)).Append(" · W").Append(run.completedWave)
                    .Append(" · ").Append(E(run.commanderName)).Append(" · 도박 ").Append(run.gambles)
                    .Append("회 · 궁극기 ").Append(run.ultimates).Append("회</button>");
            }
            html.Append("</nav>");
            if (Summary.runs.Count > 0)
            {
                var first = "../../" + Uri.EscapeDataString(Path.GetFileName(Summary.runs[0].runFolder)) + "/batch-detail.html";
                html.Append("<iframe id=\"detail\" title=\"선택한 판의 상세 결과\" src=\"").Append(E(first)).Append("\"></iframe>");
            }
            else html.Append("<p>완료된 판이 없습니다.</p>");
            html.Append("<script>const tabs=[...document.querySelectorAll('.tab')],frame=document.getElementById('detail');for(const tab of tabs)tab.addEventListener('click',()=>{for(const other of tabs)other.setAttribute('aria-selected',other===tab?'true':'false');frame.src=tab.dataset.url;});</script></main></body></html>");
            File.WriteAllText(Path.Combine(Folder, "summary.html"), html.ToString());
        }

        private static string E(string value) => WebUtility.HtmlEncode(value ?? "");

    }

    public sealed class LabBatchWindow : EditorWindow
    {
        private IntegerField countField, seedField;
        private Button startButton, cancelButton, openButton;
        private Label statusLabel;
        private LabBatchSession session;

        [MenuItem("Tools/ChaosDice/Balance Lab/Auto Play Multiple Runs...")]
        public static void Open()
        {
            var window = GetWindow<LabBatchWindow>("Balance Lab Batch");
            window.minSize = new Vector2(350, 220);
            window.Show();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.paddingLeft = 14; root.style.paddingRight = 14;
            root.style.paddingTop = 14; root.style.paddingBottom = 14;
            root.Add(new Label("패배까지 자동 플레이 · 여러 판") { style = { fontSize = 16, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 12 } });
            countField = new IntegerField("실행할 판 수") { value = EditorPrefs.GetInt("ChaosDice.BalanceLab.BatchCount", 10) };
            seedField = new IntegerField("시작 시드") { value = EditorPrefs.GetInt("ChaosDice.BalanceLab.BatchSeed", 20261021) };
            root.Add(countField); root.Add(seedField);
            root.Add(new HelpBox("각 판은 시작 시드부터 1씩 증가한 시드로 독립 실행합니다. 최대 100판입니다.", HelpBoxMessageType.Info));
            var buttons = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 10 } };
            startButton = new Button(StartBatch) { text = "실행" };
            cancelButton = new Button(CancelBatch) { text = "중단" };
            openButton = new Button(OpenSummary) { text = "요약 HTML 열기" };
            buttons.Add(startButton); buttons.Add(cancelButton); buttons.Add(openButton); root.Add(buttons);
            statusLabel = new Label("대기 중") { style = { marginTop = 12 } }; root.Add(statusLabel);
            RefreshControls();
        }

        private void StartBatch()
        {
            if (session != null && session.IsRunning) return;
            try
            {
                session = new LabBatchSession(countField.value, seedField.value);
                EditorPrefs.SetInt("ChaosDice.BalanceLab.BatchCount", countField.value);
                EditorPrefs.SetInt("ChaosDice.BalanceLab.BatchSeed", seedField.value);
                EditorApplication.update += Tick;
                statusLabel.text = "0 / " + session.Summary.requested + "판 완료";
                Debug.Log("[BalanceLab] Batch started: " + session.Folder);
            }
            catch (Exception error) { statusLabel.text = error.Message; Debug.LogError("[BalanceLab] " + error); }
            RefreshControls();
        }

        private void Tick()
        {
            if (session == null || !session.IsRunning) { EditorApplication.update -= Tick; RefreshControls(); return; }
            session.RunNext();
            statusLabel.text = session.Summary.completed + " / " + session.Summary.requested + "판 완료 · " + session.Summary.status;
            if (!session.IsRunning)
            {
                EditorApplication.update -= Tick;
                Debug.Log("[BalanceLab] Batch " + session.Summary.status + ": " + session.Folder);
                if (session.Summary.status == "completed") OpenSummary();
            }
            RefreshControls();
        }

        private void CancelBatch()
        {
            session?.Cancel();
            EditorApplication.update -= Tick;
            if (session != null && statusLabel != null) statusLabel.text = session.Summary.completed + "판 완료 · " + session.Summary.status;
            RefreshControls();
        }

        private void OpenSummary()
        {
            if (session == null) return;
            var path = Path.Combine(session.Folder, "summary.html");
            if (File.Exists(path)) Application.OpenURL(new Uri(path).AbsoluteUri);
            else Debug.LogError("[BalanceLab] Summary HTML missing: " + path);
        }

        private void RefreshControls()
        {
            if (startButton == null) return;
            var running = session != null && session.IsRunning;
            startButton.SetEnabled(!running);
            cancelButton.SetEnabled(running);
            openButton.SetEnabled(session != null);
            countField.SetEnabled(!running); seedField.SetEnabled(!running);
        }

        private void OnDisable() => CancelBatch();
    }
}
