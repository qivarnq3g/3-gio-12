using System;
using System.IO;
using System.Linq;
using BaGio12.Gameplay;
using BaGio12.Story;
using BaGio12.Stealth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class NightOneSmoke
{
    static NightOneDirector story;
    static int step, frame;
    static double next, captureTime;
    static bool record;
    public static string ScenePath => Environment.GetEnvironmentVariable("THREEGIO12_NIGHT_SCENE") is { Length: > 0 } scene ? scene : "Assets/Scenes/Night01/NightOneGraybox.unity";
    static NightOneSmoke()
    { if(SessionState.GetBool("NightOneSmoke",false)) EditorApplication.playModeStateChanged+=Changed; }
    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("NightOneSmoke",true);
        EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;
        EditorApplication.EnterPlaymode();
    }
    public static void Record()
    {Directory.CreateDirectory("/private/tmp/3gio12-night-record");SessionState.SetBool("NightOneRecord",true);Run();}
    static void Changed(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode)return;
        story=UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
        Application.runInBackground=true;step=0;frame=0;record=SessionState.GetBool("NightOneRecord",false);
        next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Tick;
    }
    static void Require(bool value,string message){if(!value)throw new Exception("Night1: "+message);}
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if(record && EditorApplication.timeSinceStartup>=captureTime)
        {ScreenCapture.CaptureScreenshot($"/private/tmp/3gio12-night-record/{frame++:D5}.png");captureTime=EditorApplication.timeSinceStartup+.1;}
        if(EditorApplication.timeSinceStartup<next)return;
        try
        {
            var s=story.State;
            if(step>=1 && step<=6 && (story.Busy||story.Fade>0)){next=EditorApplication.timeSinceStartup+.3;return;}
            switch(step++)
            {
                case 0:
                    story.player.ResumeControl();
                    foreach(var o in story.observers)o.enabled=false;
                    Require(s.clock=="20:56","wrong initial clock");var probeLit=UnityEngine.Object.FindFirstObjectByType<BaGio12.Environment.ProbeLitOverride>();Require(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="NightOneRealistic"||(probeLit!=null&&probeLit.GetComponentsInChildren<Renderer>().All(r=>r.lightmapIndex<0||r.lightmapIndex>=0xFFFE)),"room 7 still lightmapped");
                    Require(!story.player.showTestHud,"test HUD leaked");
                    if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "NightOneRealistic")
                    {
                        var held = story.player.eyes.GetComponentInChildren<HeldPhoneView>(true);
                        Require(held != null && held.view.activeInHierarchy && held.view.transform.Find("Glove left") != null,
                            "original left glove missing during phone carry");
                    }
                    story.player.SetPhone(1);Require(story.player.ActivePhone==0,"phone allowed during prologue");
                    var path=new NavMeshPath();
                    Require(NavMesh.CalculatePath(story.alleyStart.position,story.parkingSpawn.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"alley to parking nav path disconnected");
                    foreach (var observerToCheck in story.observers)
                    {
                        var agent = observerToCheck.GetComponent<NavMeshAgent>();
                        Require(agent == null || (agent.isActiveAndEnabled && agent.isOnNavMesh),
                            "observer navigation unavailable: " + observerToCheck.name);
                    }
                    var observer=story.observers[0];
                    story.player.Teleport(story.alleyStart.position,story.alleyStart.eulerAngles.y); observer.startDelay=0; Physics.SyncTransforms();
                    Require(!story.PrologueDeparted && story.observers.All(x=>!x.CanSeePlayer()),"observer sees player before leaving alley start");
                    typeof(NightOneDirector).GetProperty("PrologueDeparted").GetSetMethod(true).Invoke(story,new object[]{true});
                    var facing=Vector3.ProjectOnPlane(observer.transform.forward,Vector3.up).normalized;
                    story.player.Teleport(observer.transform.position+facing*2.5f+Vector3.up*.05f); Physics.SyncTransforms();
                    Require(observer.CanSeePlayer(),"observer failed clear line of sight");
                    var obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);obstruction.transform.SetPositionAndRotation(observer.transform.position+facing*1.25f+Vector3.up*1.5f,Quaternion.LookRotation(facing));obstruction.transform.localScale=new Vector3(2,3,.3f);Physics.SyncTransforms();
                    Require(!observer.CanSeePlayer(),"observer saw through solid wall");
                    obstruction.GetComponent<Collider>().enabled=false;UnityEngine.Object.Destroy(obstruction);
                    observer.Detect(false);Require(observer.Mode==ObserverMode.Suspicious,"outside parking must become suspicious");
                    observer.Detect(true);Require(observer.Mode==ObserverMode.Chasing && story.alertLights.Any(x=>x.enabled),"chase/shout activation failed");
                    story.ResetPrologue();
                    Catch(story);next=EditorApplication.timeSinceStartup+2;return;
                case 1: Require(s.prologue_beaten==1,"first capture");Catch(story);next=EditorApplication.timeSinceStartup+5.5;return;
                case 2: story.Caught();next=EditorApplication.timeSinceStartup+2;return;
                case 3:
                    Require(s.prologue_beaten==2,"second capture");
                    Require(Mathf.Abs(story.player.RunMultiplier-2f/3)<.01f,"injury sprint multiplier");
                    Catch(story);next=EditorApplication.timeSinceStartup+5.5;return;
                case 4: story.Caught();next=EditorApplication.timeSinceStartup+2;return;
                case 5:
                    Require(story.State.prologue_beaten==0,"third capture must reset");
                    Require(story.State.clock=="20:56","capture changed story clock");
                    story.player.Teleport(story.parkingSpawn.position,story.parkingSpawn.eulerAngles.y);story.player.SetCrouch(true);Require(story.InParking,"parking spawn outside parking zone");
                    story.PlacePhone();Require(story.State.phonePlaced,"phone placement blocked");
                    story.player.Teleport(story.alleyStart.position-story.alleyStart.forward*1.1f,story.alleyStart.eulerAngles.y);story.Act(NightAction.ReturnToStart);
                    next=EditorApplication.timeSinceStartup+4.5;return;
                case 6:
                    if(story.Busy){next=EditorApplication.timeSinceStartup+.5;step--;return;}
                    Require(story.State.stage==NightStage.Parking,"prologue did not transition");
                    if(story.Pushing)
                    {
                        story.Act(NightAction.ParkBike);Require(!story.State.bikeParked,"parked a bike that was still at the alley mouth");
                        Require(!story.player.SprintAllowed && story.player.WalkMultiplier<1,"pushing the bike did not slow the player");
                        story.player.Teleport(story.parkingSpawn.position,story.parkingSpawn.eulerAngles.y);
                        next=EditorApplication.timeSinceStartup+.5;step--;return;
                    }
                    Require(story.State.bikeArrived && story.player.SprintAllowed,"bike arrival did not restore control");
                    story.Act(NightAction.ParkBike);story.Act(NightAction.Phone);
                    Require(story.HasNgan && story.State.messages.Count==6,"pickup/batch A");
                    var nganPhone = BaGio12.Prototype.PhonePrototype.Instance;
                    Require(nganPhone!=null && nganPhone.IsOpen && nganPhone.HasDelivered("A"),"picking up the phone did not open the prototype with batch A");
                    story.player.SetPhone(2);
                    Require(story.player.ActivePhone==2 && !nganPhone.IsOpen,"student phone opened the Ngân prototype");
                    story.player.SetPhone(1);
                    Require(story.player.ActivePhone==1 && nganPhone.IsOpen,"switching back did not open the Ngân prototype");
                    nganPhone.RefusePasscode();
                    Require(story.Subtitle=="Máy người ta, đặt mã lỡ người ta không mở được.","refusal to set lock code missing");
                    Require(story.State.notebook.Count==1,"odometer notebook entry");
                    story.Send("camera:yes","Có, tiệm đầu hẻm.");Require(!story.State.linh_knows_shop_camera,"camera answer gate bypassed");
                    story.player.SetPhone(0);story.Act(NightAction.Camera);
                    story.Send("camera:yes","Có, tiệm đầu hẻm.");Require(story.State.linh_knows_shop_camera,"camera choice missing");
                    story.Act(NightAction.Gate);story.EnterRoom();
                    story.player.Teleport(story.roomSpawn.position,90);Physics.SyncTransforms();
                    next=EditorApplication.timeSinceStartup+1;return;
                case 7:
                    var route=new NavMeshPath();
                    // Door collider becomes a trigger at runtime; navigation is for NPCs in the alley.
                    Require(story.InRoom,"room spawn outside room zone");
                    var door=UnityEngine.Object.FindFirstObjectByType<NightRoomDoor>().transform.position;
                    var outward=Vector3.ProjectOnPlane(door-story.roomSpawn.position,Vector3.up).normalized;
                    Require(NavMesh.SamplePosition(door+outward*.7f+Vector3.down*1,out var corridor,1.2f,NavMesh.AllAreas),"no navmesh outside room door");
                    Require(NavMesh.CalculatePath(story.parkingSpawn.position,corridor.position,NavMesh.AllAreas,route)&&route.status==NavMeshPathStatus.PathComplete,"stairs are disconnected");
                    story.Act(NightAction.Deposit);story.Act(NightAction.Bag);
                    story.player.SetPhone(1);story.Send("why","Vì sao máy ở nhà xe?");
                    Require(story.State.clock=="21:26" && story.State.timeJumped,"six-minute jump missing");
                    Require(story.State.messages.Any(x=>x.Contains(story.Dialogue.batchB)),"batch B missing");Require(BaGio12.Prototype.PhonePrototype.Instance==null||BaGio12.Prototype.PhonePrototype.Instance.HasDelivered("B"),"prototype missing batch B");
                    int count=story.State.messages.Count;story.JumpTime();Require(count==story.State.messages.Count,"time jump duplicated batch");
                    story.player.SetPhone(0);story.ArriveStranger();story.ChooseNumber("blocked");Require(BaGio12.Prototype.PhonePrototype.Instance==null||BaGio12.Prototype.PhonePrototype.Instance.HasDelivered("C"),"prototype missing batch C");
                    story.WaitUntilLate();story.Rest(true);next=EditorApplication.timeSinceStartup+2.5;return;
                case 8:
                    Require(story.State.stage==NightStage.Ended && story.State.batchD,"sleep ending missing");
                    Require(story.State.clock=="06:29","night boundary wrong");
                    story.RestoreCheckpoint();Require(story.State.stage==NightStage.LateNight,"late checkpoint restore failed");
                    story.Rest(false);next=EditorApplication.timeSinceStartup+8.5;return;
                case 9:
                    Require(story.State.alarm && story.State.clock=="03:12","stay-awake alarm missing");
                    Require(!story.State.batchD,"batch D leaked into awake branch");
                    story.StopAlarm();story.CloseModal();story.FinishNight();
                    Require(story.State.ending=="night1_completed" && !story.State.night1_slept,"awake ending failed");
                    story.RestoreCheckpoint();story.End("bystander");Require(story.State.ending=="bystander","police ending failed");
                    story.RestoreCheckpoint();
                    story.State.hasNganPhone=true;story.LeavePhone();Require(story.State.phone_left_count==1 && !story.HasNgan,"first leave failed");
                    story.State.hasNganPhone=true;story.LeavePhone();Require(story.State.phone_left_count==2,"second leave failed");
                    story.FinishNight();Require(story.State.ending=="bystander","second leave should end at dawn");
                    story.RestoreCheckpoint();story.TogglePower();int before=story.State.messages.Count;story.State.numberArrived=false;story.ArriveStranger();
                    Require(story.State.messages.Count==before && story.State.pendingMessages.Count>0,"powered-off phone received visible message");Require(BaGio12.Prototype.PhonePrototype.Instance==null||BaGio12.Prototype.PhonePrototype.Instance.IsPoweredOff,"powered-off prototype state missing");
                    story.TogglePower();Require(story.State.pendingMessages.Count==0 && story.State.messages.Count>before,"power-on did not flush messages");Require(BaGio12.Prototype.PhonePrototype.Instance==null||!BaGio12.Prototype.PhonePrototype.Instance.IsPoweredOff,"power-on prototype state missing");
                    var phone = BaGio12.Prototype.PhonePrototype.Instance;
                    Require(phone != null, "phone prototype unavailable for reset regression");
                    story.ResetPrologue();
                    story.TogglePower();
                    story.State.stage = NightStage.Room;
                    story.JumpTime();
                    Require(story.State.timeJumped && story.State.pendingMessages.Count > 0,
                        "batch B was not queued while the phone was off");
                    Require(phone.IsPoweredOff && !phone.HasDelivered("B"), "batch B appeared while off");
                    story.ResetPrologue();
                    Require(!phone.IsPoweredOff && !phone.HasDelivered("B") && story.State.pendingMessages.Count == 0,
                        "reset carried batch B into a fresh night");
                    Debug.Log("NIGHT_ONE_RUNTIME_VALIDATION_PASSED");Finish(0);return;
            }
            next=EditorApplication.timeSinceStartup+1.5;
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    static void Catch(NightOneDirector story)
    {typeof(NightOneDirector).GetField("immuneUntil",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(story,0f);story.Caught();}
    static void Finish(int code)
    {EditorApplication.update-=Tick;SessionState.SetBool("NightOneSmoke",false);SessionState.SetBool("NightOneRecord",false);EditorApplication.Exit(code);}
}
