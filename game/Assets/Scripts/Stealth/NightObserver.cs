using System.Collections.Generic;
using System.Linq;
using BaGio12.Story;
using BaGio12.Gameplay;
using UnityEngine;
using UnityEngine.AI;

namespace BaGio12.Stealth
{
    public enum ObserverMode { Normal, Suspicious, Chasing, Searching, Inactive }
    public sealed partial class NightObserver : MonoBehaviour
    {
        const float SearchRadius = 10, PredictDistance = 4, DwellSeconds = 1.5f, SweepDegrees = 70, NoticeDistance = 1, ArriveDistance = .25f;
        public NightOneDirector director;
        public string displayName;
        public bool child, flashlight, stationary, startsDormant, irregularLook, once, patrol, staysAfterPrologue;
        public float interval = 20, watchDuration = 5, startDelay;
        public float range = 8, fieldOfView = 90;
        public Vector3 patrolOffset = new Vector3(-1.3f, 0, 0);
        public float chaseSpeed = 4.6f, searchSpeed = 2.4f;
        public Vector3? guardPoint;
        public float Attention { get; private set; }
        public ObserverMode Mode { get; private set; }
        public bool ActiveThreat => Mode == ObserverMode.Suspicious || Mode == ObserverMode.Chasing || Mode == ObserverMode.Searching;
        NavMeshAgent agent;
        ObserverAnimator motion;
        Renderer[] visuals;
        Light torch;
        Vector3 home, meshHome, lastSeen, lastHeading;
        Quaternion homeRotation;
        float elapsed, modeTime, lampTime, nextRandom;
        bool lastVisible, walkingHome;
        float originalInterval, originalDuration, originalDelay, watchUntil, focusUntil;
        Vector3[] searchPlan;
        int searchStep;
        float dwellStart = -1, dwellYaw;
        CharacterController playerBody;
        public bool IsOnSchedule(float sinceDeparture,bool departed,int captures) => !once || captures>0 || (departed && sinceDeparture>=startDelay && sinceDeparture<startDelay+watchDuration);
        // The appearance window starts an encounter; it must not interrupt an active pursuit.
        public bool IsPresent => director != null && (IsOnSchedule(director.PrologueElapsed, director.PrologueDeparted, director.State.prologue_beaten)
            || (ActiveThreat && once && director.PrologueDeparted && director.PrologueElapsed >= startDelay));
        public int SearchPlanLength => searchPlan == null ? 0 : searchPlan.Length;
        public bool WalkingHome => walkingHome;
        bool CanWalk => !stationary && agent != null && agent.isOnNavMesh;
        bool AwayFromHome => !patrol && CanWalk && FlatDistance(transform.position, meshHome) > ArriveDistance;
        CharacterController PlayerBody => playerBody != null ? playerBody : (playerBody = director.player.GetComponent<CharacterController>());
        static float FlatDistance(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
        void RefreshPresentation()
        {
            bool present = (IsPresent && Mode != ObserverMode.Inactive)
                || (staysAfterPrologue && director != null && director.State.stage != NightStage.Prologue && director.State.stage != NightStage.Ended);
            foreach (var visual in visuals) visual.enabled = present;
            if (torch != null) torch.enabled = present && (Mode == ObserverMode.Chasing || Mode == ObserverMode.Searching) && director.State.stage == NightStage.Prologue;
        }
        void Start()
        {
            visuals=GetComponentsInChildren<Renderer>();
            agent = GetComponent<NavMeshAgent>(); home = transform.position; homeRotation = transform.rotation;
            motion = GetComponent<ObserverAnimator>();
            originalInterval=interval; originalDuration=watchDuration; originalDelay=startDelay;
            nextRandom=startDelay+UnityEngine.Random.Range(8f,15f);
            if(startsDormant)Mode=ObserverMode.Inactive;
            if(flashlight)
            {
                var lamp=new GameObject("Flashlight beam");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=Vector3.up*1.4f;
                torch=lamp.AddComponent<Light>();torch.type=LightType.Spot;torch.range=5;torch.spotAngle=24;torch.intensity=3;torch.enabled=false;
            }
            if (agent != null) { agent.speed = searchSpeed; agent.angularSpeed = 360; agent.stoppingDistance = .65f; }
            if (agent != null && agent.isActiveAndEnabled && !agent.isOnNavMesh) { agent.enabled = false; agent.enabled = true; }
            if (agent != null && agent.isActiveAndEnabled && !agent.isOnNavMesh) Debug.LogWarning("Observer off NavMesh: " + name);
            meshHome = agent != null && agent.isOnNavMesh && NavMesh.SamplePosition(home, out var onMesh, 2, NavMesh.AllAreas) ? onMesh.position : home;
        }
        void Update()
        {
            if (director == null) { Stop(); return; }
            float scheduleTime=once && director.State.prologue_beaten==0 ? director.PrologueElapsed : elapsed;
            bool scheduledVisible = IsPresent;
            RefreshPresentation();
            if (director == null || director.player.IsPaused || director.State.stage != NightStage.Prologue || Mode == ObserverMode.Inactive || director.Busy || !director.PrologueDeparted)
            {
                if (director != null && !director.player.IsPaused && director.State.stage == NightStage.Prologue && !director.PrologueDeparted && (ActiveThreat || AwayFromHome)) ReturnHome();
                // A prologue that ends mid-search must not leave a staying observer (cô Liên) frozen where the chase stopped.
                if (director.State.stage != NightStage.Prologue && (ActiveThreat || AwayFromHome)) ReturnHome();
                Stop(); return;
            }
            if (!scheduledVisible)
            {
                if (ActiveThreat || AwayFromHome) ReturnHome();
                Attention = 0; lampTime = 0; Stop(); RefreshPresentation(); return;
            }
            elapsed += Time.deltaTime;
            modeTime += Time.deltaTime;
            if (Mode == ObserverMode.Normal)
            {
                bool returning = AwayFromHome;
                if (walkingHome && !returning) SettleHome();
                walkingHome = returning;
                if (!patrol && !returning && agent != null && agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); }
                scheduleTime=once && director.State.prologue_beaten==0 ? director.PrologueElapsed : elapsed;
                float cycle = Mathf.Repeat(scheduleTime - startDelay, interval);
                bool watching = elapsed >= startDelay && cycle < watchDuration;
                if(once && director.State.prologue_beaten==0)watching=director.PrologueDeparted && scheduleTime>=startDelay && scheduleTime<startDelay+watchDuration;
                if(irregularLook && elapsed>=nextRandom) {watchUntil=elapsed+3;nextRandom=elapsed+UnityEngine.Random.Range(8f,15f);}
                if(irregularLook)watching=elapsed<watchUntil;
                if(patrol)Travel(home+(watching?patrolOffset:Vector3.zero));
                if (returning) { agent.speed = searchSpeed; agent.stoppingDistance = .1f; Travel(meshHome); }
                if ((patrol || returning) && agent != null && agent.velocity.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.LookRotation(new Vector3(agent.velocity.x, 0, agent.velocity.z));
                else transform.rotation = Quaternion.Slerp(transform.rotation, homeRotation * Quaternion.Euler(0,watching ? 0 : 180,0),Time.deltaTime*5);
                if(Time.time<focusUntil)transform.rotation=Quaternion.LookRotation(new Vector3(lastSeen.x-transform.position.x,0,lastSeen.z-transform.position.z));
            }
            bool visible = CanSeePlayer();
            // The flashlight requires an uninterrupted hit, not accumulated glimpses.
            bool lit = visible && flashlight && Mode == ObserverMode.Chasing
                && Vector3.Distance(transform.position, director.player.transform.position) < 5
                && Vector3.Angle(transform.forward, director.player.transform.position - transform.position) < 12;
            lampTime = lit ? lampTime + Time.deltaTime : 0;
            if (lampTime >= 1) director.Caught();
            if (visible)
            {
                lastSeen = director.player.transform.position;
                var body = PlayerBody;
                if (body != null) lastHeading = new Vector3(body.velocity.x, 0, body.velocity.z);
                float factor = director.Conspicuousness(this);
                if (factor > 0) Attention = Mathf.Clamp01(Attention + Time.deltaTime*factor/1.5f);
                else Attention = Mathf.Max(0, Attention-Time.deltaTime/3);
                if (Attention >= 1 && (Mode == ObserverMode.Normal || (Mode == ObserverMode.Suspicious && !lastVisible))) Detect(false);
                if (Mode == ObserverMode.Searching) Change(ObserverMode.Chasing);
            }
            else { Attention = Mathf.Max(0, Attention-Time.deltaTime/3); lampTime = 0; }
            if (Mode == ObserverMode.Suspicious)
            {
                if (visible && modeTime > 1.5f) Change(ObserverMode.Chasing);
                Travel(lastSeen);
                if (modeTime > 15) GiveUp();
            }
            if (Mode == ObserverMode.Chasing)
            {
                if (agent != null) agent.speed = chaseSpeed;
                if (visible) Travel(lastSeen); else Change(ObserverMode.Searching);
                if (Vector3.Distance(transform.position, director.player.transform.position) < 1.2f && HasUnobstructedPathToPlayer()) director.Caught();
            }
            if (Mode == ObserverMode.Searching)
            {
                if (searchPlan == null) BeginSearchPlan();
                if (CanWalk)
                {
                    var target = searchPlan.Length > 0 ? searchPlan[Mathf.Min(searchStep, searchPlan.Length - 1)] : guardPoint ?? lastSeen;
                    if (agent != null) agent.speed = guardPoint.HasValue || searchStep == 0 ? chaseSpeed : searchSpeed;
                    Travel(target);
                    if (!agent.pathPending && agent.remainingDistance < 1)
                    {
                        if (dwellStart < 0) { dwellStart = modeTime; dwellYaw = transform.eulerAngles.y; }
                        transform.rotation = Quaternion.Euler(0, dwellYaw + Mathf.Sin((modeTime - dwellStart) * 2.4f) * SweepDegrees, 0);
                        if (modeTime - dwellStart >= DwellSeconds && searchStep < searchPlan.Length - 1) { searchStep++; dwellStart = -1; }
                    }
                }
                if (FlatDistance(transform.position, director.player.transform.position) < NoticeDistance && HasUnobstructedPathToPlayer())
                {
                    lastSeen = director.player.transform.position;
                    Change(ObserverMode.Chasing);
                }
                else if (modeTime > 20) GiveUp();
            }
            lastVisible = visible;
            RefreshPresentation();
        }
        void Stop() { if (agent != null && agent.isOnNavMesh) agent.isStopped = true; }
        void Travel(Vector3 point)
        {
            if (stationary || agent == null || !agent.isOnNavMesh) return;
            if (NavMesh.SamplePosition(point,out var hit,2,NavMesh.AllAreas)) { agent.isStopped=false; agent.SetDestination(hit.position); }
        }
        void BeginSearchPlan()
        {
            searchStep = 0; dwellStart = -1;
            if (guardPoint.HasValue) { searchPlan = new[] { guardPoint.Value }; return; }
            var plan = new List<Vector3> { lastSeen };
            var heading = lastHeading.sqrMagnitude > .25f ? lastHeading.normalized : Vector3.zero;
            if (heading != Vector3.zero && NavMesh.SamplePosition(lastSeen + heading * PredictDistance, out var ahead, 2, NavMesh.AllAreas))
                plan.Add(ahead.position);
            if (director.hidingPoints != null)
            {
                var spots = director.hidingPoints
                    .Where(h => h != null && FlatDistance(h.position, lastSeen) <= SearchRadius && !ClaimedByOther(h.position))
                    .OrderBy(h => FlatDistance(h.position, lastSeen) - 2 * Vector3.Dot(heading, (h.position - lastSeen).normalized));
                foreach (var spot in spots)
                {
                    if (plan.Count >= 4) break;
                    if (plan.All(p => FlatDistance(p, spot.position) > 1)) plan.Add(spot.position);
                }
            }
            searchPlan = plan.ToArray();
        }
        bool ClaimedByOther(Vector3 point)
        {
            if (director.observers == null) return false;
            foreach (var other in director.observers)
                if (other != null && other != this && other.Mode == ObserverMode.Searching && other.PlansToCheck(point)) return true;
            return false;
        }
        public bool PlansToCheck(Vector3 point)
        {
            if (searchPlan == null) return false;
            for (int i = searchStep; i < searchPlan.Length; i++) if (FlatDistance(searchPlan[i], point) < 1) return true;
            return false;
        }
        bool HasUnobstructedPathToPlayer()
        {
            Vector3 origin = transform.position + Vector3.up * 1.5f;
            Vector3 delta = director.player.eyes.transform.position - origin;
            return !Physics.Raycast(origin, delta.normalized, delta.magnitude, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore);
        }
        public bool CanSeePlayer()
        {
            if (director == null || Mode == ObserverMode.Inactive || director.State.stage != NightStage.Prologue || !director.PrologueDeparted) return false;
            if (!IsPresent || (!once && elapsed < startDelay)) return false;
            var origin = transform.position + Vector3.up*1.5f;
            var destination = director.player.eyes.transform.position;
            Vector3 delta = destination-origin;
            if (delta.magnitude > range || Vector3.Angle(transform.forward,delta) > fieldOfView/2) return false;
            return !Physics.Raycast(origin,delta.normalized,delta.magnitude, PlayerGeometry.WorldMask,QueryTriggerInteraction.Ignore);
        }
        public void Detect(bool placement)
        {
            if (director == null || Mode == ObserverMode.Inactive || director.State.stage != NightStage.Prologue) return;
            if(stationary) {director.Shout(this);Attention=0;return;}
            if (child)
            {
                if (placement || director.InParking) director.Shout(this); else director.Suspect(this, true);
                Change(ObserverMode.Inactive); return;
            }
            lastSeen = director.player.transform.position;
            bool chase = placement || director.InParking || Mode == ObserverMode.Suspicious;
            if (!chase && Mode == ObserverMode.Normal) director.Suspect(this, false);
            Change(chase ? ObserverMode.Chasing : ObserverMode.Suspicious);
        }
        void Change(ObserverMode mode)
        {
            if (Mode == mode) return;
            Mode = mode; modeTime = 0;
            if (mode == ObserverMode.Chasing) director.Shout(this);
            if (mode != ObserverMode.Searching) guardPoint = null;
            if (mode == ObserverMode.Searching) { searchPlan = null; dwellStart = -1; }
            walkingHome = false;
            if (agent != null) { agent.speed = mode == ObserverMode.Chasing ? chaseSpeed : searchSpeed; agent.stoppingDistance = .65f; }
        }
        public bool CanHear => director != null && Mode == ObserverMode.Normal && director.State.stage == NightStage.Prologue && director.PrologueDeparted
            && IsOnSchedule(director.PrologueElapsed, director.PrologueDeparted, director.State.prologue_beaten);
        public void Hear(Vector3 point, bool shout)
        {
            if (!CanHear) return;
            lastSeen = point;
            if (shout) { if (child) Change(ObserverMode.Inactive); else Change(ObserverMode.Suspicious); }
            else {focusUntil=Time.time+2;transform.rotation = Quaternion.LookRotation(new Vector3(point.x-transform.position.x,0,point.z-transform.position.z));}
        }
        public bool CanHearBreathing => director != null && Mode != ObserverMode.Inactive && director.State.stage == NightStage.Prologue
            && IsPresent;
        public void HearBreathing(Vector3 point)
        {
            if (!CanHearBreathing) return;
            // Searching/chasing keeps its state and timeout, but investigates the latest sound position.
            lastSeen = point; focusUntil = Time.time + 2;
            if (Mode == ObserverMode.Searching && !guardPoint.HasValue) { lastHeading = Vector3.zero; searchPlan = null; dwellStart = -1; }
            var direction = new Vector3(point.x - transform.position.x, 0, point.z - transform.position.z);
            if (direction.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(direction);
        }
        public void GuardExit(Vector3 point)
        {
            if (!flashlight || stationary || Mode == ObserverMode.Inactive || !IsPresent) return;
            if (Mode == ObserverMode.Chasing && CanSeePlayer()) return;
            Change(ObserverMode.Searching); guardPoint = point; lastSeen = point; searchPlan = null; dwellStart = -1;
        }
        public void SearchFrom(Vector3 point)
        {
            if (Mode == ObserverMode.Inactive || stationary || child || !IsPresent) return;
            Change(ObserverMode.Searching); lastSeen = point; modeTime = 6; lastHeading = Vector3.zero; searchPlan = null; dwellStart = -1;
        }
        public void Activate() {Mode=ObserverMode.Normal;elapsed=0;startDelay=0;}
        public void LoseTrail() { if (ActiveThreat) GiveUp(); }
        void GiveUp()
        {
            bool staysVisible = director != null && director.State.stage == NightStage.Prologue
                && IsOnSchedule(director.PrologueElapsed, director.PrologueDeparted, director.State.prologue_beaten);
            if (!staysVisible || patrol || !CanWalk) { ReturnHome(); return; }
            Mode = ObserverMode.Normal; modeTime = 0; Attention = 0; guardPoint = null; searchPlan = null; dwellStart = -1;
        }
        void SettleHome()
        {
            if (agent != null && agent.isOnNavMesh) { agent.Warp(home); agent.ResetPath(); agent.stoppingDistance = .65f; }
            transform.rotation = homeRotation;
            walkingHome = false;
            if (motion != null) motion.ResetMotion();
        }
        void ReturnHome()
        {
            Mode = ObserverMode.Normal; modeTime = 0; Attention = 0; guardPoint = null;
            searchPlan = null; dwellStart = -1; walkingHome = false;
            if (agent != null && agent.isOnNavMesh) { agent.Warp(home); agent.ResetPath(); agent.stoppingDistance = .65f; }
            else transform.position = home;
            transform.rotation = homeRotation;
            if (motion != null) motion.ResetMotion();
        }
        public void ResetObserver(bool inactive)
        {
            ReturnHome(); elapsed = 0; lampTime = 0;
            if (inactive) Mode = ObserverMode.Inactive;
            // Later captures keep shorter but readable windows to slip past.
            interval=originalInterval; watchDuration=originalDuration; startDelay=originalDelay;
            if (director != null && director.State.prologue_beaten > 0) { interval=11; watchDuration=6; startDelay=0; }
            if(startsDormant)Mode=ObserverMode.Inactive;
        }
        public bool Shown
        {
            get
            {
                if (visuals == null) return false;
                foreach (var v in visuals) if (v != null && v.enabled) return true;
                return false;
            }
        }
    }
}
