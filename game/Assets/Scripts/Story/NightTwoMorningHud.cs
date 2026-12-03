using System;
using System.Collections.Generic;
using BaGio12.Gameplay;
using UnityEngine;

namespace BaGio12.Story
{
    public sealed partial class NightTwoMorning
    {
        const int textStyle = 20, titleStyle = 28;
        static readonly string[] BothPhoneKeys = { "E", "Tương tác", "1", "Máy Ngân", "2", "Máy của bạn", "N", "Sổ tay", "Esc", "Tạm dừng" };
        static readonly string[] OwnPhoneKeys = { "E", "Tương tác", "2", "Máy của bạn", "N", "Sổ tay", "Esc", "Tạm dừng" };
        static Rect HudRect(Rect r) => new Rect(HudKit.Margin + r.x * (HudKit.Width - 2 * HudKit.Margin) / 1280f, r.y * 1.5f, r.width * (HudKit.Width - 2 * HudKit.Margin) / 1280f, r.height * 1.5f);
        static void Label(Rect r, string text, int size) => HudKit.Label(HudRect(r), text, size * 1.5f, HudKit.Paper);
        static bool Button(Rect r, string text) => HudKit.Action(HudRect(r).x, HudRect(r).y, "·", text);
        Vector2 scroll;
        readonly HudChoices screenChoices = new HudChoices();
        readonly HudSwap objectiveSwap = new HudSwap();
        string headingClock, headingDay, clockHeading;
        (string meta, string body, float height)[] messageRows = Array.Empty<(string, string, float)>();
        string shownScreen = "";
        float screenAt = -10;
        int shownMessageCount = -1;
        bool hintDismissed;
        static float Now => Time.unscaledTime;
        internal bool ShowPhoneAlarm => page == "alarm2" && !Transitioning && bikeFade < 0;

        public string Objective
        {
            get
            {
                if (State.stage >= MorningStage.Evening) return EveningObjective;
                switch(State.stage)
                {
                    case MorningStage.Alarm: return "Tắt báo thức 06:30.";
                    case MorningStage.Breakfast: return "Ăn bánh mì đầu hẻm. Máy của bạn (2) có ứng dụng Sức khỏe.";
                    case MorningStage.ToStore: return "Bạn xuống nhà xe và lên xe máy để đến cửa hàng gia dụng.";
                    case MorningStage.Store: return "Bạn vào cửa hàng gia dụng để mua kệ nhựa bốn tầng và đèn kẹp bàn.";
                    case MorningStage.ReturnHome: return "Bạn lên xe trước cửa hàng để chở kệ và đèn về nhà trọ.";
                    case MorningStage.Gate: return "Lách qua cô Liên khi cô cúi lặt rau, vào phòng ráp kệ.";
                    case MorningStage.Assembly: return "Tới thùng kệ cạnh cửa sổ trong phòng 7, tương tác bốn lần để ráp từng tầng.";
                    case MorningStage.Lamp: return clampLamp == null ? MissingSceneAssets : "Kẹp đèn bàn và bật thử một lần.";
                    case MorningStage.Rest: return "11:30. Nằm nghỉ một chút trên nệm.";
                    default: return "21:00. Hết lát cắt buổi sáng.";
                }
            }
        }

        static void Background(Rect rect, Color color)
        { HudKit.Fill(new Rect(rect.x * HudKit.Width / 1280f, rect.y * 1.5f, rect.width * HudKit.Width / 1280f, rect.height * 1.5f), color); }
        bool Choice(int row, string label) => Button(new Rect(80, 260 + row * 58, 1080, 48), label);

        string ScreenId()
        {
            if (State.stage == MorningStage.Ended) return "ended";
            if (page != "") return "page:" + page;
            if (story.player.ActivePhone != 0) return "phone" + story.player.ActivePhone + (story.player.ActivePhone == 1 ? ":" + (nganHome && State.stage >= MorningStage.Evening ? "home" : NganTab) : "");
            return "";
        }

