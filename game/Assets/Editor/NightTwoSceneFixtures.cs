using System.Linq;
using BaGio12.Story;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using UnityEngine;

// Logic fixtures exist only in Editor Play Mode; never save them into a scene/build.
public static class NightTwoSceneFixtures
{
    static void Check(bool ok, string message) { if (!ok) throw new System.Exception(message); }

    public static void PressAt(FirstPersonPlayer player, Vector3 aim, string action)
    {
        player.AimAt(aim, 1);
        Physics.SyncTransforms();
        Check(Physics.Raycast(player.eyes.transform.position, player.eyes.transform.forward, out var hit,
            player.reach, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore), "Interaction ray missed " + action);
        var target = hit.collider.GetComponentInParent<MorningInteraction>();
        Check(target != null && target.action == action && target.Prompt != "", action + " blocked by " + hit.collider.name);
        target.HandleInput(player, true, false);
    }

    public static void TakeBikeTrip(NightOneDirector story, Vector3 from, Vector3 to, string departure, string arrival)
    {
        var night = story.Morning;
        var player = story.player;
        var bike = story.ownBike.transform;
        int logs = night.State.odoLog.Count;
        Check(Vector3.Distance(bike.position, from) < .05f && bike.gameObject.activeInHierarchy, "Bike missing at departure");
        player.Teleport(from + Vector3.right * 1.6f);
        var legacy = story.CaptureSave();
        PressAt(player, bike.position + Vector3.up * .7f, "bike");
        Check(night.Transitioning && player.ExternalUI && story.CaptureSave() == null, "Bike fade did not lock input and saves");
        Check(night.State.odoLog.Count == logs + 1 && night.State.odoLog.Last().engineOn && story.State.clock == departure, "Engine start");
        legacy.state = story.State.Copy();
        legacy.checkpointState = legacy.state.Copy();
        legacy.position = Vector3.Lerp(from, to, .5f);

        var start = player.transform.position;
        night.SendMessage("AdvanceBikeFade", .1f);
        Check(player.transform.position == start && bike.position == from, "Moved before blackout");
        night.SendMessage("AdvanceBikeFade", 1f);
        Check(night.Transitioning && player.ExternalUI && story.CaptureSave() == null, "Fade-in unlocked early");
        night.SendMessage("AdvanceBikeFade", 1f);

        void CheckArrival()
        {
            Check(!night.Transitioning && !player.ExternalUI && !(story.InNightThree ? night.Third.riding : night.State.riding), "Still on bike");
            Check(Vector3.Distance(bike.position, to) < .05f && bike.gameObject.activeInHierarchy, "Bike missing at destination");
            Physics.SyncTransforms();
            Check(!NightTwoMorning.DismountBlocked(player.transform.position), "Player stuck after dismount at " + to);
            float beside = Vector3.Distance(player.transform.position, to);
            Check(beside > .6f && beside < 2.5f && !player.IsCrouched, "Player not standing beside parked bike");
            Check(night.State.odoLog.Count == logs + 2 && !night.State.odoLog.Last().engineOn && story.State.clock == arrival, "Engine stop");
        }
        CheckArrival();
        var arrived = story.CaptureSave();
        Check(arrived != null && NightSaveData.Valid(arrived), "Invalid arrival save");
        bike.position = from;
        Check(story.ApplySave(arrived), "Cannot reload at destination");
        CheckArrival();
        string oldJson = JsonUtility.ToJson(legacy).Replace("\"riding\":true", "\"riding\":true,\"routeMetres\":32,\"speed\":4");
        Check(story.ApplySave(JsonUtility.FromJson<NightSaveData>(oldJson)), "Cannot load old mid-trip save");
        CheckArrival();
        var migrated = story.CaptureSave();
        Check(migrated.checkpointId == arrived.checkpointId && migrated.checkpointPosition == arrived.checkpointPosition
            && night.State.odoLog.Last().km == arrived.state.nightTwo.odoLog.Last().km, "Old trip arrival differs from new trip");
    }

    public static void AddMorning()
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (System.Environment.GetEnvironmentVariable("THREEGIO12_REQUIRE_MORNING_MODELS") == "1")
        {
            foreach (string name in new[] { "Night2_BreadCart", "Night2_Shelf", "Night2_ShelfKit", "Night2_ClampLamp" })
            {
                var model = all.FirstOrDefault(t => t.name == name);
                if (model == null || !model.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled))
                    throw new System.Exception("Real morning model required; fixture refused: " + name);
            }
            Debug.Log("NIGHT_TWO_REAL_MODELS_CONFIRMED_NO_FIXTURES");
            return;
        }
        var root = all.FirstOrDefault(t => t.name == "Night2 props");
        if (root == null) root = new GameObject("Night2 props").transform;
        GameObject Model(string name, Vector3 position)
        {
            if (all.Any(t => t.name == name && t.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled))) return null;
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
            obj.transform.SetParent(root); obj.transform.position = position;
            obj.transform.localScale = Vector3.one * .3f;
            Object.Destroy(obj.GetComponent<Collider>());
            return obj;
        }
        Model("Night2_BreadCart", NightTwoMorning.Breakfast + Vector3.up * .5f);
        var shelf = Model("Night2_Shelf", NightTwoMorning.Room + Vector3.right);
        if (shelf != null)
            for (int i = 1; i <= 4; i++)
            {
                var tier = new GameObject("Tier_" + i); tier.transform.SetParent(shelf.transform);
            }
        var shelfSpot = shelf != null ? shelf.transform : all.First(t => t.name == "Night2_Shelf");
        Model("Night2_ShelfKit", shelfSpot.position);
        var lamp = Model("Night2_ClampLamp", NightTwoMorning.Room + new Vector3(1,1,0));
        if (lamp != null)
        {
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); bulb.name = "Night2_ClampLamp_Bulb";
            bulb.transform.SetParent(lamp.transform,false); Object.Destroy(bulb.GetComponent<Collider>());
            bulb.AddComponent<Light>();
        }
        root.gameObject.SetActive(false);
    }
}
