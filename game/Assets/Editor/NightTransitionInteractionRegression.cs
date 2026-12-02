using System;
using System.Collections.Generic;
using System.Linq;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Test the realistic scene's actual collider lifecycle, not fixture interaction volumes.
[InitializeOnLoad]
public static class NightTransitionInteractionRegression
{
    const string Flag = "NightTransitionInteractionReview";
    static double deadline, next;
    static int step;
    static NightOneDirector story;
    static readonly Dictionary<Collider, bool> original = new Dictionary<Collider, bool>();
    static NightTransitionInteractionRegression()
    { if (SessionState.GetBool(Flag, false)) EditorApplication.playModeStateChanged += Changed; }
    public static void Run()
    {
        string root = Environment.GetEnvironmentVariable("THREEGIO12_DATA_ROOT");
        if (string.IsNullOrEmpty(root) || System.IO.Path.GetFullPath(root).StartsWith(Application.persistentDataPath))
            throw new Exception("Use an isolated DATA_ROOT.");
        Environment.SetEnvironmentVariable("THREEGIO12_SKIP_START_MENU", "1");
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        SessionState.SetBool(Flag, true);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        Application.runInBackground = true; step = 0; original.Clear();
        deadline = EditorApplication.timeSinceStartup + 90; next = 0; EditorApplication.update += Tick;
    }
    static NightInteraction[] Interactions() => UnityEngine.Object.FindObjectsByType<NightInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    static int SellerTargets() => UnityEngine.Object.FindObjectsByType<MorningInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(i => i.name == "NPC_N2_BreadSeller");
    static void Check(bool ok, string message) { if (!ok) throw new Exception("TRANSITION INTERACTION: " + message); }
    static void Retired()
    {
        foreach (var i in Interactions())
        {
            Check(i.Prompt == "", "N1 prompt still visible: " + i.name);
            if (i.GetComponent<NightRoomDoor>() == null)
                Check(i.GetComponents<Collider>().All(c => !c.enabled), "N1 volume still blocks rays/body: " + i.name);
        }
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Interaction review timeout");
            if (EditorApplication.timeSinceStartup < next) return;
            story = UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            var persistence = story == null ? null : story.GetComponent<NightPersistence>();
            if (persistence == null || !persistence.Ready) return;
            var night = story.Morning;
            if (step++ == 0)
            {
                Check(persistence.StartNewGame(), "new game"); story.player.ResumeControl();
                foreach (var i in Interactions()) foreach (var c in i.GetComponents<Collider>()) original[c] = c.enabled;
                var move = Interactions().Single(i => i.action == NightAction.MoveBag);
                var oldBounds = move.GetComponent<Collider>().bounds;
                Check(move.GetComponent<Collider>().enabled && oldBounds.size.sqrMagnitude > 0, "missing old bag volume fixture");
                story.State.stage = NightStage.Room; story.State.hasNganPhone = true; story.Act(NightAction.MoveBag);
                Check(story.State.bagDisplaced, "N1 bag not moved");
                Check(Interactions().Single(i => i.action == NightAction.Bed).Prompt != "", "N1 bed prompt missing");
                story.FinishNight(); Check(night.Begin() && night.StopAlarm(), "N2 handoff/alarm"); Retired();
                Physics.SyncTransforms();
                Check(!Physics.OverlapBox(oldBounds.center, oldBounds.extents * .9f).Any(c => c.GetComponent<NightInteraction>()?.action == NightAction.MoveBag), "old bag still overlaps player path");
                var nodes = UnityEngine.Object.FindObjectsByType<MorningInteraction>(FindObjectsSortMode.None);
                var bed = nodes.Single(i => i.action == "bed").GetComponent<BoxCollider>();
                Check(bed.bounds.size.x > .3f && bed.bounds.size.z > .3f, "N2 bed shrank to point anchor");
                // Two breakfast targets: the cart volume and the vendor's own capsule root, never a new collider on her.
                var breakfasts = nodes.Where(i => i.action == "breakfast").ToArray();
                var seller = GameObject.Find("NPC_N2_BreadSeller");
                Check(seller != null && breakfasts.Length == 2 && breakfasts.Count(i => i.gameObject == seller) == 1, "N2 breakfast targets: " + breakfasts.Length);
                Check(seller.GetComponents<Collider>().Length == 1 && seller.GetComponent<CapsuleCollider>() != null, "vendor physics changed");
                var breakfast = breakfasts.Single(i => i.gameObject != seller);
                var bounds = breakfast.GetComponent<Collider>().bounds;
                story.player.Teleport(new Vector3(bounds.center.x, NightTwoMorning.Breakfast.y, bounds.center.z - 1.5f));
                story.player.ResumeControl(); story.player.AimAt(bounds.center, 1); Physics.SyncTransforms();
                Check(Physics.Raycast(story.player.eyes.transform.position, story.player.eyes.transform.forward, out var hit,
                    story.player.reach, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore), "breakfast ray missed");
                var target = hit.collider.GetComponentInParent<WorldInteractable>();
                Check(breakfasts.Contains(target), "breakfast blocked by " + hit.collider.name);
                Debug.Log("NIGHT_TRANSITION breakfast ray hit " + hit.collider.name);
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetPositionAndRotation((story.player.eyes.transform.position + hit.point) / 2, story.player.eyes.transform.rotation);
                wall.transform.localScale = new Vector3(2, 2, .1f); Physics.SyncTransforms();
                Check(Physics.Raycast(story.player.eyes.transform.position, story.player.eyes.transform.forward, out var walled,
                    story.player.reach, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore) && walled.collider.gameObject == wall, "breakfast reachable through wall");
                UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms();
                Check(night.State.stage == MorningStage.Breakfast, "breakfast stage before input: " + night.State.stage);
                target.HandleInput(story.player, true, false);
                Check(night.State.stage == MorningStage.ToStore, "breakfast input did not progress N2");
                Check(breakfasts.All(i => i.Prompt == ""), "breakfast prompt still visible after eating");
                Check(persistence.Flush() && persistence.ContinueSaved(), "N2 reload"); Retired();
                night.State.stage = MorningStage.Ended; night.State.assemblySteps = 4; night.State.lampTested = true;
                Check(night.BeginThree(), "N3 handoff"); night.Third.doorLocked = true; night.SyncWorld(); Retired();
                next = EditorApplication.timeSinceStartup + 1; return;
            }
            if (step == 3)
            {
                // Destroy() lands at frame end, so the N1 retire check runs one tick after the new game.
                Check(SellerTargets() == 0, "vendor breakfast target back in N1");
                Debug.Log("NIGHT_TRANSITION_INTERACTIONS_PASSED"); Finish(0); return;
            }
            Check(SellerTargets() == 0, "vendor breakfast target leaked into N3");
            var door = UnityEngine.Object.FindFirstObjectByType<NightRoomDoor>();
            Check(door.GetComponent<Collider>().enabled && !door.GetComponent<Collider>().isTrigger, "N3 physical door lock disabled");
            Check(persistence.Flush() && persistence.ContinueSaved(), "N3 reload"); Retired();
            Check(persistence.StartNewGame(), "return to N1");
            foreach (var pair in original) Check(pair.Key.enabled == pair.Value, "N1 collider state not restored: " + pair.Key.name);
            story.State.stage = NightStage.Room;
            Check(Interactions().Single(i => i.action == NightAction.Bed).Prompt != "", "N1 prompt not restored");
            next = EditorApplication.timeSinceStartup + 1;
        }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }
    static void Finish(int code)
    { EditorApplication.update -= Tick; SessionState.SetBool(Flag, false); EditorApplication.Exit(code); }
}