        void TrackScreen(string id)
        {
            if (id == shownScreen) return;
            bool wasOverlay = shownScreen != "", isOverlay = id != "";
            if (isOverlay && !wasOverlay) HudKit.Play(MenuSounds.Open, .8f);
            else if (!isOverlay && wasOverlay) HudKit.Play(MenuSounds.Close, .8f);
            shownScreen = id; screenAt = Now;
            scroll = Vector2.zero;
            phoneActionScroll = Vector2.zero;
            screenChoices.Reset(id == "ended" ? 1.1f : .1f);
            if ((id == "phone1:messages" || (id.StartsWith("phone1") && State.stage < MorningStage.Evening)) && (CanReplyRoom || CanSend("room:given"))) screenChoices.selected = -1;
            shownMessageCount = -1;
        }

        static int Pick(HudChoices list, float x, float y, List<(string label, Action run, bool enabled)> items, float size = 30, float row = 66, float width = 900, bool explicitChoice = false) =>
            HudKit.Pick(list, x, y, items, size, row, width, explicitChoice);

        public void Draw()
        {
            if (!hintDismissed) { hintDismissed = true; var hint = story.player.GetComponent<ControlsHint>(); if (hint != null) hint.Dismiss(); }
            if (bikeFade >= 0)
            {
                HudKit.Fill(new Rect(0, 0, HudKit.Width, HudKit.Height), new Color(0, 0, 0, bikeFade));
                return;
            }
            if (story.InNightThree) { DrawThree(); return; }
            if (Transitioning) { HudKit.Fill(new Rect(0, 0, HudKit.Width, HudKit.Height), Color.black); return; }
            string id = ScreenId();
            TrackScreen(id);
            if (id == "ended") { DrawEnded(); return; }
            if (id == "") { DrawPlay(); return; }
            float age = Now - screenAt, rise = HudKit.Reveal(age, .04f, .26f);
            bool phone = page == "" || ShowPhoneAlarm;
            ScreenBackdrop(HudKit.Reveal(age, 0, .2f), phone);
            bool projected = phone && HeldPhoneView.Available;
            if (projected && !HeldPhoneView.Ready) return;
            HudKit.Push(rise, 0, projected ? 0 : 14 * (1 - rise));
            if (page != "") DrawPage();
            else if (story.player.ActivePhone == 1 && State.stage >= MorningStage.Evening) DrawNganEvening();
            else if (story.player.ActivePhone == 1) DrawNganMorning();
            else DrawOwnPhone();
            HudKit.Pop();
            if (story.Subtitle != "") HudKit.Subtitle(story.Subtitle);
        }

        void DrawPlay()
        {
            bool blink = !story.State.night1_slept && fatiguePulse < 24 && fatiguePulse % 12 > 11.4f;
            blink |= State.stage == MorningStage.Rest && State.restSeconds > 20 && State.restSeconds % 8 > 7.3f;
            blink |= State.stage == MorningStage.Vigil && State.vigilSeconds % 5 > 4.1f;
            DrawPlayHud("Đêm 2   ·   Thứ Tư, 25/11", Objective, blink);
        }

