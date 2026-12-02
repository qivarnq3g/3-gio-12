using System;
using System.IO;
using System.Linq;
using BaGio12.Persistence;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class NightTwoMorningRegression
{
    static NightOneDirector story;
    static NightTwoMorning morning;
    static NightPersistence persistence;
    static int step;
    static double deadline;
    static bool reading;
    static NightTwoMorningRegression()
    { if (SessionState.GetBool("NightTwoMorningRegression",false)) EditorApplication.playModeStateChanged += Changed; }
    public static void Write() => Run(false);
    public static void Read() => Run(true);
    static void Run(bool read)
    {
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("THREEGIO12_DATA_ROOT"))) throw new Exception("Set isolated THREEGIO12_DATA_ROOT.");
        Environment.SetEnvironmentVariable("THREEGIO12_SKIP_START_MENU",read?"0":"1");
        SessionState.SetBool("NightTwoMorningRead",read); SessionState.SetBool("NightTwoMorningRegression",true);
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode)return;
        NightTwoSceneFixtures.AddMorning();
        Application.runInBackground=true; reading=SessionState.GetBool("NightTwoMorningRead",false);
        step=0;deadline=EditorApplication.timeSinceStartup+120;EditorApplication.update+=Tick;
    }
    static GameObject Find(string name) => UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name==name).gameObject;
    static void Check(bool value,string text) { if(!value) throw new Exception("NIGHT_TWO: "+text); }
    static void CheckFurnitureTargets(int nextTier = 0, bool testLamp = false)
    {
        var shelf = Find("Ráp kệ").GetComponent<MorningInteraction>();
        var lamp = Find("Đèn kẹp bàn").GetComponent<MorningInteraction>();
        Check(shelf.Prompt == (nextTier > 0 ? "Ráp tầng kệ " + nextTier : ""), "wrong shelf prompt");
        Check(lamp.Prompt == (testLamp ? "Kẹp đèn và bật thử" : ""), "wrong lamp prompt");
        Physics.SyncTransforms();
        foreach (var target in new[] { shelf, lamp })
        {
            var box = target.GetComponent<BoxCollider>();
            var solids = Physics.OverlapBox(box.transform.TransformPoint(box.center), box.size * .5f,
                box.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            Check(solids.Contains(box) == (target.Prompt != ""), "unexpected solid interaction volume: " + target.name);
        }
    }
    static void PressFurniture(string action, Vector3 aim)
    {
        var near = aim + Vector3.left * 1.2f;
        near.y = NightTwoMorning.Room.y;
        story.player.Teleport(near);
        NightTwoSceneFixtures.PressAt(story.player, aim, action);
    }
    static void StartMorning(bool slept)
    {
        Check(persistence.StartNewGame(),"new game failed");
        Check(!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="Night2 props").gameObject.activeSelf,"Night 2 props leaked into Night 1");
        Check(!story.InNightTwo && !morning.Begin(),"night 2 available before night 1 completion");
        Check(story.observers.All(x=>x.enabled),"night 1 observers left disabled");
        story.State.hasNganPhone=true;story.State.night1_slept=slept;story.State.prologue_beaten=2;
        story.FinishNight(); Check(morning.Begin(),"night 1 handoff");
        Check(story.State.prologue_beaten==2 && story.State.night1_slept==slept && story.State.clock=="06:30", "night 1 choices lost");
        Check(morning.State.odometer==(slept?12411:12400),"overnight mileage branch");
        Check(!morning.Begin() && !morning.TestLamp() && !morning.BuyFurniture(),"out-of-order action accepted");
        morning.SendMessage("ClosePage");morning.SendMessage("OpenPage","notebook");
        Check(story.player.ExternalUI && morning.State.stage==MorningStage.Alarm,"alarm screen dismissed without progressing");
        morning.SendMessage("RefreshWorld");
        Check(!Find("Night2_Shelf").activeSelf && !Find("Night2_ClampLamp").activeSelf && Find("Night2_BreadCart").activeInHierarchy,"premature shelf/lamp or hidden breakfast");
        Check(morning.StopAlarm(),"wake");
        CheckFurnitureTargets();
        var shelfBox = Find("Ráp kệ").GetComponent<BoxCollider>();
        var body = story.player.GetComponent<CharacterController>();
        // Cross the front edge of the future rack without stepping into the wall behind it.
        var edge = shelfBox.transform.position - Vector3.right * (shelfBox.size.x * .5f + body.radius * .5f);
        edge.y = NightTwoMorning.Room.y;
        story.player.Teleport(edge - Vector3.forward * .65f);
        Physics.SyncTransforms();
        body.Move(Vector3.forward * 1.3f);
        Check(story.player.transform.position.z > edge.z + .55f, "hidden shelf blocks walking before purchase");
        story.player.Teleport(NightTwoMorning.Room); Check(!morning.EatBreakfast(),"remote breakfast accepted");
        story.player.Teleport(NightTwoMorning.Breakfast); Check(morning.EatBreakfast(),"breakfast");
        Check(!morning.Mount(),"remote bike mount accepted");
        NightTwoSceneFixtures.TakeBikeTrip(story, NightTwoMorning.Parking, NightTwoMorning.Store, "08:10", "08:30");
        Check(morning.State.stage==MorningStage.Store,"store arrival");
        Check(Find("Mua kệ và đèn").GetComponent<BoxCollider>().size.y > .5f,"buy volume too small to aim at");
        story.player.Teleport(NightTwoMorning.BuyPoint + Vector3.forward * 1.5f);
        Check(morning.BuyFurniture(),"purchase beside the shelf kit inside the shop");
        NightTwoSceneFixtures.TakeBikeTrip(story, NightTwoMorning.Store, NightTwoMorning.Parking, "09:00", "09:20");
        Check(morning.State.stage==MorningStage.Gate && morning.State.odoLog.Count==4 && morning.State.odometer==(slept?12414:12403),"return mileage/log");
        Check(morning.State.odoLog.Select(x=>x.engineOn).SequenceEqual(new[]{true,false,true,false}),"engine log order");
    }
    static void PassGate(bool seen)
    {
        var origin = NightTwoMorning.Lien + Vector3.up * 1.5f;
        var eye = origin + Vector3.back * 1.5f;
        morning.State.gateElapsed=seen?9:0;
        Physics.SyncTransforms(); Check(morning.LienCanSee(eye)==seen,"gate visibility fixture");
        if(seen)
        {
            var wall = new GameObject("Regression sight blocker");
            wall.transform.position = (origin + eye) / 2;
            wall.AddComponent<BoxCollider>().size = new Vector3(.5f,.5f,.2f);
            Physics.SyncTransforms();Check(!morning.LienCanSee(eye),"Lien sees through wall");
            wall.GetComponent<Collider>().enabled=false;UnityEngine.Object.Destroy(wall);Physics.SyncTransforms();
            // Exercise the observer update in the real scene before approaching the gate.
            story.player.Teleport(eye - Vector3.up * 1.6f);
            story.player.eyes.transform.position = eye;
            morning.SendMessage("Update");
        }
        story.player.Teleport(NightTwoMorning.Gate);
        // Walking through the gate must advance on its own; no E press.
        if (morning.State.stage==MorningStage.Gate) morning.SendMessage("Update");
        Check(morning.State.stage==MorningStage.Assembly && morning.State.lienSawMorning==seen && !story.Busy,"walking through gate did not advance (or became failure/chase)");
        Check(story.State.prologue_beaten==2,"gate applied a capture penalty");
        story.player.Teleport(NightTwoMorning.Room);
        Check(!morning.Assemble(2),"shelf skips a tier");
        morning.SendMessage("Update");
        var kit = Find("Night2_ShelfKit");
        var carton = kit.GetComponentInChildren<MeshRenderer>();
        Check(kit.activeInHierarchy && carton != null && carton.enabled, "missing visible kit box in room 7");
        var shelfSpot = Find("Night2_Shelf").transform.position;
        var bottom = carton.bounds.center;
        bottom.y = carton.bounds.min.y;
        Check(Vector2.Distance(new Vector2(bottom.x, bottom.z), new Vector2(shelfSpot.x, shelfSpot.z)) < .05f,
            "kit box mesh does not mark the shelf spot");
        if (Environment.GetEnvironmentVariable("THREEGIO12_REQUIRE_MORNING_MODELS") == "1")
        {
            Check(AssetDatabase.GetAssetPath(carton.GetComponent<MeshFilter>().sharedMesh) == "Assets/Art/Models/Props/HomewareShop_ShelfKit_Box.fbx",
                "wrong room kit box model");
            var floorRay = new Ray(bottom + Vector3.up * .5f, Vector3.down);
            Check(RoomMesh().Raycast(floorRay, out var floor, 1f) && Mathf.Abs(bottom.y - floor.point.y) < .02f, "kit box is not resting on the room floor");
        }
    }
    static MeshCollider RoomMesh() => UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)
        .Single(c => c.name == "env_room7" && c.enabled);
    static void CheckShelfClearance()
    {
        var room = RoomMesh();
        var shelf = Find("Night2_Shelf").transform;
        Physics.SyncTransforms();
        for (int i = 1; i <= 4; i++)
        {
            var tier = shelf.Find("Tier_" + i);
            var renderer = tier == null ? null : tier.GetComponent<MeshRenderer>();
            Check(renderer != null && renderer.enabled && tier.gameObject.activeInHierarchy, "missing shelf tier " + i);
            var bounds = renderer.bounds;
            if (i == 1)
            {
                var foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                Check(room.Raycast(new Ray(foot + Vector3.up * .1f, Vector3.down), out var floor, .3f)
                    && Mathf.Abs(foot.y - floor.point.y) < .01f, "shelf feet are not resting on the floor");
                // The bottom touches the tile. Only the part above it must clear the wall.
                bounds.SetMinMax(bounds.min + Vector3.up * .005f, bounds.max);
            }
            bool HitsRoom(Vector3 offset) => Physics.OverlapBox(bounds.center + offset, bounds.extents,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Contains(room);
            Check(!HitsRoom(Vector3.zero), "tier " + i + " intersects the room 7 wall or window sill");
            Check(HitsRoom(Vector3.right * .08f), "tier " + i + " is more than 8 cm from the room 7 wall");
        }
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Night two test timeout");
            story=UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            if(story==null || (persistence=story.GetComponent<NightPersistence>())?.Ready!=true || story.Morning==null)return;
            morning=story.Morning;story.player.ResumeControl();
            if(step==0)
            {
                if(reading)
                {
                    Check(persistence.ContinueSaved(),"fresh process cannot continue");
                    Check(story.InNightTwo && morning.State.stage==MorningStage.Assembly && morning.State.assemblySteps==2
                        && morning.State.roomReply=="given" && morning.State.lienSawMorning && morning.State.odometer==12414,"cross-process data lost");
                    CheckFurnitureTargets(3);
                    Check(!morning.Assemble(0) && morning.Assemble(2) && morning.Assemble(3),"continue assembly");
                    morning.SendMessage("RefreshWorld");
                    Check(Find("Night2_ClampLamp").activeInHierarchy && Find("Tier_4").activeInHierarchy,"completed shelf/lamp visual state");
                    if (Environment.GetEnvironmentVariable("THREEGIO12_REQUIRE_MORNING_MODELS") == "1") CheckShelfClearance();
                    Check(morning.TestLamp(),"lamp");
                    morning.SendMessage("Update");
                    var deskLight = Find("Night2_ClampLamp").GetComponentInChildren<Light>(true);
                    Check(deskLight.enabled && Vector3.Distance(deskLight.transform.position,Find("Night2_ClampLamp_Bulb").GetComponent<Renderer>().bounds.center)<.05f,"desk lamp light is not at the bulb");
                    if (Environment.GetEnvironmentVariable("THREEGIO12_REQUIRE_MORNING_MODELS") == "1")
                    {
                        var topTray = Find("Tier_4").GetComponent<Renderer>().bounds;
                        var beam = new Ray(deskLight.transform.position, deskLight.transform.forward);
                        Check(deskLight.type == LightType.Spot && topTray.IntersectRay(beam, out var distance) && distance < deskLight.range,
                            "the beam from the desk lamp does not reach the top tray");
                    }
                    Check(persistence.Flush(),"pre-nap flush");
                    Check(morning.Rest() && story.CaptureSave()==null,"transition emitted half-built save");step=1;return;
                }
                StartMorning(false); Check(!morning.ReplyRoom(true),"D6 shown on staying-up branch");PassGate(false);
                for(int i=0;i<4;i++)
                {
                    CheckFurnitureTargets(i + 1);
                    var shelf = Find("Night2_Shelf").transform;
                    var aim = i == 0 ? shelf.position + Vector3.up * .12f
                        : shelf.GetComponentInChildren<Renderer>().bounds.center;
                    PressFurniture("shelf", aim);
                    Check(morning.State.assemblySteps == i + 1, "tier input");
                }
                CheckFurnitureTargets(testLamp: true);
                PressFurniture("lamp", Find("Night2_ClampLamp_Bulb").GetComponent<Renderer>().bounds.center);
                Check(morning.State.lampTested && morning.State.stage == MorningStage.Rest, "lamp input");
                CheckFurnitureTargets();
                Check(persistence.Flush() && persistence.ContinueSaved() && morning.State.stage == MorningStage.Rest
                    && Find("Night2_ClampLamp").GetComponentInChildren<Light>().enabled, "rest reload");
                CheckFurnitureTargets();
                morning.State.restSeconds=60;morning.SendMessage("Update");
                Check(morning.Transitioning,"forced nap did not start");step=2;return;
            }
            if(step==2)
            {
                if(morning.Transitioning)return;
                Check(morning.State.stage==MorningStage.Evening && story.State.clock=="21:00" && morning.State.odometer==12414,"awake branch afternoon mileage");
                StartMorning(true);PassGate(true);
                var beforeReply=story.CaptureSave();
                Check(morning.ReplyRoom(false) && morning.State.momSuspicion==1,"refused room branch");
                Check(story.ApplySave(beforeReply) && morning.State.roomReply=="unanswered","room choice rollback");
                int before=story.State.messages.Count;
                Check(morning.ReplyRoom(true) && !morning.ReplyRoom(false) && story.State.messages.Count==before+1,"reply generated daytime mom response or duplicate");
                Check(morning.Assemble(0) && morning.Assemble(1),"partial assembly");
                morning.SendMessage("RefreshWorld");
                Check(!Find("Night2_ShelfKit").activeSelf, "kit box still visible after assembling tiers");
                Check(Find("Tier_2").activeInHierarchy && !Find("Tier_3").activeInHierarchy && !Find("Night2_ClampLamp").activeSelf,"partial shelf visual state");
                var invalid=story.CaptureSave(); invalid.state.nightTwo.odometer=float.NaN;
                Check(!NightSaveData.Valid(invalid) && !story.ApplySave(invalid),"invalid campaign data accepted");
                Check(morning.State.assemblySteps==2,"invalid save mutated world");
                Check(persistence.Flush(),"write partial assembly");
                var store=new LocalJsonStore<NightSaveData>(Path.Combine(NightPersistence.DataRoot,"night-one.json"),NightSaveData.Valid);
                Check(store.TryLoad(out var disk,out _) && disk.state.nightTwo.assemblySteps==2,"disk snapshot missing campaign");
                story.player.Teleport(NightTwoMorning.Room + Vector3.back,330);story.player.RestoreView(8,false);
                string preview=Path.Combine(NightPersistence.DataRoot,"morning-preview.png");
                if(File.Exists(preview))File.Delete(preview);
                if (Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    Debug.Log("NIGHT_TWO_PREVIEW_SKIPPED_NO_GAME_VIEW; logic checks passed, not visual QA");
                    Finish("NIGHT_TWO_WRITE_PASSED"); return;
                }
                ScreenCapture.CaptureScreenshot(preview);step=3;return;
            }
            if(step==1)
            {
                if(morning.Transitioning)return;
                Check(morning.State.stage==MorningStage.Evening && morning.State.odometer==12425 && story.State.clock=="21:00","nap result");
                Check(morning.State.momSuspicion==0 && story.State.messages.Any(x=>x.StartsWith("Mẹ · 12:20:")),"scheduled messages");
                Check(persistence.Flush() && persistence.ContinueSaved() && morning.State.stage==MorningStage.Evening,"evening reload");
                Check(persistence.StartNewGame() && !story.InNightTwo && story.observers.All(x=>x.enabled),"restart did not restore night one");
                Finish("NIGHT_TWO_READ_PASSED");
            }
            if(step==3 && File.Exists(Path.Combine(NightPersistence.DataRoot,"morning-preview.png"))) Finish("NIGHT_TWO_WRITE_PASSED");
        }
        catch(Exception e){Debug.LogException(e);Finish(null);}
    }
    static void Finish(string marker)
    {
        EditorApplication.update-=Tick;SessionState.SetBool("NightTwoMorningRegression",false);
        if(marker!=null)Debug.Log(marker);
        EditorApplication.Exit(marker==null?1:0);
    }
}
