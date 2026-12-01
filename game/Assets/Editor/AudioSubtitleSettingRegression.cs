using System;
using BaGio12.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AudioSubtitleSettingRegression
{
    const string Key = "player-settings-v1";

    public static void Run()
    {
        int code = 0;
        bool hadSaved = PlayerPrefs.HasKey(Key);
        string saved = PlayerPrefs.GetString(Key, "");
        float master = AudioListener.volume;
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var body = new GameObject("Player");
            var player = body.AddComponent<FirstPersonPlayer>();

            PlayerPrefs.SetString(Key, "{\"volume\":0.4,\"antialiasing\":1}");
            var old = GameSettings.Load(new GameSettings());
            Check(Mathf.Approximately(old.volume, .4f) && old.antialiasing == 1, "old save lost master volume");
            Check(old.effectsVolume == 1 && old.interfaceVolume == 1 && old.subtitleSize == 1 && old.subtitleBackdrop == 1, "old save did not fall back to defaults");

            PlayerPrefs.SetString(Key, "{\"effectsVolume\":2,\"interfaceVolume\":-1,\"subtitleSize\":9,\"subtitleBackdrop\":-3}");
            var wild = GameSettings.Load(new GameSettings());
            Check(wild.effectsVolume == 1 && wild.interfaceVolume == 0 && wild.subtitleSize == 3 && wild.subtitleBackdrop == 0, "out-of-range values not clamped");

            var effects = AudioChannels.Bind(body.AddComponent<AudioSource>(), AudioChannel.Effects, .5f);
            var ui = AudioChannels.Bind(body.AddComponent<AudioSource>(), AudioChannel.Interface);
            var tuned = new GameSettings { volume = .8f, effectsVolume = .4f, interfaceVolume = .25f, subtitleSize = 3, subtitleBackdrop = 0 };
            tuned.Apply(player);
            Check(Mathf.Approximately(AudioListener.volume, .8f), "master volume not applied");
            Check(Mathf.Approximately(effects.volume, .2f) && Mathf.Approximately(ui.volume, .25f), "channel volumes not applied to sources");
            Check(Mathf.Approximately(HudKit.SubtitleScale, 1.4f) && HudKit.SubtitleBackdrop == 0, "subtitle options not applied");

            var copy = new GameSettings();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(tuned), copy);
            Check(copy.effectsVolume == tuned.effectsVolume && copy.interfaceVolume == tuned.interfaceVolume
                && copy.subtitleSize == 3 && copy.subtitleBackdrop == 0, "new options lost in saved settings");

            new GameSettings().Apply(player);
            Check(effects.volume == .5f && ui.volume == 1 && HudKit.SubtitleScale == 1 && Mathf.Approximately(HudKit.SubtitleBackdrop, .72f), "defaults do not restore original mix and subtitle look");
            Debug.Log("AUDIO_SUBTITLE_SETTING_REGRESSION_PASSED");
        }
        catch (Exception error) { Debug.LogException(error); code = 1; }
        finally
        {
            if (hadSaved) PlayerPrefs.SetString(Key, saved); else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            AudioListener.volume = master;
            AudioChannels.Set(AudioChannel.Effects, 1);
            AudioChannels.Set(AudioChannel.Interface, 1);
        }
        EditorApplication.Exit(code);
    }

    static void Check(bool pass, string message)
    {
        if (!pass) throw new Exception("AUDIO SUBTITLE SETTING REGRESSION: " + message);
    }
}