        void DrawPlayHud(string day, string objective, bool blink)
        {
            bool fresh = objectiveSwap.SetGlued(objective);
            if (fresh && !string.IsNullOrEmpty(objective)) HudKit.Play(MenuSounds.Note, .7f);
            HudKit.ShadeLeft(new Rect(0, 0, 980, 230), .7f);
            if (headingClock != story.State.clock || headingDay != day)
            {
                headingClock = story.State.clock; headingDay = day;
                clockHeading = headingClock + "   ·   " + day;
            }
            HudKit.Label(new Rect(64, 48, 800, 30), clockHeading, 21, HudKit.Fade(HudKit.Warm, .85f), true);
            float age = objectiveSwap.Age, shown = HudKit.Reveal(age, .13f, .32f), flash = 1 - Mathf.Clamp01(age / .9f);
            float height = Mathf.Max(34, HudKit.TextHeight(objectiveSwap.Current, 28, 780));
            HudKit.Fill(new Rect(40, 90, 3, height - 4), HudKit.Fade(HudKit.Warm, .3f + .6f * flash));
            HudKit.Push(shown, -14 * (1 - shown));
            HudKit.Label(new Rect(64, 84, 780, 120), objectiveSwap.Current, 28, HudKit.Paper);
            HudKit.Pop();
            HudKit.Footer(true, story.State.hasNganPhone ? BothPhoneKeys : OwnPhoneKeys);
            if (Event.current.type == EventType.Repaint && Physics.Raycast(story.player.eyes.transform.position, story.player.eyes.transform.forward, out var hit, story.player.reach, PlayerGeometry.WorldMask, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<MorningInteraction>();
                if (target != null) HudKit.Prompt("E", target.Prompt);
            }
            if (story.Subtitle != "") HudKit.Subtitle(story.Subtitle);
            if (blink) HudKit.Fill(new Rect(0, 0, HudKit.Width, HudKit.Height), Color.black);
        }

        void CloseAction(string label)
        {
            float x = page == "" && HeldPhoneView.Ready ? PhoneChoiceX : HudKit.Width - HudKit.Margin - 170;
            if (HudKit.Action(x, 110, "Esc", label))
            {
                if (page == "") story.player.SetPhone(0);
                else if (story.InNightThree) CloseThreePage();
                else ClosePage();
            }
        }

        void DrawPage()
        {
            float left = HudKit.Margin;
            float pulse = .72f + .28f * Mathf.Sin(Now * 5.5f);
            switch (page)
            {
                case "alarm":
                    HudKit.Heading(left, 70, "06:30", "Báo thức");
                    HudKit.Label(new Rect(left, 220, 1400, 60), "Bống ơi, dậy đi con, muộn rồi.", 40, HudKit.Fade(HudKit.Alarm, pulse), true);
                    HudKit.Label(new Rect(left, 290, 1400, 40), "Bay sang Nhật: còn 8 ngày.", 26, HudKit.Fade(HudKit.Paper, .75f));
                    Pick(screenChoices, left, 380, new List<(string, Action, bool)> { ("Tắt báo thức", () => StopAlarm(), true) });
                    HudKit.Footer("W S", "Chọn", "Enter", "Xác nhận");
                    return;
                case "alarm2":
                    if (HeldPhoneView.Ready)
                    {
                        PhoneLayout(out float phoneLeft, out float width, out float choiceX, out float choiceWidth);
                        HudKit.Heading(phoneLeft, PhoneHeaderTop, "03:12", "Báo thức máy Ngân reo", width);
                        HudKit.Label(new Rect(phoneLeft, PhoneHeaderTop + 168, width, 150), "DẬY. KIỂM TRA CỬA. ĐỪNG NGỦ LẠI.", 34, HudKit.Fade(HudKit.Alarm, pulse), true);
                        Pick(screenChoices, choiceX, 320, new List<(string, Action, bool)> { ("Tắt báo thức", () => StopNightTwoAlarm(), true) }, 30, 66, choiceWidth);
                    }
                    else
                    {
                        HudKit.Heading(left, 70, "03:12", "Báo thức máy Ngân reo");
                        HudKit.Label(new Rect(left, 220, 1400, 60), "DẬY. KIỂM TRA CỬA. ĐỪNG NGỦ LẠI.", 40, HudKit.Fade(HudKit.Alarm, pulse), true);
                        Pick(screenChoices, left, 320, new List<(string, Action, bool)> { ("Tắt báo thức", () => StopNightTwoAlarm(), true) });
                    }
                    HudKit.Footer("W S", "Chọn", "Enter", "Xác nhận");
                    return;
                case "notebook":
                    DrawNotebook(left);
                    return;
                default:
                    DrawEveningPage(left);
                    return;
            }
        }

        void DrawNotebook(float left)
        {
            CloseAction("Đóng");
            HudKit.Heading(left, 70, story.State.clock, "Sổ tay");
            var notes = story.State.notebook;
            var readings = OdometerReadings();
            bool compare = readings.Count >= 2;
            float panelWidth = 600, width = compare ? Mathf.Min(1000, HudKit.Width - 2 * left - panelWidth - 40) : Mathf.Min(1200, HudKit.Width - 2 * left), total = 0;
            foreach (var note in notes) total += HudKit.TextHeight(note, 26, width - 20) + 22;
            var area = new Rect(left, 214, width, HudKit.Height - 214 - 180);
            scroll = HudKit.BeginScroll(area, scroll, width - 20, total);
            float y = 0;
            if (notes.Count == 0) HudKit.Label(new Rect(0, 0, width, 40), "Chưa ghi gì.", 26, HudKit.Fade(HudKit.Paper, .45f));
            for (int i = 0; i < notes.Count; i++)
            {
                float h = HudKit.TextHeight(notes[i], 26, width - 20);
                float shown = HudKit.Reveal(screenChoices.Age, .04f * i - .1f, .28f);
                HudKit.Push(shown, 0, 8 * (1 - shown));
                HudKit.Label(new Rect(0, y, width - 20, h + 4), notes[i], 26, HudKit.Fade(HudKit.Paper, .9f));
                HudKit.Pop();
                y += h + 22;
            }
            HudKit.EndScroll();
            if (compare) DrawOdometerCompare(readings, left + width + 40, panelWidth);
            if (compare) HudKit.Footer("W S", "Chọn", "Enter", "Đánh dấu để so", "N", "Đóng sổ tay", "Esc", "Đóng");
            else HudKit.Footer("N", "Đóng sổ tay", "Esc", "Đóng");
        }

        struct OdometerReading { public string label; public float km; public bool engineOn; }
        readonly HudChoices odometerChoices = new HudChoices();
        int odometerMarked = -1;
        string odometerThought = "";

        List<OdometerReading> OdometerReadings()
        {
            var list = new List<OdometerReading>();
            if (story.State.notebook.Exists(n => n.Contains("Đồng hồ xe") && n.Contains("lúc 21:00")))
                list.Add(new OdometerReading { label = "24/11, 21:00, tắt máy", km = story.State.odo_2100, engineOn = false });
            int day = 25;
            string last = null;
            foreach (var e in State.odoLog)
            {
                if (last != null && string.CompareOrdinal(e.time, last) < 0) day++;
                last = e.time;
                list.Add(new OdometerReading { label = day + "/11, " + e.time + (e.engineOn ? ", bật máy" : ", tắt máy"), km = e.km, engineOn = e.engineOn });
            }
            if (list.Count > 10) list.RemoveRange(0, list.Count - 10);
            return list;
        }

        static string Km(float km) => km.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        void DrawOdometerCompare(List<OdometerReading> readings, float x, float width)
        {
            HudKit.Label(new Rect(x, 214, width, 70), "Bạn có thể chọn hai lần ghi đồng hồ xe để so với nhau.", 24, HudKit.Fade(HudKit.Paper, .7f));
            var labels = new List<string>();
            for (int i = 0; i < readings.Count; i++)
                labels.Add(readings[i].label + ": " + Km(readings[i].km) + " km" + (i == odometerMarked ? " (đã chọn)" : ""));
            float top = 290, row = 44;
            int picked = HudKit.Choices(odometerChoices, x, top, labels, null, 22, row, width);
            if (picked >= 0)
            {
                if (odometerMarked < 0 || odometerMarked == picked) { odometerMarked = odometerMarked == picked ? -1 : picked; odometerThought = ""; }
                else { odometerThought = CompareOdometer(readings, odometerMarked, picked); odometerMarked = -1; }
            }
            if (odometerThought != "")
            {
                float ty = top + readings.Count * row + 16;
                HudKit.Label(new Rect(x, ty, width, HudKit.TextHeight(odometerThought, 26, width) + 8), odometerThought, 26, HudKit.Warm);
            }
        }

        string CompareOdometer(List<OdometerReading> readings, int first, int second)
        {
            int i = Mathf.Min(first, second), j = Mathf.Max(first, second);
            var a = readings[i];
            var b = readings[j];
            float gain = b.km - a.km;
            if (j != i + 1) return "Giữa hai lần này còn mấy lần ghi khác. Mình nên so hai lần ghi liền nhau.";
            if (a.engineOn && !b.engineOn) return "Lúc đó mình đang chạy xe, đồng hồ tăng " + Km(gain) + " km là phải.";
            if (gain < .5f) return "Hai số gần như bằng nhau. Xe nằm yên trong nhà xe.";
            string fact = "Xe dựng trong nhà xe từ " + a.label.Replace(", tắt máy", "") + " tới " + b.label.Replace(", bật máy", "") + " mà đồng hồ tăng thêm " + Km(gain) + " km.";
            story.State.Note(fact);
            return "Mình tắt máy rồi dựng xe đó, tới lúc bật lại thì đồng hồ đã chạy thêm " + Km(gain) + " km. Mình đâu có chạy. Ai lấy xe mình đi?";
        }

        public static Rect PhoneScreen => HeldPhoneView.Ready
            ? HeldPhoneView.HudScreen
            : new Rect(Mathf.Max(HudKit.Margin, HudKit.Width * .5f - 470), 50, 470, 890);
        const float Bezel = 18;
        static float PhonePad => HeldPhoneView.Ready ? Mathf.Min(28, PhoneScreen.width * .07f) : 28;
        static float PhoneHeaderTop => PhoneScreen.y + 20;
        static float PhoneChoiceX => PhoneScreen.xMax + (HeldPhoneView.Ready ? Mathf.Min(56, HudKit.Width * .04f) : Bezel + 80);

        void ScreenBackdrop(float shown, bool phone)
        {
            if (!phone) { HudKit.Backdrop(.97f * shown); return; }
            if (HeldPhoneView.Available) { HudKit.Backdrop(.1f * shown); return; }
            HudKit.Backdrop(.62f * shown);
            var s = PhoneScreen;
            var body = new Rect(s.x - Bezel, s.y - Bezel, s.width + 2 * Bezel, s.height + 2 * Bezel);
            HudKit.Round(body, new Color(.012f, .012f, .014f, shown), 64);
            HudKit.Round(body, HudKit.Fade(HudKit.Paper, .22f * shown), 64, 2);
            HudKit.Round(s, new Color(.055f, .052f, .05f, shown), 48);
            HudKit.Round(new Rect(s.center.x - 36, s.y - 11, 72, 5), HudKit.Fade(HudKit.Paper, .18f * shown), 2.5f);
            HudKit.Round(new Rect(s.center.x - 70, s.yMax - 18, 140, 5), HudKit.Fade(HudKit.Paper, .45f * shown), 2.5f);
        }

        internal static void PhoneLayout(out float left, out float listWidth, out float choiceX, out float choiceWidth)
        {
            var screen = PhoneScreen;
            float pad = PhonePad;
            left = screen.x + pad; listWidth = screen.width - 2 * pad;
            choiceX = PhoneChoiceX;
            float right = HeldPhoneView.Ready ? Mathf.Min(80, HudKit.Width * .05f) : HudKit.Margin;
            choiceWidth = Mathf.Min(900, HudKit.Width - right - choiceX);
        }

        void DrawOwnPhone()
        {
            if (DrawNganHome(MorningOwnApps, MorningOwnLabels, "health", OpenFollowupApp)) return;
            PhoneLayout(out float left, out float listWidth, out _, out _);
            HudKit.Heading(left, PhoneHeaderTop, story.State.clock, "Máy của bạn", listWidth);
            CloseAction("Cất máy");
            const string health = "Sức khỏe   ·   Bước chân theo từng quãng hai phút, ngày 25/11";
            float healthTop = PhoneHeaderTop + 144;
            float healthHeight = HudKit.TextHeight(health, 20, listWidth), listTop = healthTop + healthHeight + 16;
            HudKit.Label(new Rect(left, healthTop, listWidth, healthHeight + 4), health, 20, HudKit.Fade(HudKit.Warm, .7f));
            string steps = story.State.night1_slept
                ? "02:40   38 bước\n02:42   42\n02:44   33\n02:46   37\n02:48   28\n02:50   35\n02:52 đến 03:04   0 đến 2 bước mỗi quãng\n03:06   41\n03:08   39\n03:10   33\n03:12   32\n03:14   27\n03:16 đến 03:28   0 đến 2 bước mỗi quãng\n03:30   32\n03:32   34\n03:34   25"
                : "02:40   3 bước\n02:46   5\n02:52   2\n03:06   4\n03:14   3\n03:24   5\n03:32   2";
            float total = HudKit.TextHeight(steps, 25, listWidth - 20);
            scroll = HudKit.BeginScroll(new Rect(left, listTop, listWidth, PhoneScreen.yMax - listTop - 30), scroll, listWidth - 20, total);
            HudKit.Label(new Rect(0, 0, listWidth - 20, total + 4), steps, 25, HudKit.Fade(HudKit.Paper, .9f));
            HudKit.EndScroll();
            if (story.State.hasNganPhone) HudKit.Footer("1", "Máy Ngân", "Esc", "Cất máy");
            else HudKit.Footer("Esc", "Cất máy");
        }

        // Ngân's Messages app (Night 2 morning, Night 2 evening, Night 3) is drawn by
        // PhonePrototype with Night 1's Tíc layout: a conversation list, then one chat.
        public bool MorningChatVisible => page == "" && !Transitioning && story.player.ActivePhone == 1 && !nganHome &&
            (story.InNightThree ? threeTab == "messages"
                : story.InNightTwo && State.stage != MorningStage.Ended && (State.stage < MorningStage.Evening || NganTab == "messages"));
        bool InMorning => story.InNightTwo && !story.InNightThree && State.stage < MorningStage.Evening;
        public bool CanReplyMorningChat => InMorning && CanReplyRoom && morningSender == "Mẹ";
        public int MorningReplySelection => screenChoices.selected;
        bool ProtoMessages => BaGio12.Prototype.PhonePrototype.Instance != null && MorningChatVisible;

        string morningSender; // null = conversation list
        int morningListSelection, morningListFrame = -1;
        public string MorningSender => morningSender;
        public int MorningListSelection => morningListSelection;
        public void OpenMorningSender(string who) { morningSender = who; screenChoices.selected = -1; scroll = Vector2.zero; }
        public void CloseMorningSender() { morningSender = null; }

        // One log holds every message. Formats: "Mẹ · 21:26: text", "Bạn · 06:30 · Đã gửi: text",
        // "Bạn: text" (advice to cô Hòa), "Bạn → cô Hòa · [Ảnh]", "0918 xxx 418 · 21:05 · Tin thoại 0:19",
        // "Cô Hòa → máy Ngân · 23:47 · Tin thoại 0:38".
        public static void ParseMessage(string line, out string thread, out string time, out string body, out bool mine)
        {
            int split = line.IndexOf(": ");
            string meta;
            if (split >= 0) { meta = line.Substring(0, split); body = line.Substring(split + 2); }
            else { int dot = line.LastIndexOf(" · "); meta = dot >= 0 ? line.Substring(0, dot) : line; body = dot >= 0 ? line.Substring(dot + 3) : line; }
            time = System.Text.RegularExpressions.Regex.Match(meta, @"\d{1,2}:\d{2}").Value;
            string name = meta.Split('·')[0].Trim();
            mine = name.StartsWith("Bạn");
            int arrow = name.IndexOf('→');
            if (mine && arrow >= 0) name = name.Substring(arrow + 1).Trim();
            else if (mine) name = split >= 0 && !meta.Contains("·") ? "Cô Hòa" : "Mẹ";
            else if (arrow >= 0) name = name.Substring(0, arrow).Trim();
            thread = name.Length > 0 ? char.ToUpper(name[0]) + name.Substring(1) : name;
        }

        // Newest conversation first.
        public List<string> MorningSenders()
        {
            var order = new List<string>();
            for (int i = story.State.messages.Count - 1; i >= 0; i--)
            {
                ParseMessage(story.State.messages[i], out string who, out _, out _, out _);
                if (who != "" && !order.Contains(who)) order.Add(who);
            }
            return order;
        }

        // Backspace inside a chat returns to the list, before the home screen sees it.
        bool MessagesBackToList()
        {
            if (!ProtoMessages || morningSender == null || Event.current.type != EventType.Repaint || !HudKit.AnyKeyPressed(UnityEngine.InputSystem.Key.Backspace)) return false;
            CloseMorningSender(); HudKit.Tick(); return true;
        }

        // While the list shows, W/S/Enter pick a conversation and no other action is drawn.
        bool MessagesList()
        {
            if (!ProtoMessages || morningSender != null) return false;
            CloseAction("Cất máy");
            var senders = MorningSenders();
            morningListSelection = Mathf.Clamp(morningListSelection, 0, Mathf.Max(0, senders.Count - 1));
            if (Event.current.type == EventType.Repaint && morningListFrame != Time.frameCount && senders.Count > 0)
            {
                morningListFrame = Time.frameCount;
                if (HudKit.AnyKeyPressed(UnityEngine.InputSystem.Key.W) || HudKit.AnyKeyPressed(UnityEngine.InputSystem.Key.UpArrow))
                { morningListSelection = (morningListSelection + senders.Count - 1) % senders.Count; HudKit.Tick(); }
                else if (HudKit.AnyKeyPressed(UnityEngine.InputSystem.Key.S) || HudKit.AnyKeyPressed(UnityEngine.InputSystem.Key.DownArrow))
                { morningListSelection = (morningListSelection + 1) % senders.Count; HudKit.Tick(); }
                else if (HudKit.AnyKeyPressed(UnityEngine.InputSystem.Key.Enter))
                { OpenMorningSender(senders[morningListSelection]); HudKit.Tick(); }
            }
            HudKit.Footer("W S", "Chọn", "Enter", "Mở", "Backspace", "Màn hình chính", "Esc", "Cất máy");
            return true;
        }

        void DrawNganMorning()
        {
            if (MessagesBackToList()) return;
            if (DrawNganHome(MorningNganApps, MorningNganLabels, "messages", OpenFollowupApp)) return;
            if (BaGio12.Prototype.PhonePrototype.Instance != null)
            {
                if (MessagesList()) return;
                CloseAction("Cất máy");
                if (CanReplyMorningChat)
                {
                    var replies = new List<(string label, Action run, bool enabled)>
                    {
                        ("Cháu ở phòng 7.", () => ReplyRoom(true), true),
                        ("Cháu xin phép không gửi số phòng.", () => ReplyRoom(false), true),
                    };
                    HudKit.Push(0);
                    Pick(screenChoices, -2000, 252, replies, 26, 62, 800, explicitChoice: true);
                    HudKit.Pop();
                }
                if (CanReplyMorningChat) HudKit.Footer("W S", "Chọn", "Enter", "Gửi", "Backspace", "Danh sách", "Esc", "Cất máy");
                else HudKit.Footer("Backspace", "Danh sách", "2", "Máy của bạn", "Esc", "Cất máy");
                return;
            }
            PhoneLayout(out float left, out float listWidth, out float choiceX, out float choiceWidth);
            HudKit.Heading(left, PhoneHeaderTop, story.State.clock, "Máy Ngân", listWidth);
            CloseAction("Cất máy");
            HudKit.Label(new Rect(left, PhoneHeaderTop + 110, listWidth, 44), story.State.night1_slept ? "Báo thức 03:12   ·   Đã tắt lúc 03:41" : "Báo thức 03:12", 20, HudKit.Fade(HudKit.Warm, .7f));
            float top = PhoneHeaderTop + 158, bottom = HeldPhoneView.Ready ? PhoneScreen.yMax - 30 : HudKit.Height - 180;
            DrawMessageList(new Rect(left, top, listWidth, bottom - top));
            var items = new List<(string label, Action run, bool enabled)>();
            if (CanReplyRoom)
            {
                items.Add(("Cháu ở phòng 7.", () => ReplyRoom(true), true));
                items.Add(("Cháu xin phép không gửi số phòng.", () => ReplyRoom(false), true));
            }
            if (items.Count > 0)
            {
                HudKit.Label(new Rect(choiceX, 214, choiceWidth, 30), "Trả lời", 20, HudKit.Fade(HudKit.Paper, .45f));
                Pick(screenChoices, choiceX, 252, items, 26, 62, choiceWidth, explicitChoice: true);
                HudKit.Footer("W S", "Chọn", "Enter", "Gửi", "2", "Máy của bạn", "Esc", "Cất máy");
            }
            else HudKit.Footer("2", "Máy của bạn", "Esc", "Cất máy");
        }

        void DrawMessageList(Rect area)
        {
            var lines = story.State.messages;
            int count = lines.Count;
            if (messageRows.Length != count) Array.Resize(ref messageRows, count);
            float total = 0;
            for (int i = 0; i < count; i++)
            {
                SplitMessage(lines[i], out string meta, out string body);
                float height = 30 + HudKit.TextHeight(body, 25, area.width - 40) + 26;
                messageRows[i] = (meta, body, height); total += height;
            }
            if (count != shownMessageCount) { shownMessageCount = count; scroll.y = float.MaxValue; }
            scroll = HudKit.BeginScroll(area, scroll, area.width - 20, total);
            float y = 0;
            for (int i = 0; i < count; i++)
            {
                var (meta, body, height) = messageRows[i];
                bool mine = meta.StartsWith("Bạn");
                HudKit.Fill(new Rect(0, y + 4, 2, height - 22), HudKit.Fade(mine ? HudKit.Paper : HudKit.Warm, mine ? .18f : .45f));
                HudKit.Label(new Rect(18, y, area.width - 40, 28), meta, 18, HudKit.Fade(mine ? HudKit.Paper : HudKit.Warm, .6f));
                HudKit.Label(new Rect(18, y + 28, area.width - 40, height - 28), body, 25, HudKit.Fade(HudKit.Paper, mine ? .65f : .95f));
                y += height;
            }
            HudKit.EndScroll();
        }

        static void SplitMessage(string message, out string meta, out string body)
        {
            int at = message.IndexOf(": ");
            if (at < 0) { meta = ""; body = message; return; }
            meta = message.Substring(0, at); body = message.Substring(at + 2);
        }

        void DrawEnded()
        {
            DrawEndedScreen("Hết Đêm 2", State.vigilDozed ? "Bạn ngủ gật lúc nào không hay. Trời đã sáng." : "Sáng 26/11/2026.", new List<(string, Action, bool)>
            {
                ("Sáng 26/11 - Bắt đầu Đêm 3", () => BeginThree(), true),
                ("Chơi lại đêm 1", () => story.GetComponent<BaGio12.Persistence.NightPersistence>().StartNewGame(), true),
            });
        }

        void DrawEndedScreen(string title, string subtitle, List<(string label, Action run, bool enabled)> items)
        {
            HudKit.Fill(new Rect(0, 0, HudKit.Width, HudKit.Height), Color.black);
            float age = Now - screenAt, y = 360, left = HudKit.Margin;
            float head = HudKit.Reveal(age, .25f, .7f);
            HudKit.Push(head, 0, 10 * (1 - head));
            HudKit.Label(new Rect(left, y, HudKit.Width - 2 * left, 80), title, 52, HudKit.Paper, true);
            HudKit.Pop();
            float sub = HudKit.Reveal(age, .7f, .6f);
            HudKit.Push(sub);
            HudKit.Label(new Rect(left, y + 90, 1100, 80), subtitle, 26, HudKit.Fade(HudKit.Paper, .75f));
            HudKit.Pop();
            bool ready = screenChoices.Age >= 0;
            HudKit.Push(ready ? 1 : 0, 0, 0, !ready);
            Pick(screenChoices, left, y + 210, items, 32, 70);
            HudKit.Pop();
            HudKit.Push(HudKit.Reveal(screenChoices.Age, .2f, .4f));
            HudKit.Footer("W S", "Chọn", "Enter", "Xác nhận");
            HudKit.Pop();
        }
    }
}
