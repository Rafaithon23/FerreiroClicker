using System;
using System.Linq;
using ForgeDefense;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ForgeSetup
{
    public static void Configure()
    {
        const string root = "Assets/Resources/ForgeDefense";
        System.IO.Directory.CreateDirectory(root);
        AssetDatabase.Refresh();
        var slots = AssetDatabase.LoadAssetAtPath<ForgeArtSlots>(root + "/ArtSlots.asset");
        if (slots == null)
        {
            slots = ScriptableObject.CreateInstance<ForgeArtSlots>();
            AssetDatabase.CreateAsset(slots, root + "/ArtSlots.asset");
            slots.playerOne = Prefab("PlayerOne_ArtSlot", null);
            slots.playerTwo = Prefab("PlayerTwo_ArtSlot", null);
            slots.enemy = Prefab("Enemy_ArtSlot", SpriteAt("Assets/Resources/Enemies/goblin.png"));
            slots.boss = Prefab("Boss_ArtSlot", SpriteAt("Assets/Resources/Enemies/dark_knight.png"));
            slots.forge = Prefab("Forge_ArtSlot", null);
            slots.hammers = new[] { SpriteAt("Assets/Sprites/UI/icon_hammer.png"), SpriteAt("Assets/Sprites/Hammers/hammer_tier2_held.png"), SpriteAt("Assets/Sprites/Hammers/hammer_tier3_held.png") };
        }
        if (slots.hammers.Length > 0 && slots.hammers[0] == null) slots.hammers[0] = SpriteAt("Assets/Sprites/UI/icon_hammer.png");
        slots.paletteShader = Shader.Find("ForgeDefense/FourColor");
        EditorUtility.SetDirty(slots);
        const string scenePath = "Assets/Scenes/ForgeDefense.unity";
        if (!System.IO.File.Exists(scenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, scenePath);
        }
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == scenePath)) scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        SmokeTests();
        Debug.Log("FORGE_SETUP_OK");
    }
    static Sprite SpriteAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    static GameObject Prefab(string name, Sprite sprite)
    {
        string path = "Assets/Resources/ForgeDefense/" + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var go = new GameObject(name);
        var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
        // Normalize existing artwork to one world unit. Future art can be resized inside this root.
        if (sprite != null)
        {
            var child = new GameObject("Artwork"); child.transform.SetParent(go.transform);
            child.AddComponent<SpriteRenderer>().sprite = sprite;
            child.transform.localScale = Vector3.one / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            UnityEngine.Object.DestroyImmediate(renderer);
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go); return prefab;
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception("Forge test failed: " + message); }
    public static void SmokeTests()
    {
        var sim = new ForgeSimulation();
        Check(!sim.Start(), "requires two players");
        Check(sim.AddPlayer(0, 99) && sim.AddPlayer(1, 1) && !sim.AddPlayer(2, 1), "two player limit");
        Check(sim.Find(0).tier == 3, "tier clamp");
        Check(sim.Start() && !sim.AddPlayer(2, 1), "no late joins");
        for (int i = 0; i < 70; i++) sim.Tick(.05f);
        Check(sim.State.wave == 1 && sim.State.phase == MatchPhase.Fighting, "wave starts");
        sim.Input(0, new Vector2(float.NaN, 0), true);
        Check(sim.Find(0).input == Vector2.zero, "reject NaN");
        sim.Input(0, Vector2.right * 100, false); sim.Tick(.05f);
        Check(sim.Find(0).position.x < -1.7f, "movement bounded");
        for (int i = 0; i < 10; i++) sim.Tick(.05f);
        var stopped = sim.Find(0).position;
        for (int i = 0; i < 20; i++) sim.Tick(.05f);
        Check(sim.Find(0).position == stopped, "stale input expires");
        // Test authority, range, cooldown and tier damage with a controlled target.
        sim.State.enemies.Clear();
        sim.State.enemies.Add(new Invader { id = 500, health = 100, position = sim.Find(0).position + Vector2.right });
        sim.Input(0, Vector2.zero, true); sim.Tick(.05f);
        Check(sim.State.enemies[0].health == 100, "attack has windup");
        for(int i=0;i<3;i++)sim.Tick(.05f);
        Check(sim.State.enemies[0].health == 92, "tier three damage");
        sim.Tick(.05f); Check(sim.State.enemies[0].health == 92, "attack cooldown");
        var loss = new ForgeSimulation(); loss.AddPlayer(0, 1); loss.AddPlayer(1, 1); loss.Start();
        for (int i = 0; i < 5000 && loss.State.phase < MatchPhase.Victory; i++) loss.Tick(.05f);
        Check(loss.State.phase == MatchPhase.Defeat && loss.State.reward == 0, "forge can fall");
        // Remove enemies as they spawn to exercise all five wave transitions and rewards.
        var win = new ForgeSimulation(); win.AddPlayer(0, 1); win.AddPlayer(1, 1); win.Start();
        for (int i = 0; i < 10000 && win.State.phase < MatchPhase.Victory; i++)
        { foreach (var e in win.State.enemies) e.health = 0; win.Tick(.05f); }
        Check(win.State.phase == MatchPhase.Victory && win.State.wave == 5 && win.State.reward == 625, "five waves and reward");
        var restored = JsonUtility.FromJson<ForgeState>(JsonUtility.ToJson(win.State));
        Check(restored.matchId == win.State.matchId && restored.players.Count == 2 && restored.reward == 625, "snapshot roundtrip");
        var abort = new ForgeSimulation(); abort.AddPlayer(0, 1); abort.AddPlayer(1, 1); abort.Start(); abort.Disconnect(1);
        Check(abort.State.phase == MatchPhase.Aborted && abort.State.reward == 0, "disconnect aborts");
        Debug.Log("FORGE_SIMULATION_TESTS_PASSED");
    }
    public static void Build()
    {
        Configure();
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            "Builds/ForgeDefense/FerreiroClicker.exe", BuildTarget.StandaloneWindows64, BuildOptions.Development);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Build failed");
        Debug.Log("FORGE_BUILD_OK");
    }
}
