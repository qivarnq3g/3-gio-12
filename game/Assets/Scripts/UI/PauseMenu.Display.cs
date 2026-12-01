using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BaGio12.Gameplay
{
    public sealed partial class PauseMenu
    {
        static readonly string[] DisplayModeLabels = { "Toàn màn hình", "Toàn màn hình\nkhông viền", "Cửa sổ" };
        static readonly string[] FrameRateLabels = { "30", "60", "120", "144", "Không giới hạn" };
        static readonly string[] SettingsTabLabels = { "Điều khiển", "Hình ảnh", "Âm thanh", "Chung" };
        const int MaxVisibleSettingsRows = 11;
        const float FirstSettingsRowY = 192;
        static SettingsTab lastSettingsTab;
        SettingsTab activeSettingsTab;
        readonly (TextMeshProUGUI label, RectTransform underline)[] settingsTabs =
            new (TextMeshProUGUI, RectTransform)[SettingsTabLabels.Length];
        int firstSettingsRow;
        (FullScreenMode mode, int width, int height)? previousDisplay;
        double displayDeadline;
        bool ranInBackground;
        RectTransform displayDialog, keepDisplay, revertDisplay;
        TextMeshProUGUI displayCountdown;

        int VisibleSettingsRows => Mathf.Min(MaxVisibleSettingsRows, rows.Count);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLastSettingsTab() => lastSettingsTab = SettingsTab.Controls;

        void BuildSettingsTabs()
        {
            var parent = settingsPage.transform;
            var left = new Vector2(0, .5f);
            float x = 940;
            for (int i = 0; i < settingsTabs.Length; i++)
            {
                var label = Words(parent, "Tab " + (SettingsTab)i, SettingsTabLabels[i], 26, Paper);
                float width = Mathf.Ceil(label.GetPreferredValues(SettingsTabLabels[i]).x);
                GameUi.Place(label.rectTransform, left, left, new Vector2(x, 246), new Vector2(width + 16, 40));
                var underline = GameUi.Place(GameUi.Box(label.transform, "Underline", Warm), Vector2.zero, Vector2.zero,
                    Vector2.zero, new Vector2(width, 2));
                settingsTabs[i] = (label, underline);
                x += width + 44;

                allSettingsRows.Add(new Setting
                {
                    tab = (SettingsTab)i,
                    name = "Khôi phục mặc định",
                    hint = "Đưa cài đặt trong thẻ này về mặc định.",
                    kind = Kind.Action,
                    run = ResetTabDefaults
                });
            }
        }

        void SelectSettingsTab(SettingsTab tab)
        {
            activeSettingsTab = lastSettingsTab = tab;
            row = 0;
            dragging = -1;
            rows.Clear();
            foreach (var setting in allSettingsRows)
            {
                if (setting.tab == tab) rows.Add(setting);
                else
                {
                    setting.rect.gameObject.SetActive(false);
                    setting.stripe.gameObject.SetActive(false);
                    setting.glow = 0;
                }
            }
            for (int i = 0; i < settingsTabs.Length; i++)
            {
                bool active = i == (int)tab;
                settingsTabs[i].label.alpha = active ? 1f : .5f;
                settingsTabs[i].underline.gameObject.SetActive(active);
            }
            LayoutSettingsRows(0);
            pageFooter.transform.Find(ScrollSettingsHint).gameObject.SetActive(rows.Count > VisibleSettingsRows);
            RefreshRows();
        }

        void LayoutSettingsRows(int first)
        {
            firstSettingsRow = first;
            int end = first + VisibleSettingsRows;
            for (int i = 0; i < rows.Count; i++)
            {
                var setting = rows[i];
                bool visible = i >= first && i < end;
                setting.rect.gameObject.SetActive(visible);
                setting.stripe.gameObject.SetActive(visible);
                if (!visible) continue;
                float y = FirstSettingsRowY - (i - first) * RowStep;
                setting.rect.anchoredPosition = new Vector2(setting.rect.anchoredPosition.x, y);
                setting.stripe.rectTransform.anchoredPosition = new Vector2(setting.stripe.rectTransform.anchoredPosition.x, y);
            }
        }

        void RevealSettingsRow()
        {
            if (row < firstSettingsRow) LayoutSettingsRows(row);
            else if (row >= firstSettingsRow + VisibleSettingsRows) LayoutSettingsRows(row - VisibleSettingsRows + 1);
        }

        void ScrollSettings(float scroll)
        {
            int first = Mathf.Clamp(firstSettingsRow + (scroll < 0 ? 1 : -1), 0, rows.Count - VisibleSettingsRows);
            if (first == firstSettingsRow) return;
            row = Mathf.Clamp(row, first, first + VisibleSettingsRows - 1);
            dragging = -1;
            LayoutSettingsRows(first);
            Tick();
        }

        void SetDisplayMode(int index)
        {
            var previous = DisplaySettings.Window(settings);
            settings.displayMode = DisplaySettings.Modes[index];
            BeginDisplayPreview(previous);
        }

        void SetDisplayResolution(int index)
        {
            var previous = DisplaySettings.Window(settings);
            var resolution = DisplaySettings.Resolutions[index];
            settings.displayWidth = resolution.width;
            settings.displayHeight = resolution.height;
            BeginDisplayPreview(previous);
        }

        void BuildDisplayDialog()
        {
            displayDialog = GameUi.Fill(GameUi.Box(group.transform, "Display confirmation", new Color(0, 0, 0, .7f)));
            var center = new Vector2(.5f, .5f);
            var panel = GameUi.Place(GameUi.Box(displayDialog, "Panel", Night), center, center, Vector2.zero, new Vector2(540, 208));
            var title = Words(panel, "Title", "Giữ thay đổi này?", 30, Paper, true, TextAlignmentOptions.Center);
            GameUi.Place(title.rectTransform, center, center, new Vector2(0, 62), new Vector2(480, 50));
            GameUi.Place(GameUi.Box(panel, "Rule", new Color(Warm.r, Warm.g, Warm.b, .45f)),
                center, center, new Vector2(0, 28), new Vector2(430, 1));
            displayCountdown = Words(panel, "Countdown", "", 22, Paper, false, TextAlignmentOptions.Center);
            GameUi.Place(displayCountdown.rectTransform, center, center, new Vector2(0, 3), new Vector2(480, 40));
            var revert = Words(panel, "Revert", "Quay lại", 24, Paper, false, TextAlignmentOptions.Center);
            revertDisplay = GameUi.Place(revert.rectTransform, center, center, new Vector2(-110, -55), new Vector2(180, 56));
            var keep = Words(panel, "Keep", "Giữ", 24, Warm, true, TextAlignmentOptions.Center);
            keepDisplay = GameUi.Place(keep.rectTransform, center, center, new Vector2(110, -55), new Vector2(180, 56));
        }

        void BeginDisplayPreview((FullScreenMode mode, int width, int height) previous)
        {
            if (previous == DisplaySettings.Window(settings)) return;
            previousDisplay = previous;
            displayDeadline = Time.realtimeSinceStartupAsDouble + 10;
            ranInBackground = Application.runInBackground;
            if (!Application.isEditor) Application.runInBackground = true;
            if (displayDialog == null) BuildDisplayDialog();
            displayCountdown.text = "Tự quay lại sau 10 giây.";
            displayDialog.gameObject.SetActive(true);
            backdropStale = true;
        }

        void HandleDisplayPreview()
        {
            double remaining = displayDeadline - Time.realtimeSinceStartupAsDouble;
            if (remaining <= 0) { FinishDisplayPreview(false); return; }
            displayCountdown.SetText("Tự quay lại sau {0:0} giây.", (float)Math.Ceiling(remaining));
            var keys = Keyboard.current;
            GameUi.PointerOver(revertDisplay, out bool revert);
            GameUi.PointerOver(keepDisplay, out bool keep);
            if (revert || (keys != null && keys.escapeKey.wasPressedThisFrame)) FinishDisplayPreview(false);
            else if (keep || (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)))
                FinishDisplayPreview(true);
        }

        void FinishDisplayPreview(bool keep)
        {
            if (!previousDisplay.HasValue) return;
            var previous = previousDisplay.Value;
            previousDisplay = null;
            if (!Application.isEditor) Application.runInBackground = ranInBackground;
            if (displayDialog != null) displayDialog.gameObject.SetActive(false);
            if (keep) { SaveIfDirty(); return; }
            settings.displayMode = previous.mode;
            settings.displayWidth = previous.width;
            settings.displayHeight = previous.height;
            DisplaySettings.Apply(settings);
            if (isActiveAndEnabled) RefreshRows();
        }

        void OnDisable() => FinishDisplayPreview(false);
    }
}
