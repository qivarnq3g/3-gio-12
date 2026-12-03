using System;
using System.Collections.Generic;
using BaGio12.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BaGio12.Story
{
    public sealed partial class NightTwoMorning
    {
        static readonly string[] NganTabs = { "messages", "photos", "storage", "calculator", "video", "linh", "lock" };
        static readonly string[] NganTabLabels = { "Tin nhắn", "Ảnh", "Bộ nhớ", "Máy tính", "Video", "Linh", "Khóa màn hình" };
        static readonly string[] CalculatorKeys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "C", "0", "=" };
        int tabKeyFrame = -1;
        int tabClickFrame = -1;

        string EveningObjective
        {
            get
            {
                switch (State.stage)
                {
                    case MorningStage.Evening: return "Bạn xuống nhà xe và lên xe máy để đến quán cơm. Bạn vẫn có thể xem máy Ngân (1).";
                    case MorningStage.RiceShop: return State.hasRice ? "Bạn lên xe trước quán cơm để về nhà trọ." : riceCounter == null ? MissingEveningAssets : "Bạn vào quán cơm và mua một phần cơm ở tủ kính.";
                    case MorningStage.Home: return "Ăn tối. Khi xong, ra nệm chọn đi ngủ hay thức canh.";
                    case MorningStage.Vigil: return "Thức canh. Đứng yên lâu là ngủ gật.";
                    default: return "Hết đêm 2.";
                }
            }
        }

        void DrawEveningPage(float left)
        {
            HudKit.Heading(left, 70, story.State.clock, "");
            var items = new List<(string label, Action run, bool enabled)>();
            float y0 = 250;
            if (page == "tea")
            {
                HudKit.Label(new Rect(left, 104, 1400, 70), "Ly trà sữa trên bàn cô Liên", 40, HudKit.Paper, true);
                HudKit.Label(new Rect(left, 190, 1400, 40), "Giấy dán trên ly: Ít đường. Trân châu trắng. \"Cảm ơn cháu. Mẹ Ngân\"", 26, HudKit.Fade(HudKit.Paper, .8f));
                HudKit.Label(new Rect(left, 236, 1400, 40), "Gửi thật luôn.", 26, HudKit.Fade(HudKit.Paper, .6f));
                items.Add(("Uống", () => DecideTea(true), true));
                items.Add(("Để đó", () => DecideTea(false), true));
                y0 = 310;
            }
            else
            {
                CloseAction("Để sau");
                HudKit.Label(new Rect(left, 104, 1400, 70), "Bạn sẽ làm gì?", 40, HudKit.Paper, true);
                items.Add(("Đi ngủ", () => ChooseNight(true), true));
                items.Add(("Thức canh tới sáng", () => ChooseNight(false), true));
            }
            Pick(screenChoices, left, y0, items);
            HudKit.Footer("W S", "Chọn", "Enter", "Xác nhận");
        }

        bool TabClicked(Rect virtualRect)
        {
            var e = Event.current;
            if (e == null || Cursor.lockState == CursorLockMode.Locked || tabClickFrame == Time.frameCount) return false;
            if (e.type == EventType.MouseDown && e.button == 0 && HudKit.S(virtualRect).Contains(e.mousePosition))
            { tabClickFrame = Time.frameCount; e.Use(); return true; }
            // Input System mice also work when IMGUI doesn't receive a native event
            // (e.g. a virtual device used by the Editor regression).
            if (e.type == EventType.Repaint)
            {
                foreach (var device in InputSystem.devices)
                    if (device is Mouse mouse && mouse.leftButton.wasPressedThisFrame)
                    {
                        var point = mouse.position.ReadValue(); point.y = Screen.height - point.y;
                        if (HudKit.S(virtualRect).Contains(point)) { tabClickFrame = Time.frameCount; return true; }
                    }
            }
            return false;
        }

        void DrawNganEvening()
        {
            PhoneLayout(out float left, out float listWidth, out float choiceX, out float choiceWidth);
            if (MessagesBackToList()) return;
            if (DrawNganHome(NganTabs, NganTabLabels, NganTab, OpenNganTab)) return;
            if (MessagesList()) return;
            if (!ProtoMessages) HudKit.Heading(left, PhoneHeaderTop, story.State.clock, "Máy Ngân", listWidth);
            CloseAction("Cất máy");
            float top = PhoneHeaderTop + 180;
            var body = new Rect(left, top, listWidth, PhoneScreen.yMax - top - 30);
            switch (NganTab)
            {
                case "photos": DrawPhotos(body, choiceX, choiceWidth); break;
                case "storage": DrawStorage(body); break;
                case "calculator": DrawCalculator(body); break;
                case "video": DrawVlog(body, choiceX, choiceWidth); break;
                case "linh": DrawLinhChat(body); break;
                case "lock": DrawLock(body, choiceX, choiceWidth); break;
                default: DrawEveningMessages(body, choiceX, choiceWidth); break;
            }
        }

        void TabFooter(bool choices, string confirm = "Xác nhận")
        {
            if (story.player.ActivePhone != 1)
            {
                if (choices) HudKit.Footer("A D", "Đổi mục", "W S", "Chọn", "Enter", confirm, "Esc", "Cất máy");
                else HudKit.Footer("A D", "Đổi mục", "Esc", "Cất máy");
                return;
            }
            string back = ProtoMessages ? "Danh sách" : "Màn hình chính";
            if (choices) HudKit.Footer("W S", "Chọn", "Enter", confirm, "Backspace", back, "Esc", "Cất máy");
            else HudKit.Footer("Backspace", back, "Esc", "Cất máy");
        }

        void TextBlock(Rect area, string text)
        {
            float total = HudKit.TextHeight(text, 25, area.width - 20);
            scroll = HudKit.BeginScroll(area, scroll, area.width - 20, total);
            HudKit.Label(new Rect(0, 0, area.width - 20, total + 4), text, 25, HudKit.Fade(HudKit.Paper, .9f));
            HudKit.EndScroll();
        }

        void DrawEveningMessages(Rect area, float choiceX, float choiceWidth)
        {
            if (!ProtoMessages) DrawMessageList(area);
            var items = new List<(string label, Action run, bool enabled)>();
            // Questions go to Mẹ, so they are offered inside Mẹ's chat only.
            foreach (string id in NightTwoEvening.QuestionIds)
                if (CanSend(id) && (!ProtoMessages || morningSender == "Mẹ")) { string send = id; items.Add((NightTwoEvening.QuestionText(id), () => SendEvening(send), true)); }
            if (items.Count == 0) { TabFooter(false); return; }
            HudKit.Label(new Rect(choiceX, 246, choiceWidth, 30), "Trả lời", 20, HudKit.Fade(HudKit.Paper, .45f));
            PickPhoneActions(choiceX, 284, choiceWidth, items, explicitChoice: CanSend("room:given"));
            TabFooter(true, "Gửi");
        }

        void DrawPhotos(Rect area, float choiceX, float choiceWidth)
        {
            HudKit.Label(new Rect(area.x, area.y, area.width, 30), "Thư viện ảnh. Không có ảnh nào từ 03/10.", 20, HudKit.Fade(HudKit.Warm, .7f));
            TextBlock(new Rect(area.x, area.y + 44, area.width, area.height - 44),
                "03/12/2019\nHai ly chè, bàn tay người kia cầm muỗng. \"1 năm\"\n\n" +
                "03/12/2021\nHai ly chè, bàn tay người kia cầm muỗng. \"3 năm. Vẫn chè đậu đỏ.\"\n\n" +
                "03/12/2024\nHai ly chè, bàn tay người kia cầm muỗng. \"5 năm. thằng này không bao giờ chịu chụp mặt\"\n\n" +
                "03/12/2025\n\"6 năm. Năm sau tao mà đậu học bổng là mày ăn một mình nhé hehe.\"");
            Pick(screenChoices, choiceX, 284, new List<(string, Action, bool)> { ("Xem kỹ ảnh 03/12/2025", () => story.Say("Ai mà ghét chụp hình dữ vậy.", 4), true) }, 26, 62, choiceWidth);
            TabFooter(true);
        }

        void DrawStorage(Rect area)
        {
            HudKit.Label(new Rect(area.x, area.y, area.width, 30), "Cài đặt   ·   Bộ nhớ", 20, HudKit.Fade(HudKit.Warm, .7f));
            TextBlock(new Rect(area.x, area.y + 44, area.width, area.height - 44), "Máy tính   3,9 GB   cài ngày 05/10/2026\nẢnh   0,4 GB\nTin nhắn   0,2 GB");
            TabFooter(false);
        }

        void DrawCalculator(Rect area) => DrawCalculatorPad(area, CalculatorDisplay, key => PressCalculator(key));

        void DrawCalculatorPad(Rect area, string display, Action<string> press)
        {
            float width = Mathf.Min(area.width, 410);
            float scale = Mathf.Min(1, width / 410, area.height / 430);
            float column = (width + 10 * scale) / 3;
            HudKit.Fill(new Rect(area.x, area.y, width, 84 * scale), HudKit.Fade(HudKit.Paper, .08f));
            HudKit.Label(new Rect(area.x + 20 * scale, area.y + 10 * scale, width - 40 * scale, 64 * scale), display, 44 * scale, HudKit.Paper, false, TextAnchor.MiddleRight, false);
            if (Event.current.type == EventType.Repaint && Keyboard.current != null)
            {
                var keys = Keyboard.current;
                Key[] pad = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
                for (int d = 0; d < pad.Length; d++) if (keys[pad[d]].wasPressedThisFrame) press(d.ToString());
                if (keys.backspaceKey.wasPressedThisFrame || keys.deleteKey.wasPressedThisFrame) press("C");
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.numpadEqualsKey.wasPressedThisFrame) press("=");
            }
            for (int i = 0; i < CalculatorKeys.Length; i++)
            {
                var cell = new Rect(area.x + (i % 3) * column, area.y + (104 + (i / 3) * 84) * scale, column - 10 * scale, 74 * scale);
                HudKit.Fill(cell, HudKit.Fade(HudKit.Paper, .07f));
                HudKit.Fill(new Rect(cell.x, cell.yMax - 2, cell.width, 2), HudKit.Fade(HudKit.Paper, .2f));
                HudKit.Label(cell, CalculatorKeys[i], 30 * scale, HudKit.Paper, false, TextAnchor.MiddleCenter, false);
                if (TabClicked(cell)) { press(CalculatorKeys[i]); HudKit.Tick(); }
            }
            HudKit.Footer("Bàn phím số", "Nhập", "Enter", "Bằng", "Backspace", "Xóa", "Home", "Màn hình chính", "Esc", "Cất máy");
        }

        float DrawTabStrip(string[] tabs, string[] labels, string current, Action<string> open, bool keyboard = true)
        {
            if (keyboard && Event.current.type == EventType.Repaint && tabKeyFrame != Time.frameCount && Keyboard.current != null)
            {
                tabKeyFrame = Time.frameCount;
                var keys = Keyboard.current;
                int step = keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame ? -1 : keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame ? 1 : 0;
                if (step != 0 && tabs.Length > 1)
                {
                    int at = Mathf.Max(0, Array.IndexOf(tabs, current));
                    open(tabs[(at + step + tabs.Length) % tabs.Length]); HudKit.Tick();
                }
            }
            float start = PhoneScreen.x + PhonePad, end = PhoneScreen.xMax - PhonePad, x = start, y = PhoneHeaderTop + 116;
            for (int i = 0; i < tabs.Length; i++)
            {
                bool active = current == tabs[i];
                float w = HudKit.TextWidth(labels[i], 22, active) + 8;
                if (x > start && x + w > end) { x = start; y += 40; }
                HudKit.Label(new Rect(x, y, w + 20, 32), labels[i], 22, active ? HudKit.Warm : HudKit.Fade(HudKit.Paper, .5f), active, TextAnchor.MiddleLeft, false);
                if (active) HudKit.Fill(new Rect(x, y + 34, w, 2), HudKit.Fade(HudKit.Warm, .8f));
                if (TabClicked(new Rect(x - 8, y - 6, w + 16, 44))) { open(tabs[i]); HudKit.Tick(); }
                x += w + 28;
            }
            return Mathf.Max(PhoneScreen.y + 240, y + 64);
        }

        void DrawVlog(Rect area, float choiceX, float choiceWidth)
        {
            HudKit.Label(new Rect(area.x, area.y, area.width, 30), "Vlog Tết 2026   ·   1:40   ·   quay dọc   ·   hành lang tầng 3 cư xá C4", 20, HudKit.Fade(HudKit.Warm, .7f));
            Pick(screenChoices, choiceX, 284, new List<(string, Action, bool)> { (State.sawVlog ? "Xem lại" : "Phát", () => PlayVlog(), true) }, 26, 62, choiceWidth);
            if (State.sawVlog)
                TextBlock(new Rect(area.x, area.y + 44, area.width, area.height - 44),
                    "Ngân: Rồi, chúc mừng năm mới cả nhà. Hôm nay em giới thiệu với mọi người một nhân vật rất quan trọng.\n" +
                    "Bé Na: Chị Ngân ơi lì xì!\n" +
                    "Ngân: Từ từ, chưa giới thiệu mà đòi rồi. Đây là Na, đệ tử ruột của chị. Na, chào mọi người đi.\n" +
                    "Bé Na: Chào mọi người. Lì xì đi chị!\n" +
                    "Ngân: Đệ tử ruột thì phải biết mật hiệu. Na gõ cho mọi người coi.\n" +
                    "Bé Na gõ lên cánh cửa: Cốc. ... Cốc cốc.\n" +
                    "Ngân: Một cái, rồi hai cái liền. Đêm nào nghe gõ vậy là chị biết Na lên. Người khác gõ chị không mở đâu nha.\n" +
                    "Bé Na: Giờ lì xì được chưa?");
            TabFooter(true);
        }

        void DrawLinhChat(Rect area)
        {
            TextBlock(area,
                "Ngân · 28/9\nTao đặt vé ngày 3/12 đấy. Ngày của tụi mình. Để tao nhớ là tao sẽ về.\n\n" +
                "Linh · 28/9\nừ.\n\n" +
                "Linh · 17/11, 21:04   ·   Đã xem\nMày đi Đà Lạt thật à? Sao không rủ tao.\n\n" +
                "Linh · 19/11, 20:47   ·   Đã xem\nCô Hòa lo lắm đấy. Mày nhắn cô một câu đi.\n\n" +
                "Linh · 22/11, 22:15   ·   Đã xem\nVề sớm. Tao đợi.");
            TabFooter(false);
        }

        void DrawLock(Rect area, float choiceX, float choiceWidth)
        {
            HudKit.Label(new Rect(area.x, area.y, area.width, 30), "Cài đặt   ·   Khóa màn hình", 20, HudKit.Fade(HudKit.Warm, .7f));
            HudKit.Label(new Rect(area.x, area.y + 44, area.width, 40), State.setNganPasscode ? "Mã 6 số: đã đặt." : "Mã 6 số: chưa đặt.", 26, HudKit.Fade(HudKit.Paper, .9f));
            if (State.setNganPasscode) { TabFooter(false); return; }
            Pick(screenChoices, choiceX, 284, new List<(string, Action, bool)> { ("Đặt mã máy", () => SetNganPasscode(), true) }, 26, 62, choiceWidth);
            TabFooter(true);
        }
    }
}
