using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using BaGio12.Story;
using BaGio12.Stealth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Run Write and Read in separate Unity processes with the same isolated DATA_ROOT.
[InitializeOnLoad]
public static class SaveProgressRegression
{
    static double deadline, next;
    static bool reading, menuOnly;
    static int step;
    static Keyboard captureKeyboard;
    static bool ownsCaptureKeyboard;
    static KeyboardState captureState;
    static NightOneDirector story;
    static NightPersistence persistence;
    static SaveProgressRegression()
    { if (SessionState.GetBool("SaveProgressReview", false)) EditorApplication.playModeStateChanged += Changed; }
    static void Check(bool pass, string message) { if (!pass) throw new Exception("SAVE REGRESSION: " + message); }
    public static void Write() { SessionState.SetBool("SaveProgressMenu", false); Run(false); }
    public static void Menu() { if (Application.isBatchMode) throw new Exception("Menu capture requires a graphical Editor."); SessionState.SetBool("SaveProgressMenu", true); Run(false); }
    public static void Read() { SessionState.SetBool("SaveProgressMenu", false); Run(true); }
    static void Run(bool read)
    {
        string root = System.Environment.GetEnvironmentVariable("THREEGIO12_DATA_ROOT");
        if (string.IsNullOrEmpty(root) || Path.GetFullPath(root).StartsWith(Application.persistentDataPath))
            throw new Exception("Set THREEGIO12_DATA_ROOT to an isolated test directory.");
        if (!read) StorageCases(root + "-storage");
        SessionState.SetBool("SaveProgressRead", read); SessionState.SetBool("SaveProgressReview", true);
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }
    static void StorageCases(string root)
    {
        Directory.CreateDirectory(root);
        string file = Path.Combine(root, "preferences.json");
        var store = new LocalJsonStore<GamePreferences>(file, GamePreferences.Valid);
        Check(!store.TryLoad(out _, out _), "missing slot loaded");
        Check(store.Save(new GamePreferences { volume = .2f }, out _), "first write");
        Check(store.Save(new GamePreferences { volume = .8f }, out _), "second write");
        File.WriteAllText(file, "{truncated");
        Check(store.TryLoad(out var recovered, out var message) && Mathf.Abs(recovered.volume - .2f) < .001f && message != "", "backup recovery");
        Check(store.Save(new GamePreferences { volume = .5f }, out _), "repair save");
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"version\":1", "\"version\":99"));
        Check(store.TryLoad(out recovered, out _) && Mathf.Abs(recovered.volume - .2f) < .001f, "corrupt primary overwrote good backup");
        File.Delete(file + ".bak"); Check(!store.TryLoad(out _, out message) && message != "", "future envelope accepted");
        Check(!store.Save(new GamePreferences { volume = float.NaN }, out _), "invalid preferences saved");
        File.WriteAllText(file + ".tmp", "interrupted write");
        Check(store.Delete(out _) && !File.Exists(file) && !File.Exists(file + ".tmp") && !File.Exists(file + ".bak"), "delete left files");
        File.WriteAllText(Path.Combine(root, "blocked"), "file, not directory");
        var blocked = new LocalJsonStore<GamePreferences>(Path.Combine(root, "blocked", "data.json"), GamePreferences.Valid);
        Check(!blocked.Save(new GamePreferences(), out message) && message != "", "IO failure not reported");
        Debug.Log("SAVE_STORAGE_CASES_PASSED");
    }
    static void Changed(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        reading = SessionState.GetBool("SaveProgressRead", false); menuOnly = SessionState.GetBool("SaveProgressMenu", false); step = 0;
        deadline = EditorApplication.timeSinceStartup + 90; next = EditorApplication.timeSinceStartup + 2;
        Application.runInBackground = true;
        if (menuOnly)
        {
            var gameView = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
            gameView.position = new Rect(50, 50, 1280, 800); gameView.Show(); gameView.Focus();
#if UNITY_EDITOR_WIN
            captureKeyboard = PhysicalKeyboardHook.Device;
#endif
            ownsCaptureKeyboard = captureKeyboard == null;
            if (ownsCaptureKeyboard) captureKeyboard = InputSystem.AddDevice<Keyboard>("SaveMenuReviewKeyboard");
            captureState = new KeyboardState();
            InputSystem.onBeforeUpdate += QueueCaptureState;
            Debug.Log("SAVE_MENU_REVIEW_INPUT_DEVICE " + captureKeyboard.name + " owned=" + ownsCaptureKeyboard);
            Directory.CreateDirectory(NightPersistence.DataRoot);
            foreach (var name in new[] { "warning.png", "menu.png", "settings.png" })
                File.Delete(Path.Combine(NightPersistence.DataRoot, name));
        }
        EditorApplication.update += Tick;
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if (EditorApplication.timeSinceStartup < next) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Save regression timeout");
            story = UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            persistence = story == null ? null : story.GetComponent<NightPersistence>();
            if (persistence == null || !persistence.Ready) return;
            if (menuOnly)
            {
                Directory.CreateDirectory(NightPersistence.DataRoot);
                switch (step++)
                {
                    case 0:
                        Check(story.player.GetComponent<PauseMenu>().NoticeVisible, "content warning missing from fresh startup");
                        ScreenCapture.CaptureScreenshot(Path.Combine(NightPersistence.DataRoot, "warning.png"));
                        next = EditorApplication.timeSinceStartup + 3; return;
                    case 1:
                        captureState = new KeyboardState(Key.Space); break;
                    case 2:
                        captureState = new KeyboardState();
                        Check(!story.player.GetComponent<PauseMenu>().NoticeVisible, "content warning did not acknowledge input");
                        if (persistence.AskTelemetryConsent) persistence.AnswerTelemetryConsent(false);
                        break;
                    case 3: ScreenCapture.CaptureScreenshot(Path.Combine(NightPersistence.DataRoot, "menu.png")); break;
                    case 4: persistence.OpenSettings(); break;
                    case 5: ScreenCapture.CaptureScreenshot(Path.Combine(NightPersistence.DataRoot, "settings.png")); break;
                    default:
                        foreach (var name in new[] { "warning.png", "menu.png", "settings.png" })
                            Check(File.Exists(Path.Combine(NightPersistence.DataRoot, name)) && new FileInfo(Path.Combine(NightPersistence.DataRoot, name)).Length > 0, "capture missing: " + name);
                        Debug.Log("SAVE_MENU_CAPTURE_PASSED"); Finish(0); return;
                }
                next = EditorApplication.timeSinceStartup + 1; return;
            }
            if (step++ == 0)
            {
                Check(story.player.IsPaused && Time.timeScale == 0, "startup menu did not pause world");
                if (!reading)
                {
                    var emitted = new List<NightTelemetry>();
                    story.TelemetryProduced += emitted.Add;
                    Check(persistence.StartNewGame(), "new game failed");
                    story.TelemetryProduced -= emitted.Add;
                    Check(emitted.OfType<NightStartedTelemetry>().Any(x => !x.isReplay), "StartNewGame did not emit night_started");
                    // Seed completed arrival/help prerequisites; this suite tests persistence, not the prologue.
                    story.State.bikeArrived = true; story.State.helpedLien = true;
                    story.State.stage = NightStage.Parking; story.State.phonePlaced = true; story.Clock.Set("21:00");
                    story.Act(NightAction.ParkBike); story.Act(NightAction.Phone); story.Act(NightAction.Gate); story.EnterRoom();
                    story.player.Teleport(story.roomSpawn.position, 73); story.player.SetPhone(1); story.Send("camera:unknown", "Cháu không biết.");
                    story.TogglePower(); story.ArriveStranger(); story.Act(NightAction.MoveBag);
                    story.State.prologue_beaten = 2; story.player.RestoreView(23, true); story.player.SetPaused(true);
                    var observer = story.observers[0].CaptureObserver(); observer.mode = ObserverMode.Searching; observer.elapsed = 42; observer.attention = .7f;
                    story.observers[0].ApplyObserver(observer); story.alertLights[0].enabled = true;
                    persistence.Preferences.volume = .37f; persistence.Preferences.mouseSensitivity = .13f;
                    persistence.Preferences.quality = 0; persistence.Preferences.showContentWarning = false;
                    Check(persistence.SavePreferences(), "preferences write failed");
                    Check(story.State.clock == "21:35" && story.State.pendingMessages.Count > 0, "fixture not constructed");
                    next = EditorApplication.timeSinceStartup + 3; return;
                }
                var summary = persistence.SaveSummary;
                Check(summary != null && summary.Contains("21:35") && summary.Contains("lưu ngày"), "continue entry has no save time: " + summary);
                var menu = story.player.GetComponent<PauseMenu>();
                Check(menu.HasSettingRow("Chất lượng đồ họa") && menu.HasSettingRow("Cảnh báo nội dung"), "session rows missing from settings");
                Check(menu.HasSettingRow("Âm lượng tổng") && menu.HasSettingRow("Hiệu ứng và môi trường") && menu.HasSettingRow("Âm thanh giao diện")
                    && menu.HasSettingRow("Cỡ chữ phụ đề") && menu.HasSettingRow("Nền phụ đề") && !menu.HasSettingRow("Âm lượng"), "audio or subtitle rows missing from settings");
                Check(persistence.ContinueSaved(), "new process could not continue"); story.player.SetPaused(true);
                Check(story.State.stage == NightStage.Room && story.State.clock == "21:35" && story.State.prologue_beaten == 2, "state/clock/injury lost: stage=" + story.State.stage + " clock=" + story.State.clock + " beaten=" + story.State.prologue_beaten);
                Check(Vector3.Distance(story.player.transform.position, story.roomSpawn.position) < .02f && Mathf.Abs(Mathf.DeltaAngle(story.player.transform.eulerAngles.y, 73)) < .01f, "pose lost: actual=" + story.player.transform.position + " expected=" + story.roomSpawn.position + " yaw=" + story.player.transform.eulerAngles.y);
                Check(story.player.IsCrouched && Mathf.Abs(story.player.ViewPitch - 23) < .01f && story.player.ActivePhone == 1, "view/crouch/phone lost");
                Check(story.State.phone_powered_off && story.State.pendingMessages.Count > 0 && story.State.sent.Contains("camera:unknown"), "phone queues/choices lost");
                Check(Vector3.Distance(story.bag.transform.position, story.State.bagPosition) < .001f && story.State.bagDisplaced, "bag lost");
                // #175: past the prologue an observer stands down, so a saved search must not resume in the room.
                Check(!story.observers[0].ActiveThreat && story.observers[0].Attention == 0
                    && Mathf.Abs(story.observers[0].CaptureObserver().elapsed - 42) < .001f && story.alertLights[0].enabled,
                    "AI timers/lights lost: mode=" + story.observers[0].Mode + " attention=" + story.observers[0].Attention);
                var probe = story.observers[0].CaptureObserver(); probe.mode = ObserverMode.Searching; probe.attention = .7f;
                story.observers[0].ApplyObserver(probe); var back = story.observers[0].CaptureObserver();
                Check(back.mode == ObserverMode.Searching && Mathf.Abs(back.attention - .7f) < .001f, "observer snapshot lost mode/attention");
                Check(Mathf.Abs(AudioListener.volume - .37f) < .001f && Mathf.Abs(story.player.sensitivity - .13f) < .001f
                    && QualitySettings.GetQualityLevel() == 0 && !persistence.Preferences.showContentWarning, "preferences not restored across process");
                story.Checkpoints.Restore(out var checkpoint, out _, out _); Check(checkpoint.clock == "21:20", "checkpoint replaced by current state");
                // Restore while the menu is open; it must remain paused until explicitly resumed.
                story.OpenModal("notebook"); Check(persistence.Flush() && persistence.ContinueSaved(), "modal save failed");
                Check(story.Modal == "notebook" && story.player.ExternalUI, "modal lost"); story.CloseModal();
                story.FinishNight(); Check(persistence.Flush() && persistence.ContinueSaved() && story.State.stage == NightStage.Ended && story.BlackTitle != "", "ended state lost");
                story.player.SetPaused(true); story.RestoreCheckpoint(); Check(story.State.stage == NightStage.Room && story.State.clock == "21:20", "checkpoint replay after reload failed");
                Check(persistence.DeleteProgress(), "delete failed"); next = EditorApplication.timeSinceStartup + 3; return;
            }
            if (!reading)
            {
                var store = new LocalJsonStore<NightSaveData>(Path.Combine(NightPersistence.DataRoot, "night-one.json"), NightSaveData.Valid);
                Check(store.TryLoad(out var automatic, out _) && automatic.state.clock == "21:35" && automatic.state.prologue_beaten == 2
                    && automatic.activePhone == 1, "automatic save interval did not persist the current session");
                Debug.Log("SAVE_WRITE_PROCESS_PASSED"); Finish(0); return;
            }
            Check(!persistence.HasSave && !File.Exists(Path.Combine(NightPersistence.DataRoot, "night-one.json.bak")), "deleted slot was recreated by autosave");
            Check(File.Exists(Path.Combine(NightPersistence.DataRoot, "preferences.json")), "deletion removed settings");
            // A failed first save must keep the menu/error visible, rather than silently entering gameplay.
            var replayEmitted = new List<NightTelemetry>();
            story.TelemetryProduced += replayEmitted.Add;
            string blockedTemp = Path.Combine(NightPersistence.DataRoot, "night-one.json.tmp"); Directory.CreateDirectory(blockedTemp);
            Check(!persistence.StartNewGame() && story.player.IsPaused && story.player.PauseMenuLocked && persistence.Status != "", "failed new-game write hid the error");
            Check(!replayEmitted.OfType<NightStartedTelemetry>().Any(), "failed StartNewGame emitted night_started");
            Directory.Delete(blockedTemp);
            Check(persistence.StartNewGame() && story.State.stage == NightStage.Prologue && story.State.messages.Count == 0 && story.State.prologue_beaten == 0, "replay did not reset progress");
            Check(replayEmitted.OfType<NightStartedTelemetry>().Any(x => !x.isReplay), "StartNewGame after DeleteProgress did not emit fresh night_started");
            replayEmitted.Clear();
            persistence.AnswerTelemetryConsent(true);
            story.FinishNight();
            Check(persistence.StartNewGame(), "replay after consent failed");
            if (BaGio12.Online.OnlineServices.TelemetrySupported)
                Check(persistence.Online.QueuedEvents >= 3, "night_started was not queued after consent");
            else
                Check(persistence.Online.QueuedEvents == 0 && !persistence.Online.ConsentGranted, "unsupported platform queued telemetry");
            Check(replayEmitted.OfType<NightStartedTelemetry>().Any(x => x.isReplay), "StartNewGame after FinishNight did not emit replay night_started");
            story.TelemetryProduced -= replayEmitted.Add;
            Check(Mathf.Abs(story.player.sensitivity - .13f) < .001f, "replay reset preferences");
            Debug.Log("SAVE_READ_PROCESS_PASSED"); Finish(0);
        }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }
    static void QueueCaptureState()
    { if (captureKeyboard != null && captureKeyboard.added) InputSystem.QueueStateEvent(captureKeyboard, captureState); }
    static void Finish(int code)
    {
        InputSystem.onBeforeUpdate -= QueueCaptureState;
        if (captureKeyboard != null && captureKeyboard.added) InputSystem.QueueStateEvent(captureKeyboard, new KeyboardState());
        if (ownsCaptureKeyboard && captureKeyboard != null) InputSystem.RemoveDevice(captureKeyboard);
        EditorApplication.update -= Tick; SessionState.SetBool("SaveProgressReview", false);
        EditorApplication.Exit(code);
    }
}
