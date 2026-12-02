using System.Linq;
using BaGio12.Gameplay;
using UnityEngine;

namespace BaGio12.Story
{
    public sealed partial class NightTwoMorning
    {
        GameObject world;
        Color originalSky;
        Transform rack, clampLamp, breadCart, milkTea, eveningBikeSpot;
        Transform shelfVolume, lampVolume;
        readonly Transform[] rackTiers = new Transform[4];
        MeshFilter riceCounterMesh;
        Vector3 bikeHome; Quaternion bikeHomeRotation;
        BoxCollider riceCounter;
        Transform bikeVolume, teaVolume; Vector3 bikeVolumeOffset;
        Light deskLamp;
        Transform propsRoot;
        Renderer bulb;
        Transform roomShelfKit;
        MaterialPropertyBlock bulbProperties;
        public string MissingSceneAssets { get; private set; } = "";

        static Transform SceneObject(string name) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name == name);
        static Vector3 ScenePoint(string name, Vector3 fallback) => SceneObject(name) is Transform t ? t.position : fallback;
        static Transform VisibleModel(params string[] names)
        {
            foreach (var name in names)
            {
                var target = SceneObject(name);
                if (target != null && target.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled)) return target;
            }
            return null;
        }
        float assetsCheckedAt = -100;
        public bool ValidateSceneAssets()
        {
            if (Time.unscaledTime - assetsCheckedAt < 1) return MissingSceneAssets == "";
            assetsCheckedAt = Time.unscaledTime;
            propsRoot = SceneObject("Night2 props");
            breadCart = VisibleModel("Night2_BreadCart");
            rack = VisibleModel("Night2_Shelf");
            for (int i = 0; i < rackTiers.Length; i++) rackTiers[i] = rack != null ? rack.Find("Tier_" + (i + 1)) : null;
            clampLamp = VisibleModel("Night2_ClampLamp");
            var missing = new System.Collections.Generic.List<string>();
            if (breadCart == null) missing.Add("xe bánh mì đầu hẻm");
            if (rack == null) missing.Add("kệ nhựa phòng 7");
            if (clampLamp == null) missing.Add("đèn kẹp bàn phòng 7");
            MissingSceneAssets = missing.Count == 0 ? "" : "Đêm 2 đang chờ model: " + string.Join(", ",missing) + ". Xem #22.";
            return missing.Count == 0;
        }
        public string MissingEveningAssets { get; private set; } = "";
        float eveningCheckedAt = -100;
        public bool ValidateEveningAssets()
        {
            if (Time.unscaledTime - eveningCheckedAt < 1) return MissingEveningAssets == "";
            eveningCheckedAt = Time.unscaledTime;
            riceCounterMesh = SceneObject("RiceShop_Counter")?.GetComponent<MeshFilter>();
            milkTea = SceneObject("Night2_MilkTea");
            eveningBikeSpot = SceneObject("PARK_N2_EveningBike");
            var missing = new System.Collections.Generic.List<string>();
            if (riceCounterMesh == null || riceCounterMesh.sharedMesh == null) missing.Add("quầy bán cơm trong quán");
            if (milkTea == null || !milkTea.GetComponentsInChildren<Renderer>(true).Any()) missing.Add("ly trà sữa có giấy dán");
            if (eveningBikeSpot == null) missing.Add("chỗ đậu xe buổi tối trong nhà xe");
            MissingEveningAssets = missing.Count == 0 ? "" : "Buổi tối Đêm 2 đang chờ: " + string.Join(", ",missing) + ". Xem #22.";
            return missing.Count == 0;
        }
        static Bounds ModelBounds(Transform target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            var bounds = new Bounds(target.position, Vector3.zero);
            if (renderers.Length == 0)
            {
                // N1 mattress/charger anchors are collider-only. Preserve their
                // actual extent even after their obsolete interaction is disabled.
                var box = target.GetComponent<BoxCollider>();
                if (box == null) return bounds;
                var t = box.transform;
                var x = t.TransformVector(Vector3.right * box.size.x);
                var y = t.TransformVector(Vector3.up * box.size.y);
                var z = t.TransformVector(Vector3.forward * box.size.z);
                return new Bounds(t.TransformPoint(box.center), new Vector3(
                    Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                    Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                    Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)));
            }
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
        // An invisible interaction volume on an existing model, never replacement geometry.
        Transform Bind(string name, Transform target, string action, int index = 0)
        {
            if (target == null) return null;
            return Bind(name, ModelBounds(target), action, index);
        }
        Transform Bind(string name, Bounds bounds, string action, int index = 0)
        {
            var node = new GameObject(name);
            node.transform.SetParent(world.transform);
            node.transform.position = bounds.center;
            var collider = node.AddComponent<BoxCollider>();
            collider.size = Vector3.Max(bounds.size + Vector3.one * .08f, Vector3.one * .18f);
            var interaction = node.AddComponent<MorningInteraction>();
            interaction.owner = this; interaction.action = action; interaction.index = index;
            return node.transform;
        }
        void EnsureWorld()
        {
            if (world != null) return;
            originalSky = story.player.eyes.backgroundColor;
            world = new GameObject("Night 2 — realistic interactions");
            gateRoomPoint = SceneObject(RoomMarker);
            gateLienPoint = SceneObject(LienMarker);
            ValidateSceneAssets();
            Bind("Ăn bánh mì", breadCart, "breakfast");
            breadSeller = SceneObject("NPC_N2_BreadSeller");
            if (story.ownBike != null)
            {
                var bike = story.ownBike.transform;
                bikeHome = bike.position; bikeHomeRotation = bike.rotation;
                var bounds = ModelBounds(bike);
                foreach (var collider in bike.GetComponentsInChildren<Collider>())
                    if (collider.enabled) bounds.Encapsulate(collider.bounds);
                bikeVolume = Bind("Xe máy của Sinh viên", bounds, "bike");
                bikeVolumeOffset = bikeVolume.position - bikeHome;
            }
            // BUY_N2_ShelfAndLamp is an empty marker: binding it alone gives an unreachable 18 cm box on the floor.
            Bind("Mua kệ và đèn", SceneObject("HomewareShop_ShelfKit_Box") ?? SceneObject("BUY_N2_ShelfAndLamp"), "store");
            roomShelfKit = SceneObject("Night2_ShelfKit");
            Bind("Nằm nghỉ", story.bed, "bed");
            shelfVolume = Bind("Ráp kệ", rack, "shelf", -1);
            lampVolume = Bind("Đèn kẹp bàn", clampLamp, "lamp");
            if (clampLamp != null)
            {
                deskLamp = clampLamp.GetComponentInChildren<Light>(true);
                bulb = clampLamp.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Night2_ClampLamp_Bulb");
            }
            ValidateEveningAssets();
            if (riceCounterMesh != null && riceCounterMesh.sharedMesh != null)
            {
                var counter = riceCounterMesh.sharedMesh.bounds;
                counter.Encapsulate(counter.max + new Vector3(0, .42f, .05f));
                var volume = Bind("Mua cơm ở quầy", counter, "rice");
                var model = riceCounterMesh.transform;
                volume.SetPositionAndRotation(model.TransformPoint(counter.center), model.rotation);
                volume.localScale = model.lossyScale;
                riceCounter = volume.GetComponent<BoxCollider>();
            }
            Bind("Cô Liên", SceneObject("PersonLien"), "lien");
            teaVolume = Bind("Ly trà sữa", milkTea, "tea");
        }
        // The setup root starts inactive: discover assets without making them visible in Night 1.
        void ResetScenePresentation()
        {
            if (propsRoot == null) propsRoot = SceneObject("Night2 props");
            if (propsRoot != null) propsRoot.gameObject.SetActive(false);
            else
                foreach (string name in new[] { "Night2_BreadCart", "Night2_Shelf", "Night2_ClampLamp" })
                { var target = SceneObject(name); if (target != null) target.gameObject.SetActive(false); }
            if (deskLamp != null) deskLamp.enabled = false;
            SellerBreakfast(false);
        }
        // The vendor's own capsule meets the ray before the cart; she sells the same breakfast, only in Night 2.
        Transform breadSeller; MorningInteraction sellerBreakfast;
        void SellerBreakfast(bool on)
        {
            if (on && sellerBreakfast == null && breadSeller != null)
            {
                sellerBreakfast = breadSeller.gameObject.AddComponent<MorningInteraction>();
                sellerBreakfast.owner = this; sellerBreakfast.action = "breakfast";
            }
            else if (!on && sellerBreakfast != null) { Destroy(sellerBreakfast); sellerBreakfast = null; }
        }
        void RefreshWorld()
        {
            if (world == null || State == null) return;
            if (shelfVolume != null) shelfVolume.gameObject.SetActive(State.stage == MorningStage.Assembly);
            if (lampVolume != null) lampVolume.gameObject.SetActive(State.stage == MorningStage.Lamp);
            if (propsRoot != null) propsRoot.gameObject.SetActive(true);
            if (breadCart != null) breadCart.gameObject.SetActive(true);
            SellerBreakfast(!story.InNightThree);
            if (rack != null)
            {
                rack.gameObject.SetActive(State.assemblySteps > 0);
                for (int i = 0; i < rackTiers.Length; i++)
                { var tier = rackTiers[i]; if (tier != null) tier.gameObject.SetActive(i < State.assemblySteps); }
            }
            if (roomShelfKit != null)
                roomShelfKit.gameObject.SetActive(State.stage == MorningStage.Assembly && State.assemblySteps == 0);
            if (clampLamp != null) clampLamp.gameObject.SetActive(State.assemblySteps == 4);
            bool lit = State.lampTested && State.stage < MorningStage.Evening;
            if (deskLamp != null) deskLamp.enabled = lit;
            // The scene parents the light to the bulb, but the bulb mesh pivot is the lamp base.
            if (lit && deskLamp != null && bulb != null) deskLamp.transform.position = bulb.bounds.center;
            if (bulb != null)
            {
                if (bulbProperties == null) bulbProperties = new MaterialPropertyBlock();
                bulb.GetPropertyBlock(bulbProperties);
                bulbProperties.SetColor("_EmissionColor", lit ? new Color(1f,.82f,.55f) * 2.5f : Color.black);
                bulb.SetPropertyBlock(bulbProperties);
            }
            bool evening = State.stage >= MorningStage.Evening;
            ShowTea(evening && State.teaArrived && !State.teaTaken && !State.teaCallPending);
        }
        Vector3 ParkBike()
        {
            Vector3 point = bikeHome;
            Quaternion rotation = bikeHomeRotation;
            if (story.InNightThree)
            {
                if (Third.stage == NightThreeStage.GasStation || Third.stage == NightThreeStage.GasReturn) point = ThreeGas;
            }
            else if (State.stage == MorningStage.Store || State.stage == MorningStage.ReturnHome) point = Store;
            else if (State.stage == MorningStage.RiceShop || State.stage == MorningStage.RiceReturn) point = RiceShop;
            else if (State.stage >= MorningStage.Evening && eveningBikeSpot != null)
            {
                point = eveningBikeSpot.position;
                rotation = eveningBikeSpot.rotation;
            }
            if (story.ownBike != null) story.ownBike.transform.SetPositionAndRotation(point, rotation);
            if (bikeVolume != null)
            {
                var turn = rotation * Quaternion.Inverse(bikeHomeRotation);
                bikeVolume.SetPositionAndRotation(point + turn * bikeVolumeOffset, turn);
            }
            return point;
        }
        void ShowTea(bool visible)
        {
            if (milkTea != null) milkTea.gameObject.SetActive(visible);
            if (teaVolume != null) teaVolume.gameObject.SetActive(visible);
        }

        public string PromptFor(string action, int index)
        {
            if (story.InNightThree) return ThreePrompt(action);
            if (action == "bike")
            {
                switch (State.stage)
                {
                    case MorningStage.ToStore: return "Bạn lên xe đến cửa hàng gia dụng.";
                    case MorningStage.Evening: return "Bạn lên xe đến quán cơm.";
                    case MorningStage.ReturnHome: return "Bạn lên xe chở đồ về nhà trọ.";
                    case MorningStage.RiceShop: return State.hasRice ? "Bạn lên xe về nhà trọ." : "";
                    default: return "";
                }
            }
            if (action == "rice") return State.stage == MorningStage.RiceShop && !State.hasRice ? "Bạn mua cơm tại quầy." : "";
            if (action == "lien") return AtHome ? "Hỏi cô Liên có ai gửi gì không" : "";
            if (State.stage >= MorningStage.Evening)
                switch(action)
                {
                    case "tea": return "Lấy ly trà sữa";
                    case "bed": return "Đi ngủ hay thức canh";
                }
            switch(action)
            {
                case "breakfast": return State.stage == MorningStage.Breakfast ? "Ăn bánh mì" : "";
                case "store": return State.stage == MorningStage.Store ? "Bạn mua kệ và đèn kẹp bàn tại cửa hàng." : "";
                case "shelf": return State.stage == MorningStage.Assembly && (index < 0 || index == State.assemblySteps)
                    ? "Ráp tầng kệ " + (State.assemblySteps + 1) : "";
                case "lamp": return State.stage == MorningStage.Lamp ? "Kẹp đèn và bật thử" : "";
                default: return "Nằm nghỉ một chút";
            }
        }
        public void Interact(string action, int index)
        {
            if (story.InNightThree) { InteractThree(action); return; }
            if (Transitioning || story.player.IsPaused) return;
            bool ok;
            switch(action)
            {
                case "breakfast": ok = EatBreakfast(); break;
                case "bike": ok = Mount(); break;
                case "store": ok = BuyFurniture(); break;
                case "shelf": ok = Assemble(index<0 ? State.assemblySteps : index); break;
                case "lamp": ok = TestLamp(); break;
                case "rice": ok = BuyRice(); break;
                case "lien": ok = AskLien(); break;
                case "tea": ok = TakeTea(); break;
                default: ok = State.stage >= MorningStage.Evening ? OpenBed() : Vector3.Distance(story.player.transform.position, Room) < 4 && Rest(); break;
            }
            if (!ok && !(action == "bed" && State.stage >= MorningStage.Evening && !State.hasRice)) story.Say(Objective);
            RefreshWorld();
        }
        void OnDestroy()
        {
            if (story != null && story.player != null) story.player.PhoneChanged -= ResetNganHome;
            ReleaseThreeCamera();
            if (world != null) Destroy(world);
        }
    }
}
