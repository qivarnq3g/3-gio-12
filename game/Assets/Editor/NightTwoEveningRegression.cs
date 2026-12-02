using System;
using System.IO;
using System.Linq;
using BaGio12.Persistence;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class NightTwoEveningRegression
{
    const string Flag = "NightTwoEveningRegression";
    static NightOneDirector story;
    static NightTwoMorning night;
    static NightPersistence persistence;
    static int step, captureStep, captureFrame;
    static bool capturing;
    static EditorWindow captureView;
    static double deadline;

    static NightTwoEveningRegression()
    { if (SessionState.GetBool(Flag, false)) EditorApplication.playModeStateChanged += Changed; }

    public static void Run() => Start(false);
    public static void Capture() => Start(true);
    static void Start(bool capture)
    {
        if (capture && Application.isBatchMode) throw new Exception("Capture requires an Editor Game View, not batchmode.");
        SessionState.SetBool(Flag + "Capture", capture);
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("THREEGIO12_DATA_ROOT")))
            Environment.SetEnvironmentVariable("THREEGIO12_DATA_ROOT", Path.GetFullPath(Path.Combine("Library", Flag, Guid.NewGuid().ToString("N"))));
        Environment.SetEnvironmentVariable("THREEGIO12_SKIP_START_MENU", "1");
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }

    static void Changed(PlayModeStateChange mode)
    {
        if (mode != PlayModeStateChange.EnteredPlayMode) return;
        try
        {
            Application.runInBackground = true;
            AddFixtures();
            capturing = SessionState.GetBool(Flag + "Capture", false); captureStep = 0;
            if (capturing)
            {
                captureView = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView, UnityEditor"));
                captureView.position = new Rect(40, 40, 1280, 800); captureView.Show(); captureView.Focus();
            }
            step = 0; deadline = EditorApplication.timeSinceStartup + 90; EditorApplication.update += Tick;
        }
        catch (Exception error) { Debug.LogException(error); Finish(null); }
    }

    // Stand-ins only for scene models that are not merged yet, so the evening logic can be exercised.
    static void AddFixtures()
    {
        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool Visible(string name) => all.Any(t => t.name == name && t.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled));
        if (Environment.GetEnvironmentVariable("THREEGIO12_REQUIRE_EVENING_MODELS") == "1")
        {
            foreach (string name in new[] { "Night2_BreadCart", "Night2_Shelf", "Night2_ClampLamp", "Night2_RiceShop", "Night2_MilkTea" })
            {
                var model = all.FirstOrDefault(t => t.name == name);
                Check(model != null && Visible(name), "real model missing: " + name);
                Check(model.GetComponentsInChildren<MeshFilter>(true).Any(m =>
                    AssetDatabase.GetAssetPath(m.sharedMesh) == "Assets/Art/Models/Props/" + name + ".fbx"),
                    "expected FBX mesh, not a stand-in: " + name);
            }
            foreach (var dish in NightOneRealisticSetup.RiceCounterDishes)
                Check(Visible(dish.name) && all.First(t => t.name == dish.name).GetComponentsInChildren<MeshFilter>(true).Any(m =>
                    AssetDatabase.GetAssetPath(m.sharedMesh) == $"Assets/Art/Models/Props/{dish.prop}.fbx"),
                    "rice counter tray missing: " + dish.name);
            foreach (var (body, model) in new[] { ("NPC_N2_BreadSeller", "char_person_breadvendor"), ("NPC_N3_GasAttendantBody", "char_person_gasattendant"), ("NPC_N2_RiceSellerBody", "char_person_riceseller"), ("NPC_N2_RiceCustomer", "char_person_ricecustomer") })
                Check(all.Any(t => t.name == body && t.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r =>
                    AssetDatabase.GetAssetPath(r.sharedMesh) == $"Assets/Art/Characters/{model}.fbx")),
                    "scanned NPC missing: " + body);
            Check(all.Any(t => t.name == "PARK_N2_EveningBike"), "real evening parking marker missing");
            Check(all.Any(t => t.name == "PARK_N2_RiceShop"), "real rice-shop parking marker missing");
            Debug.Log("NIGHT_TWO_EVENING_REAL_MODELS_CONFIRMED_NO_FIXTURES");
            return;
        }
        void Fixture(string name, Vector3 at)
        {
            if (Visible(name)) return;
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = name;
            o.transform.position = at; o.transform.localScale = Vector3.one * .3f;
            UnityEngine.Object.Destroy(o.GetComponent<Collider>());
        }
        Fixture("Night2_BreadCart", NightTwoMorning.Breakfast);
        Fixture("Night2_Shelf", NightTwoMorning.Room);
        Fixture("Night2_ClampLamp", NightTwoMorning.Room + Vector3.up);
        Fixture("Night2_RiceShop", NightTwoMorning.RiceShop);
        Fixture("Night2_MilkTea", NightTwoMorning.LienDesk);
        if (!all.Any(t => t.name == "PARK_N2_EveningBike"))
        { var spot = new GameObject("PARK_N2_EveningBike"); spot.transform.position = NightTwoMorning.Parking + Vector3.right * 2; }
    }

    static void Check(bool value, string text) { if (!value) throw new Exception("NIGHT_TWO_EVENING: " + text); }
    static bool HasMessage(string part) => story.State.messages.Any(x => x.Contains(part));

    static void PlayMorning(bool slept, string reply, string numberChoice, string replyTime = null)
    {
        Check(persistence.StartNewGame(), "new game");
        story.State.hasNganPhone = true; story.State.night1_slept = slept; story.State.number_choice = numberChoice;
        story.FinishNight(); Check(night.Begin(), "night 1 handoff");
        Check(night.StopAlarm(), "alarm");
        Check(night.PromptFor("lien", 0) == "" && !night.AskLien(), "morning breakfast lien prompt");
        story.player.Teleport(NightTwoMorning.Breakfast); Check(night.EatBreakfast(), "breakfast");
        if (reply != null && replyTime == null) Check(night.ReplyRoom(reply == "given"), "morning room reply");
        NightTwoSceneFixtures.TakeBikeTrip(story, NightTwoMorning.Parking, NightTwoMorning.Store, "08:10", "08:30");
        Check(night.BuyFurniture(), "purchase");
        NightTwoSceneFixtures.TakeBikeTrip(story, NightTwoMorning.Store, NightTwoMorning.Parking, "09:00", "09:20");
        story.player.Teleport(NightTwoMorning.Gate); night.State.gateElapsed = 0;
        Check(night.PromptFor("lien", 0) == "" && !night.AskLien(), "morning gate lien prompt");
        Check(night.PassGate(), "gate");
        story.player.Teleport(NightTwoMorning.Room);
        for (int i = 0; i < 4; i++) Check(night.Assemble(i), "shelf");
        Check(night.TestLamp(), "lamp");
        if (replyTime != null) Check(story.Clock.Set(replyTime, 1) && night.ReplyRoom(reply == "given"), "late room reply");
        Check(night.Rest(), "rest");
    }

    static void RiceTrip()
    {
        story.player.Teleport(NightTwoMorning.Room); Check(!night.Mount(), "remote evening mount");
        NightTwoSceneFixtures.TakeBikeTrip(story, NightTwoMorning.EveningBike, NightTwoMorning.RiceShop, "21:30", "21:36");
        Check(night.State.stage == MorningStage.RiceShop && night.State.sawBikeMoved && !night.Mount(), "rice shop arrival");
        Check(night.PromptFor("lien", 0) == "", "rice shop lien prompt");
        story.player.Teleport(NightTwoMorning.Room); Check(!night.BuyRice(), "remote rice");
        bool atGlass = story.State.night1_slept;
        var inside = atGlass ? new Vector3(61.1f, .04f, -.05f) : new Vector3(57.8f, .04f, -2.65f);
        var aim = atGlass ? new Vector3(61.1f, 1.2f, -.5f) : new Vector3(58.43f, .7f, -1.28f);
        Check(Vector3.Distance(inside, NightTwoMorning.RiceShop) > 4, "counter test within parking radius");
        story.player.Teleport(inside);
        NightTwoSceneFixtures.PressAt(story.player, aim, "rice");
        Check(story.Subtitle.Contains("Cô bán cơm") && night.State.hasRice && !night.BuyRice(), "counter purchase or dialogue missing");
        Check(night.Objective.Contains("về nhà trọ") && persistence.Flush() && persistence.ContinueSaved()
            && night.State.hasRice && night.Objective.Contains("về nhà trọ"), "rice purchase or return objective lost on reload");
        NightTwoSceneFixtures.TakeBikeTrip(story, NightTwoMorning.RiceShop, NightTwoMorning.EveningBike, "21:40", "21:45");
        Check(night.State.stage == MorningStage.Home, "home arrival");
    }

    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Night two evening test timeout");
            story = UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            if (story == null || (persistence = story.GetComponent<NightPersistence>())?.Ready != true || story.Morning == null) return;
            night = story.Morning; story.player.ResumeControl();
            if (step % 2 == 1 && night.Transitioning) return;
            if (capturing && step == 1)
            {
                captureView.Repaint();
                string image = Path.Combine(NightPersistence.DataRoot, "evening-review.png");
                if (captureStep == 0)
                {
                    if (File.Exists(image)) File.Delete(image);
                    story.player.SetPhone(1); night.OpenNganTab("messages");
                    typeof(NightTwoMorning).GetField("scroll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(night, Vector2.zero);
                    captureFrame = Time.frameCount; captureStep = 1;
                }
                else if (captureStep == 1 && Time.frameCount > captureFrame + 4)
                { ScreenCapture.CaptureScreenshot(image); captureStep = 2; }
                else if (captureStep == 2 && File.Exists(image)) Finish("NIGHT_TWO_EVENING_CAPTURE_SAVED");
                return;
            }
            switch (step)
            {
                case 0: PlayMorning(true, "given", "ignored"); step = 1; return;
                case 1: TeaBranch(); step = 2; return;
                case 2:
                    if (!Application.isBatchMode && !File.Exists(Path.Combine(NightPersistence.DataRoot, "evening-preview.png"))) return;
                    Sleep(); step = 3; return;
                case 3:
                    Check(night.State.stage == MorningStage.Ended && night.State.night2Slept && !night.State.vigilDozed, "sleep ending");
                    Check(story.State.clock == "06:29" && story.State.clockDay == 2, "sleep clock");
                    Check(night.State.strangerDelivered == 4 && HasMessage("me de den phong con"), "late stranger message");
                    Check(persistence.Flush() && persistence.ContinueSaved() && night.State.stage == MorningStage.Ended, "ended reload");
                    PlayMorning(false, null, "ignored"); step = 5; return;
                case 5: DozeBranch(); step = 7; return;
                case 7:
                    Check(night.State.stage == MorningStage.Vigil && night.State.vigilSeconds < 1 &&!story.player.ExternalUI, "two-night vigil starts in room");
                    Check(night.PromptFor("lien", 0) == "", "vigil lien prompt");
                    night.VigilTick(5, true); night.VigilTick(9, false);
                    Check(night.State.stage == MorningStage.Vigil, "dozed too early");
                    night.VigilTick(2, false);
                    Check(night.State.stage == MorningStage.Ended && night.State.vigilDozed && !night.State.teaArrived, "doze ending");
                    PlayMorning(true, "refused", "blocked"); step = 9; return;
                case 9: AlarmBranch(); step = 11; return;
                case 11:
                    Check(night.State.stage == MorningStage.Vigil && night.State.vigilSeconds == NightTwoEvening.VigilLength && story.State.clock == "03:12", "single vigil rings alarm");
                    var ringing = story.CaptureSave(); Check(NightSaveData.Valid(ringing), "alarm save invalid");
                    Check(story.ApplySave(ringing) && night.StopNightTwoAlarm(), "alarm restored after load");
                    Check(night.State.stage == MorningStage.Ended && !night.State.vigilDozed && night.State.strangerDelivered == 0, "alarm ending");
                    PlayMorning(true, null, "ignored"); step = 13; return;
                case 13:
                    UnansweredBranch();
                    PlayMorning(true, "given", "ignored", "15:00"); step = 15; return;
                case 15:
                    LateReplyBranch();
                    Check(persistence.StartNewGame() && !story.InNightTwo && story.observers.All(x => x.enabled), "restart did not restore night one");
                    Finish("NIGHT_TWO_EVENING_PASSED"); return;
            }
        }
        catch (Exception e) { Debug.LogException(e); Finish(null); }
    }

    static void TeaBranch()
    {
        Check(night.State.stage == MorningStage.Evening && story.State.clock == "21:00" && night.State.odometer == 12425, "evening start");
        Check(night.PromptFor("lien", 0) == "Hỏi cô Liên có ai gửi gì không", "evening lien prompt");
        Check(HasMessage("Mẹ · 12:20: Tối cô gửi cháu ly trà sữa nhé") && HasMessage("Cháu nhớ ăn tối nhé.") && HasMessage("Cô nói thật với cháu"), "daytime batches");
        Check(!night.State.teaArrived && !HasMessage("Cháu còn giữ máy giúp cô chứ?"), "early delivery or unanswered text after reply");
        RiceTrip();
        Check(night.State.odometer == 12426 && night.State.odoLog.Count == 8 && night.State.odoLog[4].km == 12425, "evening mileage");
        Check(night.State.odoLog.Select(x => x.engineOn).SequenceEqual(new[] { true, false, true, false, true, false, true, false }), "evening engine log");
        Check(night.State.teaArrived && !night.State.teaCallPending && night.State.lienEveningSaid, "tea announced on return");
        Check(night.State.strangerDelivered >= 2 && HasMessage("khong ai biet con di da lat"), "stranger messages");
        story.player.Teleport(NightTwoMorning.Room); Check(!night.TakeTea(), "remote tea");
        story.player.Teleport(NightTwoMorning.LienDesk);
        Check(night.PromptFor("lien", 0) == "Hỏi cô Liên có ai gửi gì không" && night.AskLien(), "home lien prompt or ask");
        Check(night.TakeTea() && story.player.ExternalUI, "tea page");
        Check(night.DecideTea(true) && night.State.drankMilkTea && !night.DecideTea(false), "tea choice");
        Check(!night.SendEvening("Q5") && !night.SendEvening("room:given"), "locked question sent");
        night.OpenNganTab("photos"); night.OpenNganTab("storage");
        Check(night.SendEvening("Q5") && night.SendEvening("Q4") && night.SendEvening("Q6") && !night.SendEvening("Q4"), "evening questions");
        Check(night.State.momSuspicion == 0 && night.SendEvening("Q7") && night.State.momSuspicion == 1, "Q7 suspicion");
        night.OpenNganTab("calculator"); night.PressCalculator("1"); night.PressCalculator("2"); night.PressCalculator("=");
        Check(night.State.vaultWrongAttempts == 1, "vault attempt");
        Check(night.SetNganPasscode() && !night.SetNganPasscode(), "passcode");
        var snap = story.CaptureSave(); Check(NightSaveData.Valid(snap), "evening save invalid");
        night.State.vaultWrongAttempts = 9;
        Check(story.ApplySave(snap) && night.State.vaultWrongAttempts == 1 && night.State.setNganPasscode && night.State.eveningSent.Count == 4
            && night.State.teaArrived && night.State.drankMilkTea, "evening restore");
        var bad = story.CaptureSave(); bad.state.nightTwo.vigilSeconds = float.NaN; Check(!NightSaveData.Valid(bad), "NaN vigil accepted");
        bad = story.CaptureSave(); bad.state.nightTwo.eveningSent.Add("Q9"); Check(!NightSaveData.Valid(bad), "unknown question accepted");
        story.player.SetPhone(1); night.OpenNganTab("messages");
        string preview = Path.Combine(NightPersistence.DataRoot, "evening-preview.png");
        if (File.Exists(preview)) File.Delete(preview);
        ScreenCapture.CaptureScreenshot(preview);
    }

    static void Sleep()
    {
        story.player.SetPhone(0);
        story.player.Teleport(NightTwoMorning.Room); Check(night.OpenBed() && night.ChooseNight(true), "sleep choice");
    }

    static void DozeBranch()
    {
        Check(HasMessage("Cháu ở phòng mấy hả cháu?") && !night.State.teaArrived, "awake branch batch");
        Check(night.SendEvening("room:given") && night.State.roomReply == "given" && !night.SendEvening("room:refused"), "evening room reply");
        story.player.Teleport(NightTwoMorning.Room); Check(!night.ChooseNight(false), "night choice before dinner");
        RiceTrip();
        Check(!night.State.teaArrived && night.State.odometer == 12415, "awake branch mileage");
        story.player.Teleport(NightTwoMorning.Room); Check(night.ChooseNight(false), "vigil choice");
    }

    static void AlarmBranch()
    {
        Check(night.State.momSuspicion == 1 && !HasMessage("Cháu nhớ ăn tối nhé.") && HasMessage("Ừ, không sao cháu."), "suspicious batch");
        RiceTrip();
        Check(night.State.strangerDelivered == 0 && !night.State.teaArrived, "blocked number or tea leaked");
        story.player.Teleport(NightTwoMorning.Room); Check(night.ChooseNight(false), "single vigil choice");
    }

    static void CheckTeaVisible(bool visible)
    {
        night.SendMessage("RefreshWorld");
        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (string name in new[] { "Night2_MilkTea", "Ly trà sữa" })
            Check(all.First(t => t.name == name).gameObject.activeInHierarchy == visible, "tea visibility: " + name);
    }

    static void UnansweredBranch()
    {
        Check(night.State.roomReply == "unanswered" && night.State.momSuspicion == 1, "unanswered room choice");
        Check(HasMessage("Mẹ · 03:40: Cháu ở phòng mấy?") && HasMessage("Mẹ · 12:20: Cháu còn giữ máy giúp cô chứ?"), "unanswered noon batch");
        Check(HasMessage("Mẹ · 20:10: Cô nói thật với cháu") && !HasMessage("Cháu nhớ ăn tối nhé."), "unanswered evening batch");
        Check(!HasMessage("Tối cô gửi cháu ly trà sữa") && !HasMessage("Cô đọc rồi cháu ạ.") && !HasMessage("Ừ, không sao cháu."), "unanswered branch assumed a reply");
        RiceTrip();
        story.player.Teleport(NightTwoMorning.LienDesk);
        Check(!night.State.teaArrived && !night.State.teaCallPending && !night.TakeTea()
            && !night.DecideTea(true) && !night.SendEvening("Q4"), "unanswered branch delivered tea");
        CheckTeaVisible(false);

        var old = story.CaptureSave();
        foreach (var saved in new[] { old.state, old.checkpointState })
        {
            saved.nightTwo.roomReply = "given";
            saved.nightTwo.teaArrived = saved.nightTwo.teaTaken = saved.nightTwo.drankMilkTea = true;
            saved.nightTwo.eveningSent.Add("Q4");
        }
        Check(NightSaveData.Valid(old) && story.ApplySave(old), "legacy tea save failed to load");
        var restored = story.CaptureSave();
        foreach (var saved in new[] { restored.state, restored.checkpointState })
            Check(!saved.nightTwo.teaArrived && !saved.nightTwo.teaTaken && !saved.nightTwo.drankMilkTea
                && !saved.nightTwo.eveningSent.Contains("Q4"), "unearned legacy tea survived reload");
        CheckTeaVisible(false);
    }

    static void LateReplyBranch()
    {
        var messages = story.State.messages;
        int reply = messages.IndexOf("Bạn · 15:00 · Đã gửi: Cháu ở phòng 7.");
        int noon = messages.IndexOf("Mẹ · 12:20: Cháu còn giữ máy giúp cô chứ?");
        int evening = messages.FindIndex(x => x.StartsWith("Mẹ · 20:10: Tối cô gửi cháu ly trà sữa nhé"));
        Check(noon >= 0 && noon < reply && reply < evening, "late reply and batches out of order");
        Check(HasMessage("Mẹ · 12:20: Cháu còn giữ máy giúp cô chứ?") && !HasMessage("Mẹ · 12:20: Tối cô gửi"), "late reply changed noon batch");
        Check(HasMessage("Mẹ · 20:10: Tối cô gửi cháu ly trà sữa nhé") && HasMessage("Cháu nhớ ăn tối nhé.")
            && night.State.momSuspicion == 0, "late reply missing from evening batch");
        night.SendMessage("SetEveningClock", "21:09");
        Check(!night.State.teaArrived, "late reply delivered tea too early");
        CheckTeaVisible(false);
        night.SendMessage("SetEveningClock", "21:10");
        Check(night.State.teaArrived && !night.State.teaCallPending, "late reply did not deliver tea at 21:10");
        CheckTeaVisible(true);
    }

    static void Finish(string marker)
    {
        EditorApplication.update -= Tick; SessionState.SetBool(Flag, false);
        if (marker != null) Debug.Log(marker);
        EditorApplication.Exit(marker == null ? 1 : 0);
    }
}
