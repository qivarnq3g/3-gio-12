using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Simulate the focus-loss menu opening before the persistence coroutine attaches its session.
[InitializeOnLoad]
public static class PauseMenuSessionRegression
{
    const string Flag = "PauseMenuSessionRegression";
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    static double deadline;
    static PauseMenuSessionRegression()
    { if (SessionState.GetBool(Flag, false)) EditorApplication.playModeStateChanged += Changed; }
    public static void Run()
    {
        string root = System.Environment.GetEnvironmentVariable("THREEGIO12_DATA_ROOT");
        if (string.IsNullOrEmpty(root) || System.IO.Path.GetFullPath(root).StartsWith(Application.persistentDataPath))
            throw new Exception("Use an isolated THREEGIO12_DATA_ROOT.");
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        SessionState.SetBool(Flag, true);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        Application.runInBackground = true; deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update += Tick;
    }
    static FieldInfo Field(string name) => typeof(PauseMenu).GetField(name, PrivateInstance);
    static void Invoke(PauseMenu menu, string method, params object[] args) => typeof(PauseMenu).GetMethod(method, PrivateInstance).Invoke(menu, args);
    static bool Has(PauseMenu menu, string label)
    {
        var items = (IList)Field("items").GetValue(menu);
        foreach (var item in items) if ((string)item.GetType().GetField("label").GetValue(item) == label) return true;
        return false;
    }
    static void Check(bool ok, string error) { if (!ok) throw new Exception(error); }

