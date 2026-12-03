using System;
using System.IO;
using System.Linq;
using UnityEngine.UIElements;
using BaGio12.Prototype;
using System.Reflection;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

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
    static readonly string[] captures = { "n1-phone", "n2-alarm", "n2-ngan", "n2-own", "n3-alarm", "n3-stranger", "n3-profile", "n2-home", "n2-storage", "n2-evening-messages", "n3-home", "n2-morning-home", "n3-own-home" };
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
        step = 0; next = EditorApplication.timeSinceStartup + 2; deadline = next + 190;
        EditorApplication.update += Tick;
    }
    static void KeepCompetingKeyboardCurrent() => competingKeyboard?.MakeCurrent();
    static void Check(bool ok, string message) { if (!ok) throw new Exception("PHONE UI: " + message); }
    static void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(NightPersistence.DataRoot, name + ".png"));
    // Registered after the hook's Push callback so a physical state refresh cannot
    // overwrite the review's held key before the same input update reaches the HUD.
    static void QueueHeldState()
    {
        if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, heldState);
        if (mouse != null && mouse.added) InputSystem.QueueStateEvent(mouse, mouseState);
    }
    // EditorApplication.update can report the desktop Screen size on Retina Mac.
    // Use the size sampled inside the running player's Update instead.
    // The home grid follows the phone screen top since #198 (NightPhoneHome: top + 310).
    static void ClickApp(string id)
    {
        var root = PhonePrototype.Instance.GetComponent<UIDocument>().rootVisualElement;
        var tile = root.Q<VisualElement>("FollowupApp-" + id);
        Check(tile != null, "missing app icon " + id);
        Check(tile.worldBound.width > 0 && tile.worldBound.height > 0, "app icon has no clickable area");
        using (var click = PointerUpEvent.GetPooled()) { click.target = tile; tile.SendEvent(click); }
    }
    static void MouseAt(float x, float y, bool down) => mouseState = new MouseState { position = new Vector2(x * viewportSize.y / 1080f, viewportSize.y - y * viewportSize.y / 1080f), buttons = (ushort)(down ? 1 : 0) };
    static void Key(bool down, UnityEngine.InputSystem.Key key = UnityEngine.InputSystem.Key.Enter) => heldState = down ? new KeyboardState(key) : new KeyboardState();
    static void SeedChat()
    {
        var ui = PhonePrototype.Instance;
        var contact = new Contact { id = "layout-review", name = "Mẹ", status = "Không hoạt động" };
        var method = typeof(PhonePrototype).GetMethod("Transcript", BindingFlags.Instance | BindingFlags.NonPublic);
        var messages = (System.Collections.Generic.List<Message>)method.Invoke(ui, new object[] { contact.id });
        for (int i = 0; i < 12; i++)
            messages.Add(new Message { from = i % 4 == 3 ? "me" : "them", time = "21:26",
                text = "Có số lạ xưng là mẹ nhắn tới. Đó là người yêu cũ giả làm cô, cháu đừng trả lời." });
        var shown = (System.Collections.Generic.List<Message>)typeof(PhonePrototype)
            .GetMethod("Shown", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, new object[] { contact });
        shown.AddRange(messages);
        typeof(PhonePrototype).GetMethod("ShowChat", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, new object[] { contact });
    }

    static void CheckChatLayout()
    {
        var root = PhonePrototype.Instance.GetComponent<UIDocument>().rootVisualElement;
        var bubbles = root.Query<VisualElement>("ChatBubble").ToList();
        Check(bubbles.Count > 0, "chat has no bubbles");
        var composer = root.Q<VisualElement>("ChatComposer");
        var viewport = bubbles[0].GetFirstAncestorOfType<ScrollView>().contentViewport;
        Check(viewport.worldBound.yMax <= composer.worldBound.yMin + 1, "messages overlap the input field");
        foreach (var bubble in bubbles)
        {
            var body = bubble.Q<Label>("ChatMessageBody");
            var timestamp = bubble.Q<Label>("ChatMessageTime");
            Check(body.layout.height > 30 && body.layout.yMax <= bubble.layout.height, "message clipped by bubble");
            if (timestamp != null)
                Check(timestamp.layout.yMin >= body.layout.yMax - 1 && timestamp.layout.yMax <= bubble.layout.height,
                    "timestamp overlaps message or exceeds bubble");
        }
        Debug.Log("CHAT_BUBBLE_LAYOUT_PASSED count=" + bubbles.Count);
    }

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
                case 0:
                    Check(persistence.StartNewGame(), "new game"); story.State.hasNganPhone = true;
                    story.State.stage = NightStage.Room; story.player.SetPhone(1); SeedChat(); break;
                case 1: CheckChatLayout(); Capture("n1-phone"); break;
                case 2:
                    story.player.SetPhone(0); story.State.night1_slept = true;
                    story.FinishNight(); Check(night.Begin(), "begin N2"); break;
                case 3: Capture("n2-alarm"); break;
                case 4: Key(true); break;
                case 5:
                    Key(false); Check(night.State.stage == MorningStage.Breakfast, "Enter did not dismiss N2 alarm");
                    story.player.SetPhone(1); step = -4; break;
                case -4:
                    Check(night.NganHomeVisible && night.FollowupHomeVisible, "morning phone bypassed icons");
                    Check(PhonePrototype.Instance.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("FollowupApp-messages") != null,
                        "morning messages icon missing");
                    Capture("n2-morning-home"); break;
                case -3: Key(true); break;
                case -2: Key(false); Check(!night.NganHomeVisible && night.State.roomReply == "unanswered", "opening messages sent a reply"); break;
                case -1:
                    Check(night.MorningSender == null && PhonePrototype.Instance.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("morning-list") != null,
                        "messages app skipped the conversation list");
                    Check(story.State.messages.Count == 0 || night.MorningSenders().Count > 0, "conversation list is empty");
                    Capture("n2-morning-list"); step = -10; break;
                case -10: Key(true); break;
                case -9: Key(false); Check(night.MorningSender == night.MorningSenders()[0], "Enter did not open the first conversation: " + night.MorningSender); step = 6; break;
                case 6: Check(PhonePrototype.Instance.MorningThreadVisible, "morning thread UI missing"); CheckChatLayout(); Capture("n2-ngan"); break;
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
                case 15: Check(night.FollowupHomeVisible, "own phone bypassed icons"); Capture("n2-own"); break;
                case 16:
                    story.player.SetPhone(0); night.State.stage = MorningStage.Evening;
                    night.State.readEveningBatch = false; story.Clock.Set("21:08", 1); story.player.SetPhone(1);
                    Check(night.NganHomeVisible, "N2 phone did not open home"); break;
                case 17: Capture("n2-home"); break;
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
                    Check(night.MorningSender == null && PhonePrototype.Instance.MorningThreadVisible &&
                        PhonePrototype.Instance.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("morning-list") != null,
                        "evening messages skipped the conversation list");
                    Capture("n2-evening-messages"); break;
                case 32: Key(true, UnityEngine.InputSystem.Key.Backspace); break;
                case 33: Key(false); Check(night.NganHomeVisible, "messages back home"); break;
                case 34: ClickApp("photos"); break;
                case 35:
                    mouseState.buttons = 0; Check(!night.NganHomeVisible && night.NganTab == "photos" && night.State.sawPhotos, "mouse did not open Photos: home=" + night.NganHomeVisible + " tab=" + night.NganTab + " pos=" + mouse.position.ReadValue() + " screen=" + Screen.width + "x" + Screen.height); break;
                case 36: MouseAt(viewportPhone.center.x, viewportPhone.yMax - 20, true); break;
                case 37: mouseState.buttons = 0; Check(night.NganHomeVisible, "mouse home indicator did not return home"); break;
                case 38: story.player.SetPhone(0); break;
                case 39: story.player.SetPhone(1); Check(night.NganHomeVisible, "reopening did not show home"); break;
                case 40:
                    story.player.SetPhone(0); night.State.stage = MorningStage.Ended;
                    night.State.assemblySteps = 4; night.State.lampTested = true;
                    Check(night.BeginThree(), "begin N3"); break;
                case 41: Capture("n3-alarm"); break;
                case 42: Key(true); break;
                case 43:
                    Key(false); Check(night.Third.stage == NightThreeStage.ToGas, "Enter did not dismiss N3 alarm");
                    night.Third.stage = NightThreeStage.Evening; story.State.number_choice = "blocked";
                    night.Third.v1Delivered = true; story.player.SetPhone(1);
                    Check(night.NganHomeVisible, "N3 phone did not open home"); break;
                case 44: Capture("n3-home"); break;
                case 45: Key(true, UnityEngine.InputSystem.Key.RightArrow); break;
                case 46: Key(false); break;
                case 47: Key(true); break;
                case 48:
                    Key(false); Check(!night.NganHomeVisible && story.State.number_choice == "blocked", "opening app activated unblock action"); break;
                case 49: Capture("n3-stranger"); break;
                case 50: Key(true); break;
                case 51:
                    Key(false); Check(story.State.number_choice != "blocked", "Enter did not activate unblock action");
                    heldState = new KeyboardState(UnityEngine.InputSystem.Key.D); break;
                case 52:
                    heldState = new KeyboardState();
                    var tab = typeof(NightTwoMorning).GetField("threeTab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    Check((string)tab.GetValue(night) == "profile", "D did not switch to profile tab"); break;
                case 53: Capture("n3-profile"); break;
                case 54:
                    story.player.SetPhone(2); break;
                case 55:
                    Check(night.FollowupHomeVisible, "N3 own phone bypassed icons");
                    Capture("n3-own-home"); break;
                case 56: ClickApp("clock"); break;
                case 57:
                    mouseState.buttons = 0; Check(!night.FollowupHomeVisible, "N3 clock icon did not open");
                    Key(true, UnityEngine.InputSystem.Key.Backspace); break;
                case 58:
                    Key(false); Check(night.FollowupHomeVisible, "N3 own phone did not return home");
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
