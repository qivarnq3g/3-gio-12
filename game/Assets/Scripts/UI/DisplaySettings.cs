using System;
using System.Linq;
using TMPro;
using UnityEngine;

namespace BaGio12.Gameplay
{
    public sealed class DisplaySettings : MonoBehaviour
    {
        internal static readonly FullScreenMode[] Modes =
            { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        internal static readonly int[] FrameRates = { 30, 60, 120, 144, -1 };

        static DisplaySettings instance;
        static Resolution native;
        static FullScreenMode? launchMode;
        static Vector2Int? launchSize;
        internal static Resolution[] Resolutions { get; private set; }

        (FullScreenMode mode, int width, int height)? appliedWindow;
        int vSyncCount, frameRate, quality, frames;
        double sampleStart;
        Canvas counter;
        TextMeshProUGUI readout;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            native = Screen.currentResolution;
            if (native.width <= 0 || native.height <= 0)
            {
                native.width = Mathf.Max(1, Screen.width);
                native.height = Mathf.Max(1, Screen.height);
            }

            Resolutions = Screen.resolutions
                .Where(r => r.width > 0 && r.height > 0)
                .GroupBy(r => (r.width, r.height))
                .Select(group => group.OrderByDescending(r => r.refreshRateRatio.value).First())
                .OrderBy(r => r.width).ThenBy(r => r.height)
                .DefaultIfEmpty(native).ToArray();

            launchMode = null;
            launchSize = null;
            if (!Application.isEditor && !Application.isBatchMode)
            {
                var args = System.Environment.GetCommandLineArgs();
                bool hasMode = Array.IndexOf(args, "-screen-fullscreen") >= 0;
                if (hasMode) launchMode = Screen.fullScreenMode;
                if (hasMode || Array.IndexOf(args, "-screen-width") >= 0 || Array.IndexOf(args, "-screen-height") >= 0)
                    launchSize = new Vector2Int(Screen.width, Screen.height);
            }

            var host = new GameObject("Display settings");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<DisplaySettings>();
            Apply(Load(new GameSettings()));
        }

        internal static GameSettings Load(GameSettings defaults)
        {
            var fallback = defaults.Copy();
            if (launchMode.HasValue) fallback.displayMode = launchMode.Value;
            var settings = GameSettings.Load(fallback);
            if (Array.IndexOf(Modes, settings.displayMode) < 0) settings.displayMode = defaults.displayMode;
            if (Array.IndexOf(FrameRates, settings.frameRateLimit) < 0) settings.frameRateLimit = defaults.frameRateLimit;

            if (settings.displayWidth > 0 && settings.displayHeight > 0)
            {
                var nearest = Resolutions[ResolutionIndex(settings)];
                settings.displayWidth = nearest.width;
                settings.displayHeight = nearest.height;
            }
            else if (launchSize.HasValue)
            {
                settings.displayWidth = launchSize.Value.x;
                settings.displayHeight = launchSize.Value.y;
            }
            else
            {
                settings.displayWidth = native.width;
                settings.displayHeight = native.height;
            }
            return settings;
        }

        internal static (FullScreenMode mode, int width, int height) Window(GameSettings settings)
        {
            if (settings.displayWidth > 0 && settings.displayHeight > 0)
                return (settings.displayMode, settings.displayWidth, settings.displayHeight);
            return (settings.displayMode, native.width, native.height);
        }

        internal static int ResolutionIndex(GameSettings settings)
        {
            var (_, width, height) = Window(settings);
            int nearest = 0;
            double bestDistance = double.PositiveInfinity;
            for (int i = 0; i < Resolutions.Length; i++)
            {
                double dx = (double)Resolutions[i].width - width;
                double dy = (double)Resolutions[i].height - height;
                double distance = dx * dx + dy * dy;
                if (distance >= bestDistance) continue;
                nearest = i;
                bestDistance = distance;
            }
            return nearest;
        }

        internal static void Apply(GameSettings settings)
        {
            if (instance == null) return;
            var window = Window(settings);
            settings.displayWidth = window.width;
            settings.displayHeight = window.height;
            instance.ApplyWindow(settings);
            instance.vSyncCount = settings.vSync ? 1 : 0;
            instance.frameRate = settings.frameRateLimit;
            instance.ApplyFrameTiming();
            instance.ShowCounter(settings.showFrameRate);
        }

        void ApplyWindow(GameSettings settings)
        {
            if (Application.isEditor || Application.isBatchMode) return;
            var window = Window(settings);
            if (appliedWindow.HasValue && appliedWindow.Value == window) return;
            appliedWindow = window;

            var (mode, width, height) = window;
            var resolution = Resolutions[ResolutionIndex(settings)];
            if (mode == FullScreenMode.ExclusiveFullScreen && resolution.width == width && resolution.height == height)
                Screen.SetResolution(width, height, mode, resolution.refreshRateRatio);
            else
                Screen.SetResolution(width, height, mode);
        }

        void ApplyFrameTiming()
        {
            quality = QualitySettings.GetQualityLevel();
            if (QualitySettings.vSyncCount != vSyncCount) QualitySettings.vSyncCount = vSyncCount;
            if (Application.targetFrameRate != frameRate) Application.targetFrameRate = frameRate;
        }

        void ShowCounter(bool show)
        {
            if (!show)
            {
                if (counter != null) counter.gameObject.SetActive(false);
                return;
            }
            if (Application.isBatchMode) return;
            if (counter == null)
            {
                counter = GameUi.Canvas(transform, "Frame rate", 110);
                counter.GetComponent<CanvasGroup>().blocksRaycasts = false;
                var panel = GameUi.Place(GameUi.Box(counter.transform, "Panel", new Color(0, 0, 0, .6f)),
                    Vector2.one, Vector2.one, new Vector2(-16, -16), new Vector2(112, 32));
                readout = GameUi.Text(panel, "FPS", "", 18, GameUi.Ink, TextAlignmentOptions.Center);
                readout.font = GameUi.Font("Fonts/BeVietnamPro-Regular");
                GameUi.Fill(readout.rectTransform);
                counter.gameObject.SetActive(false);
            }
            if (counter.gameObject.activeSelf) return;
            frames = 0;
            sampleStart = Time.realtimeSinceStartupAsDouble;
            readout.text = "FPS";
            counter.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (QualitySettings.GetQualityLevel() != quality) ApplyFrameTiming();
            if (counter == null || !counter.gameObject.activeSelf) return;
            frames++;
            double now = Time.realtimeSinceStartupAsDouble;
            double elapsed = now - sampleStart;
            if (elapsed < .5) return;
            readout.SetText("{0:0} FPS", (float)(frames / elapsed));
            frames = 0;
            sampleStart = now;
        }
    }
}