    static void CheckSettingsTabs(PauseMenu menu)
    {
        const string reset = "Khôi phục mặc định";
        var general = new List<string> { "Cảnh báo nội dung", "Cỡ chữ phụ đề", "Nền phụ đề" };
        if (BaGio12.Online.OnlineServices.TelemetrySupported) general.Add("Gửi thống kê ẩn danh");
        general.Add(reset);
        var expected = new[]
        {
            new[] { "Độ nhạy chuột", "Đảo trục dọc", "Góc nhìn", "Rung camera khi đi", reset },
            new[] { "Độ sáng", "Khử răng cưa", "Chế độ hiển thị", "Độ phân giải", "Đồng bộ dọc (VSync)",
                "Giới hạn khung hình", "Hiện số khung hình", "Chất lượng đồ họa", reset },
            new[] { "Âm lượng tổng", "Hiệu ứng và môi trường", "Âm thanh giao diện", reset },
            general.ToArray()
        };

        menu.ShowSettings();
        var activeTab = Field("activeSettingsTab");
        var tabs = Enum.GetValues(activeTab.FieldType);
        var selectedRow = Field("row");
        var allRows = (IList)Field("allSettingsRows").GetValue(menu);
        var visited = new HashSet<object>();
        Check(tabs.Length == expected.Length, "Unexpected settings tabs");
        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = tabs.GetValue(i);
            if (i > 0)
            {
                selectedRow.SetValue(menu, 2);
                Invoke(menu, "SelectSettingsTab", tab);
            }
            Check(Equals(activeTab.GetValue(menu), tab), "Wrong active settings tab: " + tab);
            Check((int)selectedRow.GetValue(menu) == 0, "Tab selection did not return to the first row: " + tab);
            var visibleRows = (IList)Field("rows").GetValue(menu);
            var names = visibleRows.Cast<object>().Select(setting => (string)setting.GetType().GetField("name").GetValue(setting));
            Check(names.SequenceEqual(expected[i]), "Unexpected settings rows in tab: " + tab);
            foreach (var setting in allRows)
            {
                var type = setting.GetType();
                bool belongs = Equals(type.GetField("tab").GetValue(setting), tab);
                var rect = (RectTransform)type.GetField("rect").GetValue(setting);
                var stripe = (Component)type.GetField("stripe").GetValue(setting);
                Check(visibleRows.Contains(setting) == belongs && rect.gameObject.activeSelf == belongs
                    && stripe.gameObject.activeSelf == belongs, "Wrong settings row visibility: " + rect.name);
                if (belongs) Check(visited.Add(setting), "Settings row appeared in multiple tabs: " + rect.name);
            }
        }
        Check(visited.Count == allRows.Count, "A settings row has no tab");
        Invoke(menu, "LeavePage");
        menu.ShowSettings();
        Check(Equals(activeTab.GetValue(menu), tabs.GetValue(tabs.Length - 1)), "Reopened settings lost the last tab");
        Invoke(menu, "LeavePage");
    }

    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Menu regression timeout");
            var story = UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            var persistence = story == null ? null : story.GetComponent<NightPersistence>();
            if (persistence == null || !persistence.Ready) return;
            var player = story.player; var menu = player.GetComponent<PauseMenu>();
            var original = player.Session;
            try
            {
                player.SetPaused(true); player.Session = null; Invoke(menu, "Update"); Invoke(menu, "Layout");
                Check(Has(menu, "Tiếp tục"), "Missing early-pause fixture");
                typeof(PauseMenu).GetField("noticeSeen", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false);
                var session = new Session { ask = true, ShowWarning = true }; player.Session = session; Invoke(menu, "Update");
                Check(Has(menu, "Gửi thống kê ẩn danh") && !Has(menu, "Chơi mới Đêm 1"), "Consent gate lost after late session attachment");
                Check(menu.NoticeVisible, "Content warning lost after late session attachment");
                menu.ShowSettings();
                Check(!(bool)Field("inPage").GetValue(menu), "Settings bypassed consent gate");
                session.AnswerTelemetryConsent(false); Invoke(menu, "Update");
                Check(Has(menu, "Chơi mới Đêm 1") && !Has(menu, "Tiếp tục"), "Startup actions stayed stale after session attachment");
                session.evidence = true; Invoke(menu, "Update");
                Check(Has(menu, "Gửi bằng chứng cho công an"), "Evidence entry did not refresh");
                session.evidence = false; Invoke(menu, "Update");
                Check(!Has(menu, "Gửi bằng chứng cho công an"), "Evidence entry remained after permission removed");
                session.saved = true; Invoke(menu, "Update");
                Check(Has(menu, "Tiếp tục bản đã lưu") && Has(menu, "Xóa tiến độ"), "Save availability did not refresh");
                session.start = false; Invoke(menu, "Update");
                Check(Has(menu, "Chơi lại Đêm 1") && Has(menu, "Lưu và thoát") && !Has(menu, "Xóa tiến độ"), "Playing actions stayed stale");
                CheckSettingsTabs(menu);
            }
            finally { player.Session = original; }
            Debug.Log("PAUSE_MENU_SESSION_REGRESSION_PASSED"); Finish(0);
        }
        catch (Exception e) { Debug.LogException(e); Finish(1); }
    }
    static void Finish(int code)
    {
        EditorApplication.update -= Tick; SessionState.SetBool(Flag, false); EditorApplication.Exit(code);
    }
    sealed class Session : IGameSession
    {
        public bool start = true, saved, ask, evidence;
        public bool AtStart => start;
        public bool HasSave => saved;
        public string Status => "";
        public string SaveSummary => "Regression fixture";
        public bool ShowWarning { get; set; }
        public int Quality { get; set; }
        public bool ContinueSaved() => false;
        public bool StartNewGame() => false;
        public bool DeleteProgress() => false;
        public bool PrepareQuit() => false;
        public void ImportSettings(GameSettings settings) { }
        public bool SaveSettings(GameSettings settings) => false;
        public bool AskTelemetryConsent => ask;
        public bool TelemetryConsent { get; set; }
        public void AnswerTelemetryConsent(bool granted) { TelemetryConsent = granted; ask = false; }
        public bool CanSubmitEvidence => evidence;
        public void SubmitEvidence() { }
    }
}
