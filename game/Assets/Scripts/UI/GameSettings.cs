using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BaGio12.Gameplay
{
    [Serializable]
    public sealed class GameSettings
    {
        const string Key = "player-settings-v1";
        static readonly List<(ColorAdjustments adjustments, float baseline)> exposures = new List<(ColorAdjustments, float)>();

        public float sensitivity = .09f;
        public bool invertY;
        public float fieldOfView = 70;
        public float headBob = 1;
        public float volume = 1;
        public float brightness;
        public int antialiasing = (int)AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        public static readonly string[] AntialiasingNames = { "Tắt", "FXAA", "SMAA", "TAA" };
        public FullScreenMode displayMode = FullScreenMode.FullScreenWindow;
        public int displayWidth;
        public int displayHeight;
        public bool vSync = true;
        public int frameRateLimit = 60;
        public bool showFrameRate;
        public float effectsVolume = 1;
        public float interfaceVolume = 1;
        public int subtitleSize = 1;
        public int subtitleBackdrop = 1;
        public static readonly string[] SubtitleSizeNames = { "Nhỏ", "Vừa", "Lớn", "Rất lớn" };
        public static readonly float[] SubtitleScales = { .85f, 1, 1.2f, 1.4f };
        public static readonly string[] SubtitleBackdropNames = { "Tắt", "Mờ", "Đậm" };
        public static readonly float[] SubtitleBackdrops = { 0, .72f, 1 };

        public static int[] QualityOrder(int[] levels) => levels.OrderBy(i => QualityRank(QualitySettings.names[i])).ToArray();

        public static int[] QualityOrder() => QualityOrder(Enumerable.Range(0, QualitySettings.names.Length).ToArray());

        public static int DefaultQuality() => QualityOrder().Last();

        public static string QualityLabel(int level)
        {
            var name = QualitySettings.names[level];
            return name == "PC Low" ? "Thấp" : name == "PC" ? "Cao" : name == "Mobile" ? "Di động" : name;
        }

        static int QualityRank(string name) => name == "Mobile" ? 0 : name == "PC Low" ? 1 : 2;

        public GameSettings Copy() => (GameSettings)MemberwiseClone();

        public static GameSettings Load(GameSettings fallback)
        {
            var json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return fallback.Copy();
            var loaded = fallback.Copy();
            try { JsonUtility.FromJsonOverwrite(json, loaded); }
            catch (ArgumentException) { return fallback.Copy(); }
            loaded.sensitivity = Mathf.Clamp(loaded.sensitivity, .02f, .3f);
            loaded.fieldOfView = Mathf.Clamp(loaded.fieldOfView, 55, 95);
            loaded.headBob = Mathf.Clamp01(loaded.headBob);
            loaded.volume = Mathf.Clamp01(loaded.volume);
            loaded.brightness = Mathf.Clamp(loaded.brightness, -1.5f, 1.5f);
            loaded.antialiasing = Mathf.Clamp(loaded.antialiasing, 0, AntialiasingNames.Length - 1);
            loaded.effectsVolume = Mathf.Clamp01(loaded.effectsVolume);
            loaded.interfaceVolume = Mathf.Clamp01(loaded.interfaceVolume);
            loaded.subtitleSize = Mathf.Clamp(loaded.subtitleSize, 0, SubtitleScales.Length - 1);
            loaded.subtitleBackdrop = Mathf.Clamp(loaded.subtitleBackdrop, 0, SubtitleBackdrops.Length - 1);
            return loaded;
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public void Apply(FirstPersonPlayer player)
        {
            DisplaySettings.Apply(this);
            player.sensitivity = sensitivity;
            player.InvertY = invertY;
            var motion = player.GetComponent<PlayerCameraMotion>();
            if (motion != null) { motion.BaseFov = fieldOfView; motion.intensity = headBob; }
            AudioListener.volume = volume;
            ApplyBrightness(brightness);
            if (player.eyes != null)
            {
                var data = player.eyes.GetUniversalAdditionalCameraData();
                data.antialiasing = (AntialiasingMode)Mathf.Clamp(antialiasing, 0, AntialiasingNames.Length - 1);
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            AudioChannels.Set(AudioChannel.Effects, effectsVolume);
            AudioChannels.Set(AudioChannel.Interface, interfaceVolume);
            HudKit.SubtitleScale = SubtitleScales[Mathf.Clamp(subtitleSize, 0, SubtitleScales.Length - 1)];
            HudKit.SubtitleBackdrop = SubtitleBackdrops[Mathf.Clamp(subtitleBackdrop, 0, SubtitleBackdrops.Length - 1)];
        }

        static void ApplyBrightness(float offset)
        {
            exposures.RemoveAll(entry => entry.adjustments == null);
            if (exposures.Count == 0) CollectExposures();
            foreach (var (adjustments, baseline) in exposures) adjustments.postExposure.Override(baseline + offset);
        }

        static void CollectExposures()
        {
            foreach (var volume in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!volume.isGlobal || !volume.HasInstantiatedProfile() && volume.sharedProfile == null) continue;
                if (volume.profile.TryGet(out ColorAdjustments adjustments) && adjustments.postExposure.overrideState)
                    exposures.Add((adjustments, adjustments.postExposure.value));
            }
            if (exposures.Count > 0) return;
            var go = new GameObject("Brightness volume");
            var added = go.AddComponent<Volume>();
            added.isGlobal = true; added.priority = 1000;
            added.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            exposures.Add((added.profile.Add<ColorAdjustments>(false), 0));
        }
    }
}
