using System;
using System.Linq;
using BaGio12.Gameplay;
using BaGio12.Persistence;
using BaGio12.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Issue208Regression
{
    const string Flag = "Issue208Walk";
    static double deadline;
    static Issue208Regression() { if (SessionState.GetBool(Flag, false)) EditorApplication.playModeStateChanged += Changed; }
    public static void Run()
    {
        EditorSceneManager.OpenScene(NightOneRealisticSetup.ScenePath);
        SessionState.SetBool(Flag, true);
        EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        deadline = EditorApplication.timeSinceStartup + 80;
        EditorApplication.update += Tick;
    }
    static void Require(bool ok, string text) { if (!ok) throw new Exception("ISSUE208 " + text); }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            var story = UnityEngine.Object.FindFirstObjectByType<NightOneDirector>();
            if (story == null || story.GetComponent<NightPersistence>()?.Ready != true)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "startup timeout"); return;
            }
            story.player.enabled = false;
            foreach (var observer in story.observers) observer.enabled = false;
            story.player.SetPhone(0);
            story.player.SetCrouch(false);
            var body = story.player.GetComponent<CharacterController>();
            int routes = 0;
            for (int floor = 0; floor < 3; floor++)
            foreach (float speed in new[] { story.player.walkSpeed, story.player.runSpeed })
            foreach (float shift in new[] { -.12f, 0f, .12f })
            foreach (bool descending in new[] { false, true })
            {
                float y = floor * 3.4f;
                var path = new[]
                {
                    new Vector3(-2.65f, y + .02f, -38.4f + shift),
                    new Vector3(-6.15f, y + 1.72f, -38.4f + shift),
                    new Vector3(-6.15f, y + 1.72f, -39.6f + shift),
                    new Vector3(-2.65f, y + 3.42f, -39.6f + shift),
                };
                if (descending) Array.Reverse(path);
                story.player.Teleport(path[0]);
                Physics.SyncTransforms();
                float vertical = 0;
                foreach (var target in path.Skip(1))
                {
                    int steps = 0;
                    while (Vector2.Distance(new Vector2(body.transform.position.x, body.transform.position.z), new Vector2(target.x,target.z)) > .025f && steps++ < 1000)
                    {
                        var delta = target - body.transform.position; delta.y = 0;
                        vertical = body.isGrounded ? -2 : vertical - 9.81f * .02f;
                        body.Move(Vector3.ClampMagnitude(delta, speed * .02f) + Vector3.up * vertical * .02f);
                    }
                    Require(steps < 1000 && Mathf.Abs(body.transform.position.y - target.y) < .2f,
                        $"route floor={floor} speed={speed} offset={shift} down={descending} target={target:F3} feet={body.transform.position:F3}");
                }
                routes++;
            }
            story.player.Teleport(new Vector3(-2.7f, .02f, -39.6f));
            story.player.SetCrouch(true);
            Physics.SyncTransforms();
            foreach (float x in new[] { -5.2f, -2.7f })
            {
                int steps = 0;
                while (Mathf.Abs(body.transform.position.x - x) > .025f && steps++ < 500)
                {
                    float move = Mathf.Clamp(x - body.transform.position.x, -.03f, .03f);
                    body.Move(new Vector3(move, -.04f, 0));
                }
                Require(steps < 500 && Mathf.Abs(body.transform.position.y) < .1f,
                    "crouched passage blocked at " + body.transform.position);
            }
            Debug.Log("ISSUE208_UNDER_STAIRS_CROUCH_PASSED");
            Debug.Log("ISSUE208_WALK_PASSED routes=" + routes);
            Finish(0);
        }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }
    static void Finish(int code)
    {
        SessionState.SetBool(Flag, false);
        EditorApplication.update -= Tick; EditorApplication.Exit(code);
    }
}
