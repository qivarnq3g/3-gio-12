using System.Collections;
using BaGio12.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BaGio12.Story
{
    // Follow-up nights reuse the main realistic scene; progression lives in the save DTO.
    public sealed partial class NightTwoMorning : MonoBehaviour
    {
        public NightOneDirector story;
        public NightTwoMorningState State => story.InNightTwo ? story.State.nightTwo : null;
        public bool Transitioning { get; private set; }
        const string RoomMarker = "CHECKPOINT_N1_Room7", LienMarker = "OBSERVER_Lien_Gate";
        static readonly Vector3 RoomFallback = new Vector3(-3.8f,10.28f,-44), LienFallback = new Vector3(-1.8f,0,-42);
        public static Vector3 Room => ScenePoint(RoomMarker, RoomFallback);
        public static Vector3 Parking => ScenePoint("PARK_N1_PlayerBike", new Vector3(-3.15f,0,-52.15f));
        public static Vector3 Store => ScenePoint("PARK_N2_HomewareShop", new Vector3(-154,.08f,14));
        public static Vector3 BuyPoint => ScenePoint("BUY_N2_ShelfAndLamp", new Vector3(-152.8f,0,18.6f));
        public static Vector3 Lien => ScenePoint(LienMarker, LienFallback);
        public static Vector3 Breakfast => ScenePoint("NPC_N2_BanhMiSeller", new Vector3(-2.3f,0,1.4f));
        public static Vector3 Gate => new Vector3(0,.08f,-41.6f);
        string page = "";
        bool wasActive;
        float fatiguePulse;
        float bikeFade = -1;
        Transform gateRoomPoint, gateLienPoint;

        public bool Begin()
        {
            if (story.InNightTwo || story.Busy || story.State.ending != "night1_completed") return false;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "NightOneRealistic")
            { story.Say("Đêm 2 phải chạy trong cảnh NightOneRealistic."); return false; }
            assetsCheckedAt = -100;
            if (!ValidateSceneAssets()) { story.Say(MissingSceneAssets, 10); return false; }
            story.State.nightTwo = NightTwoMorningState.FromNightOne(story.State);
            story.State.nightTwoStarted = true;
            story.State.stage = NightStage.Room; story.State.ending = "";
            story.State.alarm = false; story.State.phone_powered_off = false;
            story.State.hasNganPhone = true;
            story.Clock.Set("06:30", 1);
            story.player.SetPhone(0); story.CloseModal();
            SyncWorld(); story.player.Teleport(Room, 0); story.player.RestoreView(0, false);
            if (story.State.night1_slept)
                story.State.messages.Add("Mẹ · 03:40: Cháu ở phòng mấy? Cô muốn gửi chút quà cảm ơn.");
            Checkpoint(); RestoreControl(); return true;
        }

        void Start()
        {
            SyncWorld();
            story.player.PhoneChanged += ResetNganHome;
        }

        public void SyncWorld()
        {
            bool active = story.InNightTwo;
            if (active)
            {
                if (story.ownBike != null) story.ownBike.SetActive(true);
                EnsureWorld(); RefreshWorld(); ParkBike();
            }
            if (story.InNightThree) { EnsureThreeWorld(); RefreshThreeWorld(); }
            if (threeWorld != null) threeWorld.SetActive(story.InNightThree);
            if (!story.InNightThree && threeDoor!=null)threeDoor.SetFollowupLocked(false);
            if (world != null) world.SetActive(active);
            if (!active) ResetScenePresentation();
            foreach (var interaction in Object.FindObjectsByType<NightInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                interaction.SetFollowupActive(active || story.InNightThree);
            if (!active && wasActive)
            {
                story.player.eyes.backgroundColor = originalSky;
                if (story.ownBike != null) story.ownBike.transform.SetPositionAndRotation(bikeHome, bikeHomeRotation);
            }
            if (active || wasActive)
                foreach (var observer in story.observers) observer.enabled = !active;
            wasActive = active;
            if (!active) { StopAllCoroutines(); Transitioning = false; bikeFade = -1; page = ""; }
        }

        public void RestoreControl()
        {
            nganHome = true;
            StopAllCoroutines(); Transitioning = false; bikeFade = -1; page = "";
            if (story.InNightThree ? Third.riding : State.riding) ArriveByBike();
            if (story.InNightThree) { RestoreThreeControl(); return; }
            if (State.stage == MorningStage.Alarm) page = "alarm";
            if (State.stage == MorningStage.Vigil && State.vigilSeconds >= NightTwoEvening.VigilLength) page = "alarm2";
            story.player.SetOverlay(page != "" || State.stage == MorningStage.Ended);
        }

        void Update()
        {
            if (bikeFade >= 0)
            {
                if (!story.player.IsPaused) AdvanceBikeFade(Time.deltaTime);
                return;
            }
            if (story.InNightThree) { UpdateThree(); return; }
            if (!story.InNightTwo || story.player.IsPaused || Transitioning || State.stage == MorningStage.Ended) return;
            RefreshWorld();
            var keys = Keyboard.current;
            if (keys != null && !story.player.PauseChangedThisFrame)
            {
                if (keys.escapeKey.wasPressedThisFrame && page != "")
                { if (page == "alarm") StopAlarm(); else if (page == "alarm2") StopNightTwoAlarm(); else ClosePage(); }
                if (keys.nKey.wasPressedThisFrame) OpenPage("notebook");
            }
            if (State.stage == MorningStage.Gate)
            {
                State.gateElapsed = (State.gateElapsed + Time.deltaTime) % 11;
                if (!State.lienSawMorning && LienCanSee(story.player.eyes.transform.position))
                {
                    State.lienSawMorning = true;
                    story.Say("Cô Liên: Căn cước nghen con, phường người ta xuống kiểm đó. Thôi lên đi.", 8);
                }
                // Walking through the gate is the action; no E press required.
                PassGate();
            }
            if (State.stage == MorningStage.Rest)
            {
                State.restSeconds += Time.deltaTime;
                if (State.restSeconds >= 60) Rest();
            }
            EveningUpdate(keys);
            fatiguePulse += Time.deltaTime;
        }

        bool Nearby(Vector3 point, float distance = 3) => Vector3.Distance(story.player.transform.position, point) <= distance;
        public bool StopAlarm()
        {
            if (State.stage != MorningStage.Alarm) return false;
            State.stage = MorningStage.Breakfast; ClosePage();
            story.Say("Bống ơi, dậy đi con, muộn rồi."); Checkpoint(); return true;
        }
        public bool EatBreakfast()
        {
            if (State.stage != MorningStage.Breakfast || !Nearby(Breakfast)) return false;
            State.stage = MorningStage.ToStore; story.Clock.Set("08:10", 1);
            story.Say("Cô bán bánh mì: Mới dọn tới hả cháu?"); Checkpoint(); return true;
        }
        public bool Mount()
        {
            if (Transitioning || story.player.IsPaused || page != "" || story.player.ActivePhone != 0
                || story.ownBike == null || !Nearby(story.ownBike.transform.position, 5)) return false;
            switch (State.stage)
            {
                case MorningStage.ToStore:
                case MorningStage.ReturnHome:
                    break;
                case MorningStage.Evening:
                    State.stage = MorningStage.ToRice;
                    if (!State.sawBikeMoved) { State.sawBikeMoved = true; story.Say("Ủa. ... Chắc cô Liên dọn nhà xe.", 6); }
                    break;
                case MorningStage.RiceShop:
                    if (!State.hasRice) return false;
                    State.stage = MorningStage.RiceReturn;
                    break;
                default: return false;
            }
            State.riding = true;
            StartBikeTrip();
            if (State.stage == MorningStage.ToRice) SetEveningClock("21:30");
            else if (State.stage == MorningStage.RiceReturn) AddMinutes(4);
            LogEngine(true); return true;
        }

        void StartBikeTrip()
        {
            bikeFade = 0; Transitioning = true;
            story.player.SetOverlay(true);
        }

        void AdvanceBikeFade(float dt)
        {
            if (story.InNightThree ? Third.riding : State.riding)
            {
                bikeFade = Mathf.MoveTowards(bikeFade, 1, dt / .4f);
                if (bikeFade == 1) ArriveByBike();
            }
            else
            {
                bikeFade = Mathf.MoveTowards(bikeFade, 0, dt / .5f);
                if (bikeFade == 0)
                {
                    bikeFade = -1; Transitioning = false;
                    story.player.SetOverlay(false);
                }
            }
        }

        void ArriveByBike()
        {
            if (story.InNightThree) ArriveThree();
            else
            {
                State.riding = false;
                bool evening = State.stage == MorningStage.ToRice || State.stage == MorningStage.RiceReturn;
                State.odometer += evening ? .5f : 1.5f;
                switch (State.stage)
                {
                    case MorningStage.ToStore: State.stage = MorningStage.Store; story.Clock.Set("08:30", 1); break;
                    case MorningStage.ReturnHome: State.stage = MorningStage.Gate; story.Clock.Set("09:20", 1); break;
                    case MorningStage.ToRice: State.stage = MorningStage.RiceShop; AddMinutes(6); break;
                    case MorningStage.RiceReturn: State.stage = MorningStage.Home; AddMinutes(5); ArriveHomeEvening(); break;
                }
            }
            LogEngine(false);
            Vector3 parked = ParkBike();
            story.player.SetPhone(0);
            story.player.Teleport(DismountPoint(parked), 270);
            story.player.RestoreView(0, false);
            Checkpoint();
        }
        static Vector3 DismountPoint(Vector3 parked)
        {
            Physics.SyncTransforms();
            foreach (var offset in new[] { Vector3.right * 1.6f, Vector3.left * 1.6f, Vector3.back * 1.6f, Vector3.forward * 1.6f })
            {
                var feet = parked + offset;
                if (!DismountBlocked(feet)) return feet;
            }
            return parked + Vector3.right * 1.6f;
        }

        public static bool DismountBlocked(Vector3 feet) => Physics.CheckCapsule(
            feet + Vector3.up * (PlayerGeometry.Radius + PlayerGeometry.StepOffset),
            feet + Vector3.up * (PlayerGeometry.StandingHeight - PlayerGeometry.Radius),
            PlayerGeometry.Radius, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore);

        void LogEngine(bool on)
        {
            float km = story.InNightThree ? Third.odometer : State.odometer;
            State.odoLog.Add(new OdometerEntry { time = story.State.clock, km = km, engineOn = on });
            story.State.notebook.Add(story.State.clock + " — Đồng hồ xe: " + km.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km");
        }
        public bool BuyFurniture()
        {
            // The shelf kit stands 4.75 m inside from the parking point; accept either spot.
            if (State.stage != MorningStage.Store || !(Nearby(Store, 4) || Nearby(BuyPoint, 3))) return false;
            State.stage = MorningStage.ReturnHome; story.Clock.Set("09:00", 1);
            story.Say("Bạn trả tiền mặt, buộc thùng kệ và đèn kẹp bàn lên xe."); Checkpoint(); return true;
        }
        public bool LienCanSee(Vector3 eye)
        {
            if (State.stage != MorningStage.Gate || State.gateElapsed < 8) return false;
            Vector3 lien = world == null ? Lien : gateLienPoint != null ? gateLienPoint.position : LienFallback;
            Vector3 origin = lien + Vector3.up * 1.5f;
            Vector3 delta = eye - origin;
            if (delta.magnitude > 8 || Vector3.Angle(Vector3.back, delta) > 45) return false;
            return !Physics.Raycast(origin, delta.normalized, delta.magnitude, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore);
        }
        public bool PassGate()
        {
            // Room fallback: a player who walks around the gate point still reaches the assembly step.
            if (State.stage != MorningStage.Gate) return false;
            if (!Nearby(Gate))
            {
                Vector3 room = world == null ? Room : gateRoomPoint != null ? gateRoomPoint.position : RoomFallback;
                if (!Nearby(room, 4)) return false;
            }
            State.lienSawMorning |= LienCanSee(story.player.eyes.transform.position);
            State.stage = MorningStage.Assembly;
            story.Say(State.lienSawMorning ? "Cô Liên: Căn cước nghen con, phường người ta xuống kiểm đó. Thôi lên đi." : "Bạn lách qua lúc cô Liên đang cúi lặt rau.", 8);
            Checkpoint(); return true;
        }
        public bool Assemble(int step)
        {
            if (State.stage != MorningStage.Assembly || step != State.assemblySteps || !Nearby(Room, 4)) return false;
            if (rack == null) { story.Say(MissingSceneAssets, 8); return false; }
            State.assemblySteps++;
            story.Say("Ráp tầng kệ " + State.assemblySteps + "/4.");
            if (State.assemblySteps == 4) State.stage = MorningStage.Lamp;
            Checkpoint(); return true;
        }
        public bool TestLamp()
        {
            if (State.stage != MorningStage.Lamp || !Nearby(Room, 4)) return false;
            if (clampLamp == null) { story.Say(MissingSceneAssets, 8); return false; }
            State.lampTested = true; State.stage = MorningStage.Rest; story.Clock.Set("11:30", 1);
            story.Say("Buồn ngủ quá. Nằm nghỉ một chút."); Checkpoint(); return true;
        }
        bool CanReplyRoom => story.State.night1_slept && !Transitioning && State.stage < MorningStage.Evening
            && State.roomReply == "unanswered" && Minutes < At(1, "20:10");

        public bool ReplyRoom(bool give)
        {
            if (!CanReplyRoom) return false;
            State.roomReply = give ? "given" : "refused";
            if (!give) State.momSuspicion = 1;
            story.State.messages.Add("Bạn · " + story.State.clock + " · Đã gửi: " + NightTwoEvening.QuestionText(give ? "room:given" : "room:refused"));
            // No reply from Mẹ while the student is awake.
            Checkpoint();
            return true;
        }
        public bool Rest()
        {
            if (State.stage != MorningStage.Rest || Transitioning) return false;
            ClosePage(); story.player.SetPhone(0); Transitioning = true; story.player.SetOverlay(true);
            StartCoroutine(RestSequence()); return true;
        }
        IEnumerator RestSequence()
        {
            yield return new WaitForSeconds(2);
            State.stage = MorningStage.Evening; State.odometer += 11; ParkBike();
            story.Clock.Set("21:00", 1);
            DeliverDaytimeBatches();
            story.player.Teleport(Room); story.player.SetOverlay(false); Transitioning = false;
            story.Say("Chín giờ rồi. Ngủ gì mà ngủ dữ vậy.", 5);
            Checkpoint();
        }
        void Checkpoint()
        {
            string id = story.InNightThree ? "n3." + Third.stage.ToString().ToLowerInvariant() : "n2." + State.stage.ToString().ToLowerInvariant();
            story.Checkpoints.Save(id, story.State, story.player.transform.position, story.player.transform.eulerAngles.y);
        }
        void OpenPage(string value)
        {
            if (State.stage == MorningStage.Alarm) return;
            page = value; story.player.SetPhone(0); story.player.SetOverlay(true);
        }
        void ClosePage()
        {
            if (State.stage == MorningStage.Alarm) return;
            page = ""; story.player.SetOverlay(false);
        }
    }
}
