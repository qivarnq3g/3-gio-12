using System;
using System.IO;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using BaGio12.Prototype;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

// Graphical review only. Seed story prerequisites; exercise the actual HUD through keyboard input.
[InitializeOnLoad]
public static class NightPhoneUiRegression
{
    const string Flag = "NightPhoneUiReview";
    static Keyboard keyboard, competingKeyboard;
    static Mouse mouse;
    static MouseState mouseState;
    static Vector2 viewportSize;
    static Rect viewportPhone;
    public sealed class ViewportProbe : MonoBehaviour
    {
        void Update() { viewportSize = new Vector2(Screen.width, Screen.height); viewportPhone = NightTwoMorning.PhoneScreen; }
    }
    static bool ownsKeyboard;
    static KeyboardState heldState;
    static double next, deadline;
    static int step;
    static NightOneDirector story;
    static NightTwoMorning night;
    static HeldPhoneView held;
    static readonly string[] captures = { "n1-lock", "n1-phone", "n2-alarm", "n2-ngan", "n2-own", "n3-alarm", "n3-stranger", "n3-profile", "n2-home", "n2-storage", "n2-evening-messages", "n2-evening", "n3-home" };
    static NightPhoneUiRegression()
    { if (SessionState.GetBool(Flag, false)) EditorApplication.playModeStateChanged += Changed; }
    public static void RunWithCompetingKeyboard()
    {
        SessionState.SetBool(Flag + "Competing", true);
        StartReview();
    }
    public static void Run()
    {
        SessionState.SetBool(Flag + "Competing", false);
        StartReview();
    }
    static void StartReview()
    {
        if (Application.isBatchMode) throw new Exception("UI review requires a graphical Editor.");
        string root = Environment.GetEnvironmentVariable("THREEGIO12_DATA_ROOT");
        if (string.IsNullOrEmpty(root) || Path.GetFullPath(root).StartsWith(Application.persistentDataPath))
            throw new Exception("Use an isolated DATA_ROOT.");
        Directory.CreateDirectory(root);
        foreach (string file in captures) File.Delete(Path.Combine(root, file + ".png"));
        Environment.SetEnvironmentVariable("THREEGIO12_SKIP_START_MENU", "1");
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        if (SessionState.GetBool(Flag + "Competing", false))
        {
#if UNITY_EDITOR_WIN
            // Windows already supplies a real current owner. A second MakeCurrent
            // callback would compete with that owner, rather than emulate it.
            Debug.Log("PHONE_UI_COMPETING_FIXTURE_NOT_ADDED: using the existing Windows physical hook");
#else
            competingKeyboard = InputSystem.AddDevice<Keyboard>("ReviewCurrentKeyboardOwner");
            InputSystem.onAfterUpdate += KeepCompetingKeyboardCurrent;
#endif
        }
        // Windows' physical hook owns Keyboard.current after every input update.
        // Feed the HUD's active input device, rather than an unrelated synthetic one.
        keyboard = competingKeyboard;
#if UNITY_EDITOR_WIN
        if (keyboard == null) keyboard = PhysicalKeyboardHook.Device;
#endif
        ownsKeyboard = keyboard == null;
        if (ownsKeyboard) keyboard = InputSystem.AddDevice<Keyboard>("PhoneUiReviewKeyboard");
        heldState = new KeyboardState();
        mouse = InputSystem.AddDevice<Mouse>("PhoneHomeReviewMouse"); mouseState = new MouseState();
        new GameObject("Phone UI viewport probe").AddComponent<ViewportProbe>();
        InputSystem.onBeforeUpdate += QueueHeldState;
        Debug.Log("PHONE_UI_REVIEW_INPUT_DEVICE " + keyboard.name + " owned=" + ownsKeyboard);
        var view = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        view.position = new Rect(50, 50, 1280, 800); view.Show(); view.Focus();
        step = -4; next = EditorApplication.timeSinceStartup + 2; deadline = next + 190;
        EditorApplication.update += Tick;
    }
    static void KeepCompetingKeyboardCurrent() => competingKeyboard?.MakeCurrent();
    static void Check(bool ok, string message) { if (!ok) throw new Exception("PHONE UI: " + message); }
    static void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(NightPersistence.DataRoot, name + ".png"));
    static string ThreeTab()
    {
        var field = typeof(NightTwoMorning).GetField("threeTab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (string)field.GetValue(night);
    }
    static VisualElement PrototypeRoot() => PhonePrototype.Instance.GetComponent<UIDocument>().rootVisualElement;
    static void CheckFallback()
    {
        Check(story.player.ActivePhone == 1 && !HeldPhoneView.Available && !HeldPhoneView.Ready,
            "missing model did not use the fallback");
        float width = viewportSize.x * HudKit.Height / viewportSize.y;
        Check(viewportPhone == new Rect(Mathf.Max(HudKit.Margin, width * .5f - 470), 50, 470, 890),
            "wrong IMGUI fallback rect");
        Check(PrototypeRoot().Q<VisualElement>("hardware-power-key").resolvedStyle.display == DisplayStyle.Flex,
            "wrong UI Toolkit fallback");
    }
    static void CheckProjection(int phone)
    {
        Check(story.player.ActivePhone == phone && held.view.activeInHierarchy, "held phone is not visible");
        Check(HeldPhoneView.Available && HeldPhoneView.Ready, "held screen is not ready");
        Rect screen = HeldPhoneView.ScreenRect;
        Check(screen.xMin >= 0 && screen.yMin >= 0 && screen.xMax <= viewportSize.x && screen.yMax <= viewportSize.y,
            "screen projection is off screen");
        Check(screen.width / screen.height > .46f && screen.width / screen.height < .50f, "glass is not in portrait");
        Check(screen.height >= viewportSize.y * .75f && screen.height <= viewportSize.y * .80f,
            "glass does not fill the expected height");
        Check(screen.center.x < viewportSize.x * .5f, "glass should sit left of center");
        float scale = viewportSize.y / HudKit.Height;
        Check((viewportPhone.min * scale - screen.min).sqrMagnitude < 1 &&
            (viewportPhone.max * scale - screen.max).sqrMagnitude < 1, "IMGUI screen does not match the glass");
    }
    static void CheckPrototypeProjection()
    {
        var root = PrototypeRoot();
        var display = root.Q<VisualElement>("phone-display");
        Rect screen = HeldPhoneView.ScreenRect;
        var min = RuntimePanelUtils.ScreenToPanel(root.panel, screen.min);
        var max = RuntimePanelUtils.ScreenToPanel(root.panel, screen.max);
        Check((display.worldBound.min - min).sqrMagnitude < 4 && (display.worldBound.max - max).sqrMagnitude < 4,
            "UI Toolkit does not match the glass");
        Check(root.Q<VisualElement>("hardware-power-key").resolvedStyle.display == DisplayStyle.None, "fake hardware is visible");
    }
    // Registered after the hook's Push callback so a physical state refresh cannot
    // overwrite the review's held key before the same input update reaches the HUD.
    static void QueueHeldState()
    {
        if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, heldState);
        if (mouse != null && mouse.added) InputSystem.QueueStateEvent(mouse, mouseState);
    }
    // EditorApplication.update can report the desktop Screen size on Retina Mac.
    // Use the size sampled inside the running player's Update instead.
    static float PhotosTileX()
    {
        float pad = Mathf.Min(28, viewportPhone.width * .07f);
        return viewportPhone.x + pad + (viewportPhone.width - 2 * pad) * .375f;
    }
    static void MouseAt(float x, float y, bool down) => mouseState = new MouseState { position = new Vector2(x * viewportSize.y / 1080f, viewportSize.y - y * viewportSize.y / 1080f), buttons = (ushort)(down ? 1 : 0) };
    static void Key(bool down, UnityEngine.InputSystem.Key key = UnityEngine.InputSystem.Key.Enter) => heldState = down ? new KeyboardState(key) : new KeyboardState();
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Phone UI timeout");
            if (EditorApplication.timeSinceStartup < next) return;
            story = UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            var persistence = story == null ? null : story.GetComponent<NightPersistence>();
            if (persistence == null || !persistence.Ready) return;
            night = story.Morning; story.player.ResumeControl();
            switch (step++)
            {
                case -4:
                    Check(persistence.StartNewGame(), "new game");
                    held = story.player.eyes.GetComponentInChildren<HeldPhoneView>(true);
                    Check(held != null, "scene has no held phone");
                    break;
                case -3:
                    bool arms = story.player.GetComponentInChildren<FpsArmsAnimator>(true) != null;
                    Check(held.view.activeInHierarchy != arms && !HeldPhoneView.Ready, "prologue carry pose");
                    story.player.SetCrouch(true);
                    story.PlacePhone();
                    Check(story.ShowLockScreen, "placement did not show the lock screen");
                    break;
                case -2:
                    CheckProjection(0);
                    Capture("n1-lock");
                    next = EditorApplication.timeSinceStartup + 2.1;
                    return;
                case -1:
                    Check(!story.ShowLockScreen && !held.view.activeInHierarchy && !HeldPhoneView.Ready, "placed phone did not lower");
                    held.enabled = false;
                    story.State.hasNganPhone = true;
                    story.State.stage = NightStage.Room; story.player.SetPhone(1); break;
                case 0: CheckFallback(); held.enabled = true; break;
                case 1: CheckProjection(1); CheckPrototypeProjection(); Capture("n1-phone"); break;
                case 2:
                    story.player.SetPhone(0); story.State.night1_slept = true;
                    story.FinishNight(); Check(night.Begin(), "begin N2"); break;
                case 3: Capture("n2-alarm"); break;
                case 4: Key(true); break;
                case 5:
                    Key(false); Check(night.State.stage == MorningStage.Breakfast, "Enter did not dismiss N2 alarm");
                    story.player.SetPhone(1); break;
                case 6: CheckProjection(1); Capture("n2-ngan"); break;
                case 7: Key(true); break;
                case 8:
                    Key(false); Check(night.State.roomReply == "unanswered", "Enter sent a default room reply"); break;
                case 9: Key(true, UnityEngine.InputSystem.Key.DownArrow); break;
                case 10:
                    Key(false); Check(night.State.roomReply == "unanswered", "choosing a room reply sent it"); break;
                case 11: Key(true, UnityEngine.InputSystem.Key.Space); break;
                case 12:
                    Key(false); Check(night.State.roomReply == "unanswered", "Space sent the room reply"); break;
                case 13: Key(true); break;
                case 14:
                    Key(false); Check(night.State.roomReply == "given", "Enter did not send the selected room reply");
                    story.player.SetPhone(2); break;
                case 15: CheckProjection(2); Capture("n2-own"); break;
                case 16:
                    story.player.SetPhone(0); night.State.stage = MorningStage.Evening;
                    night.State.readEveningBatch = false; story.Clock.Set("21:08", 1); story.player.SetPhone(1);
                    Check(night.NganHomeVisible, "N2 phone did not open home"); break;
                case 17: CheckProjection(1); Capture("n2-home"); break;
                case 18: Key(true, UnityEngine.InputSystem.Key.RightArrow); break;
                case 19: Key(false); break;
                case 20: Key(true, UnityEngine.InputSystem.Key.RightArrow); break;
                case 21: Key(false); break;
                case 22: Key(true); break;
                case 23:
                    Key(false); Check(!night.NganHomeVisible && night.NganTab == "storage" && night.State.sawStorage, "grid did not open storage");
                    Check(!night.State.readEveningBatch, "home marked messages read"); Capture("n2-storage"); break;
                case 24: Key(true, UnityEngine.InputSystem.Key.Backspace); break;
                case 25: Key(false); Check(night.NganHomeVisible, "Backspace did not return home"); break;
                case 26: Key(true, UnityEngine.InputSystem.Key.LeftArrow); break;
                case 27: Key(false); break;
                case 28: Key(true, UnityEngine.InputSystem.Key.LeftArrow); break;
                case 29: Key(false); break;
                case 30: Key(true); break;
                case 31:
                    Key(false); Check(!night.NganHomeVisible && night.NganTab == "messages" && night.State.readEveningBatch, "grid did not open messages");
                    Check(!night.State.eveningSent.Contains("Q6"), "opening app also sent its first reply");
                    Capture("n2-evening-messages"); break;
                case 32: Key(true, UnityEngine.InputSystem.Key.Backspace); break;
                case 33: Key(false); Check(night.NganHomeVisible, "messages back home"); break;
                case 34: MouseAt(PhotosTileX(), viewportPhone.y + 360, true); break;
                case 35:
                    mouseState.buttons = 0; Check(!night.NganHomeVisible && night.NganTab == "photos" && night.State.sawPhotos, "mouse did not open Photos: home=" + night.NganHomeVisible + " tab=" + night.NganTab + " pos=" + mouse.position.ReadValue() + " screen=" + Screen.width + "x" + Screen.height); break;
                case 36: MouseAt(viewportPhone.center.x, viewportPhone.yMax - 20, true); break;
                case 37: mouseState.buttons = 0; Check(night.NganHomeVisible, "mouse home indicator did not return home"); break;
                case 38: story.player.SetPhone(0); break;
                case 39: story.player.SetPhone(1); Check(night.NganHomeVisible, "reopening did not show home"); break;
                case 40:
                    night.OpenNganTab("calculator");
                    Check(night.NganTab == "calculator", "N2 evening calculator");
                    break;
                case 41: CheckProjection(1); Capture("n2-evening"); break;
                case 42:
                    story.player.SetPhone(0); night.State.stage = MorningStage.Ended;
                    night.State.assemblySteps = 4; night.State.lampTested = true;
                    Check(night.BeginThree(), "begin N3"); break;
                case 43: Capture("n3-alarm"); break;
                case 44: Key(true); break;
                case 45:
                    Key(false); Check(night.Third.stage == NightThreeStage.ToGas, "Enter did not dismiss N3 alarm");
                    night.Third.stage = NightThreeStage.Evening; story.State.number_choice = "blocked";
                    night.Third.v1Delivered = true; story.player.SetPhone(1);
                    Check(night.NganHomeVisible, "N3 phone did not open home"); break;
                case 46: CheckProjection(1); Capture("n3-home"); break;
                case 47: Key(true, UnityEngine.InputSystem.Key.RightArrow); break;
                case 48: Key(false); break;
                case 49: Key(true); break;
                case 50:
                    Key(false); Check(!night.NganHomeVisible && story.State.number_choice == "blocked", "opening app activated unblock action");
                    Check(ThreeTab() == "stranger", "N3 stranger tab"); break;
                case 51: CheckProjection(1); Capture("n3-stranger"); break;
                case 52: Key(true); break;
                case 53:
                    Key(false); Check(story.State.number_choice != "blocked", "Enter did not activate unblock action");
                    heldState = new KeyboardState(UnityEngine.InputSystem.Key.D); break;
                case 54:
                    heldState = new KeyboardState();
                    Check(ThreeTab() == "profile", "D did not switch to profile tab"); break;
                case 55: CheckProjection(1); Capture("n3-profile"); break;
                case 56:
                    foreach (string file in captures)
                        Check(File.Exists(Path.Combine(NightPersistence.DataRoot, file + ".png")), "missing " + file);
                    Debug.Log("NIGHT_PHONE_UI_KEYBOARD_CAPTURE_PASSED"); Finish(0); return;
            }
            next = EditorApplication.timeSinceStartup + 1;
        }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }
    static void Finish(int code)
    {
        InputSystem.onBeforeUpdate -= QueueHeldState;
        if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.onAfterUpdate -= KeepCompetingKeyboardCurrent;
        if (competingKeyboard != null) InputSystem.RemoveDevice(competingKeyboard);
        if (ownsKeyboard && keyboard != null) InputSystem.RemoveDevice(keyboard);
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        SessionState.SetBool(Flag, false); EditorApplication.update -= Tick; EditorApplication.Exit(code);
    }
}
