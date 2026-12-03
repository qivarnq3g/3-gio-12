using System;
using System.Collections.Generic;
using BaGio12.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BaGio12.Story
{
    public sealed partial class NightTwoMorning
    {
        bool nganHome = true, ownHome = true;
        static readonly string[] MorningNganApps = { "messages" };
        static readonly string[] MorningNganLabels = { "Tin nhắn" };
        static readonly string[] MorningOwnApps = { "health" };
        static readonly string[] MorningOwnLabels = { "Sức khỏe" };
        bool CurrentPhoneHome { get => story.player.ActivePhone == 1 ? nganHome : ownHome;
            set { if (story.player.ActivePhone == 1) nganHome = value; else ownHome = value; } }
        public bool FollowupHomeVisible => (story.InNightTwo || story.InNightThree) && page == "" &&
            !Transitioning && story.player.ActivePhone != 0 && CurrentPhoneHome;
        public int PhoneHomeSelection => homeSelection;
        public string FollowupPhoneTitle => story.player.ActivePhone == 1 ? "Máy Ngân" : "Máy của bạn";
        public string FollowupPhoneDate => story.InNightThree ? "Thứ Năm, 26 tháng 11" : "Thứ Tư, 25 tháng 11";

        public void FollowupApps(out string[] tabs, out string[] labels)
        {
            bool ngan = story.player.ActivePhone == 1;
            if (story.InNightThree)
            {
                tabs = ngan ? ThreeNganTabs : ThreeOwnTabs;
                labels = ngan ? ThreeNganLabels : ThreeOwnLabels;
                if (ngan && Third.stage < NightThreeStage.Evening)
                { tabs = MorningNganApps; labels = MorningNganLabels; }
            }
            else
            {
                tabs = ngan ? NganTabs : MorningOwnApps;
                labels = ngan ? NganTabLabels : MorningOwnLabels;
                if (ngan && State.stage < MorningStage.Evening)
                { tabs = MorningNganApps; labels = MorningNganLabels; }
            }
        }

        public void OpenFollowupApp(string id)
        {
            if (!FollowupHomeVisible) return;
            if (story.InNightThree) { OpenThreePhoneTab(id); return; }
            if (story.player.ActivePhone == 1 && State.stage >= MorningStage.Evening) { OpenNganTab(id); return; }
            if (story.player.ActivePhone == 1 && id != "messages" || story.player.ActivePhone == 2 && id != "health") return;
            EnterNganApp();
            screenChoices.selected = -1;
        }

        public void ReturnToPhoneHome() { ShowNganHome(); }

        Vector2 phoneActionScroll;
        int homeSelection, homeInputFrame = -1, appOpenedFrame = -1;
        static readonly Color PhoneInk = new Color(.95f, .95f, .97f);
        public bool NganHomeVisible => nganHome;

        void ResetNganHome(int previous, int next)
        {
            if (next == 1) nganHome = true;
            else if (next == 2) ownHome = true;
            homeSelection = 0;
        }

        void EnterNganApp()
        {
            if (CurrentPhoneHome) appOpenedFrame = Time.frameCount;
            CurrentPhoneHome = false; morningSender = null; morningListSelection = 0;
        }

        void ShowNganHome()
        {
            CurrentPhoneHome = true; scroll = Vector2.zero; morningSender = null;
        }

        // The same wallpaper, four-column grid, rounded app tiles and thin white
        // pictograms as PhonePrototype.ShowHome. Story actions stay in their HUDs.
        bool DrawNganHome(string[] tabs, string[] labels, string current, Action<string> open)
        {
            if (!CurrentPhoneHome)
            {
                if (Event.current.type == EventType.Repaint && (HudKit.AnyKeyPressed(Key.Home) || current != "calculator" && HudKit.AnyKeyPressed(Key.Backspace)))
                { ShowNganHome(); return true; }
                var back = new Rect(PhoneScreen.x + PhonePad, PhoneHeaderTop + 116, PhoneScreen.width - 2 * PhonePad, 44);
                // PhonePrototype draws its own header and back button over the morning messages.
                var proto = BaGio12.Prototype.PhonePrototype.Instance;
                bool ownScreen = proto != null && proto.MorningThreadVisible;
                if (!ownScreen) HudKit.Label(back, "‹  Màn hình chính", 22, PhoneInk);
                if (!ownScreen && TabClicked(back) || TabClicked(new Rect(PhoneScreen.center.x - 90, PhoneScreen.yMax - 36, 180, 36)))
                { ShowNganHome(); HudKit.Tick(); return true; }
                // A retained A/D shortcut doesn't replace the app launcher. Arrows
                // belong to the grid or the current app's choices, never both.
                if (Event.current.type == EventType.Repaint && homeInputFrame != Time.frameCount)
                {
                    homeInputFrame = Time.frameCount;
                    int step = HudKit.AnyKeyPressed(Key.A) ? -1 : HudKit.AnyKeyPressed(Key.D) ? 1 : 0;
                    if (step != 0)
                    {
                        int at = Mathf.Max(0, Array.IndexOf(tabs, current));
                        open(tabs[(at + step + tabs.Length) % tabs.Length]); HudKit.Tick();
                    }
                }
                return appOpenedFrame == Time.frameCount;
            }

            homeSelection = Mathf.Clamp(homeSelection, 0, tabs.Length - 1);
            bool activate = false;
            if (Event.current.type == EventType.Repaint && homeInputFrame != Time.frameCount)
            {
                homeInputFrame = Time.frameCount;
                int selected = homeSelection;
                if (HudKit.AnyKeyPressed(Key.LeftArrow, Key.A)) homeSelection = Mathf.Max(0, homeSelection - 1);
                else if (HudKit.AnyKeyPressed(Key.RightArrow, Key.D)) homeSelection = Mathf.Min(tabs.Length - 1, homeSelection + 1);
                else if (HudKit.AnyKeyPressed(Key.UpArrow, Key.W)) homeSelection = Mathf.Max(0, homeSelection - 4);
                else if (HudKit.AnyKeyPressed(Key.DownArrow, Key.S)) homeSelection = Mathf.Min(tabs.Length - 1, homeSelection + 4);
                if (selected != homeSelection) HudKit.Tick();
                activate = HudKit.AnyKeyPressed(Key.Enter, Key.NumpadEnter);
            }
            if (BaGio12.Prototype.PhonePrototype.Instance != null)
            {
                HudKit.Footer("↑ ↓ ← →", "Chọn ứng dụng", "Enter", "Mở", "Esc", "Cất máy");
                if (activate) { open(tabs[homeSelection]); HudKit.Tick(); }
                return true;
            }
            var wallpaper = Resources.Load<Texture2D>("Scenes/phong-tro");
            HudKit.RoundedImage(PhoneScreen, wallpaper, new Color(.72f, .72f, .72f), 48);
            HudKit.Round(PhoneScreen, new Color(0, 0, 0, .35f), 48);
            float left = PhoneScreen.x + PhonePad, width = PhoneScreen.width - 2 * PhonePad;
            float top = PhoneScreen.y;
            HudKit.Label(new Rect(left, top + 26, width, 30), "Máy Ngân", 20, PhoneInk);
            if (story.InNightThree) HudKit.Label(new Rect(left, top + 26, width, 30), "Pin " + Third.battery + "%", 18, PhoneInk, false, TextAnchor.UpperRight);
            HudKit.Label(new Rect(left, top + 112, width, 100), story.State.clock, 76, PhoneInk);
            HudKit.Label(new Rect(left, top + 212, width, 38), story.InNightThree ? "Thứ Năm, 26 tháng 11" : "Thứ Tư, 25 tháng 11", 22, PhoneInk);

            float cell = width / 4;
            for (int i = 0; i < tabs.Length; i++)
            {
                var rect = new Rect(left + i % 4 * cell, top + 310 + i / 4 * 142, cell, 132);
                if (i == homeSelection) HudKit.Round(rect, new Color(1, 1, 1, .18f), 16);
                var icon = new Rect(rect.center.x - 34, rect.y + 8, 68, 68);
                DrawNganIcon(icon, tabs[i]);
                HudKit.Label(new Rect(rect.x + 3, rect.y + 84, cell - 6, 46), labels[i], 18, PhoneInk, false, TextAnchor.UpperCenter);
                if (TabClicked(rect)) { homeSelection = i; activate = true; }
            }
            for (int i = 0; i < 3; i++) HudKit.Round(new Rect(PhoneScreen.center.x - 20 + 16 * i, PhoneScreen.yMax - 64, 6, 6), HudKit.Fade(PhoneInk, i == 0 ? 1 : .32f), 3);
            HudKit.Round(new Rect(PhoneScreen.center.x - 70, PhoneScreen.yMax - 18, 140, 5), HudKit.Fade(PhoneInk, .55f), 2.5f);
            HudKit.Footer("↑ ↓ ← →", "Chọn ứng dụng", "Enter", "Mở", "Esc", "Cất máy");
            if (activate) { open(tabs[homeSelection]); HudKit.Tick(); }
            return true;
        }

        static void DrawNganIcon(Rect r, string id)
        {
            string resource = id == "messages" || id == "linh" || id == "stranger" ? "Icons/icon-tic"
                : id == "photos" || id == "devices" || id == "profile" ? "Icons/icon-nimbo" : null;
            if (resource != null)
            {
                HudKit.RoundedImage(r, Resources.Load<Texture2D>(resource), Color.white, 17);
                if (id != "messages" && id != "photos")
                {
                    var badge = new Rect(r.xMax - 24, r.yMax - 24, 27, 27);
                    HudKit.Round(badge, new Color(.12f, .13f, .15f), 10);
                    HudKit.Label(badge, id == "linh" ? "L" : id == "stranger" ? "#" : id == "profile" ? "H" : "N", 18, Color.white, true, TextAnchor.MiddleCenter, false);
                }
                return;
            }
            HudKit.Round(r, id == "video" ? new Color(.85f, .35f, .25f) : new Color(.35f, .42f, .5f), 17);
            Rect R(float x, float y, float w, float h) => new Rect(r.x + x * r.width, r.y + y * r.height, w * r.width, h * r.height);
            if (id == "calculator")
            {
                HudKit.Round(R(.23f, .16f, .54f, .68f), PhoneInk, 5, 2);
                HudKit.Fill(R(.32f, .26f, .36f, .12f), PhoneInk);
                for (int i = 0; i < 6; i++) HudKit.Round(R(.32f + i % 2 * .23f, .47f + i / 2 * .12f, .1f, .06f), PhoneInk, 1);
            }
            else if (id == "video")
            {
                // Outlined video camera, in the same thin white style as DrawIcon.
                HudKit.Round(R(.18f, .3f, .45f, .4f), PhoneInk, 5, 3);
                HudKit.Round(R(.69f, .36f, .13f, .28f), PhoneInk, 2, 2);
            }
            else if (id == "storage")
            {
                for (int i = 0; i < 3; i++)
                {
                    HudKit.Round(R(.2f, .2f + i * .21f, .6f, .15f), PhoneInk, 3, 2);
                    HudKit.Round(R(.28f, .25f + i * .21f, .04f, .04f), PhoneInk, 2);
                }
            }
            else
            {
                HudKit.Round(R(.32f, .18f, .36f, .4f), PhoneInk, 10, 3);
                HudKit.Round(R(.2f, .45f, .6f, .4f), PhoneInk, 5);
                if (id == "fake") HudKit.Label(R(.2f, .42f, .6f, .4f), "?", 24, new Color(.35f, .42f, .5f), true, TextAnchor.MiddleCenter, false);
            }
        }

        void PickPhoneActions(float x, float y, float width, List<(string label, Action run, bool enabled)> items, bool explicitChoice = false)
        {
            float size = 26, available = HudKit.Height - y - 210, row;
            do
            {
                row = 62;
                foreach (var item in items) row = Mathf.Max(row, HudKit.TextHeight(item.label, size, width - 76) + 20);
                if (row * items.Count <= available || size <= 18) break;
                size -= 1;
            } while (true);
            float total = row * items.Count;
            bool scrolling = total > available;
            HudKit.Round(new Rect(x - 12, y - 10, width + 24, Mathf.Min(total, available) + 16), new Color(.04f, .04f, .05f, .82f), 16);
            if (scrolling)
            {
                phoneActionScroll = HudKit.BeginScroll(new Rect(x, y, width, available), phoneActionScroll, width - 20, total);
            }
            int index = HudKit.Choices(screenChoices, scrolling ? 0 : x, scrolling ? 0 : y, items.ConvertAll(i => i.label), items.ConvertAll(i => i.enabled), size, row, scrolling ? width - 20 : width, explicitChoice, wrap: true);
            if (scrolling)
            {
                HudKit.EndScroll();
                if (HudKit.AnyKeyPressed(Key.W, Key.S, Key.UpArrow, Key.DownArrow))
                {
                    float selected = Mathf.Max(0, screenChoices.selected) * row;
                    phoneActionScroll.y = Mathf.Clamp(phoneActionScroll.y, selected + row - available, selected);
                }
            }
            if (index >= 0) items[index].run();
        }
    }
}
