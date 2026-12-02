using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates ordinary editable scene objects using the existing project sprite.</summary>
public static class ConnectedAreasBuilder
{
    private const string HubPath = "Assets/Scenes/GuildHub/GuildHub.unity";
    private const string ForestPath = "Assets/Scenes/VillageForest/VillageForest.unity";
    private static Sprite sprite;

    [MenuItem("Frieren/Build Connected Areas")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before preparing scenes.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var hub = EditorSceneManager.OpenScene(HubPath);
        if (GameObject.Find("JourneyArea") != null)
        {
            Debug.Log("Connected areas already exist. Their scene edits have been preserved.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ForestPath) != null)
            throw new InvalidOperationException("VillageForest already exists. Preserve it and connect its entrances manually.");

        var originalPlayer = GameObject.Find("Player");
        var originalCamera = GameObject.Find("Main Camera");
        sprite = originalPlayer.GetComponent<SpriteRenderer>().sprite;
        var wall = GameObject.Find("WallBottom");
        var wallRight = UnityEngine.Object.Instantiate(wall);
        wallRight.name = "WallBottomRight";
        wall.transform.position = new Vector3(-3.95f, -4, 0);
        wall.transform.localScale = new Vector3(6.1f, 0.5f, 1);
        wallRight.transform.position = new Vector3(3.95f, -4, 0);
        wallRight.transform.localScale = wall.transform.localScale;
        var door = Rectangle("GuildExit", new Vector2(0, -4), new Vector2(1.8f, 0.5f), new Color(0.72f, 0.52f, 0.22f), 1, true);
        var exit = door.AddComponent<AreaPortal>();
        exit.targetScene = "VillageForest";
        exit.targetSpawnId = "from-guild";
        exit.destinationLabel = "Enter Village Forest";
        exit.interactionDistance = 1.25f;
        WorldLabel("Forest exit sign", "VILLAGE FOREST", new Vector2(0, -3.45f), new Color(0.24f, 0.20f, 0.14f), 0.045f);
        AddArea(originalPlayer, "start");
        Spawn("start", Vector2.zero);
        Spawn("from-forest", new Vector2(0, -2.4f));
        EditorSceneManager.SaveScene(hub);

        var forest = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(forest);
        var player = UnityEngine.Object.Instantiate(originalPlayer);
        player.name = "Player";
        SceneManager.MoveGameObjectToScene(player, forest);
        player.transform.position = new Vector3(0, 2.8f, 0);
        var camera = UnityEngine.Object.Instantiate(originalCamera);
        camera.name = "Main Camera";
        SceneManager.MoveGameObjectToScene(camera, forest);
        camera.GetComponent<Camera>().orthographicSize = 5.8f;
        camera.GetComponent<Camera>().backgroundColor = new Color(0.09f, 0.16f, 0.12f);

        Rectangle("Forest clearing", Vector2.zero, new Vector2(18, 10), new Color(0.30f, 0.46f, 0.29f), -10, false);
        Rectangle("North south path", new Vector2(0, 0), new Vector2(1.8f, 9.5f), new Color(0.65f, 0.58f, 0.39f), -9, false);
        Rectangle("East path", new Vector2(3.4f, 0.3f), new Vector2(6.4f, 1.5f), new Color(0.65f, 0.58f, 0.39f), -9, false);
        Rectangle("West path", new Vector2(-2.8f, -0.3f), new Vector2(4.3f, 1.3f), new Color(0.65f, 0.58f, 0.39f), -9, false);
        Color hedge = new Color(0.15f, 0.29f, 0.19f);
        Rectangle("ForestBoundaryTop", new Vector2(0, 5), new Vector2(18, 0.5f), hedge, 0, true);
        Rectangle("ForestBoundaryBottom", new Vector2(0, -5), new Vector2(18, 0.5f), hedge, 0, true);
        Rectangle("ForestBoundaryLeft", new Vector2(-9, 0), new Vector2(0.5f, 10), hedge, 0, true);
        Rectangle("ForestBoundaryRight", new Vector2(9, 0), new Vector2(0.5f, 10), hedge, 0, true);
        Rectangle("ForestPond", new Vector2(-5, -2), new Vector2(3.4f, 1.8f), new Color(0.26f, 0.47f, 0.56f), -5, true);
        Rectangle("ForestRock", new Vector2(3, -1), new Vector2(1.4f, 0.9f), new Color(0.53f, 0.56f, 0.51f), 0, true);
        Rectangle("ForestRockSmall", new Vector2(5.8f, 2.8f), new Vector2(0.8f, 0.6f), new Color(0.53f, 0.56f, 0.51f), 0, true);
        Vector2[] trees = {
            new Vector2(-3, 1), new Vector2(-6.5f, 3.2f), new Vector2(-4, 3.5f), new Vector2(3, 3.1f),
            new Vector2(7.3f, 3.8f), new Vector2(7, -2.8f), new Vector2(4.6f, -3.7f),
            new Vector2(-2.5f, -3.7f), new Vector2(-7.2f, -3.8f), new Vector2(-7.2f, 0.3f)
        };
        for (int i = 0; i < trees.Length; i++) Tree("ForestTree" + i, trees[i]);
        Color flowers = new Color(0.91f, 0.80f, 0.43f);
        for (int i = 0; i < 7; i++)
            Rectangle("Meadow flowers " + i, new Vector2(2.2f + i * 0.55f, 1.7f + (i % 2) * 0.35f), new Vector2(0.15f, 0.15f), flowers, -4, false);
        var entrance = Rectangle("GuildEntrance", new Vector2(0, 4.25f), new Vector2(1.8f, 0.45f), new Color(0.72f, 0.52f, 0.22f), 0, false);
        var returnPortal = entrance.AddComponent<AreaPortal>();
        returnPortal.targetScene = "GuildHub";
        returnPortal.targetSpawnId = "from-forest";
        returnPortal.destinationLabel = "Return to Guild Hall";
        returnPortal.interactionDistance = 1.1f;
        WorldLabel("Guild direction sign", "GUILD HALL", new Vector2(0, 3.75f), new Color(0.15f, 0.20f, 0.12f), 0.05f);
        AddArea(player, "from-guild");
        Spawn("from-guild", new Vector2(0, 2.8f));
        Spawn("start", new Vector2(0, 2.8f));
        EditorSceneManager.SaveScene(forest, ForestPath);
        EditorSceneManager.CloseScene(forest, true);
        SceneManager.SetActiveScene(hub);

        var settings = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!settings.Exists(scene => scene.path == ForestPath)) settings.Add(new EditorBuildSettingsScene(ForestPath, true));
        EditorBuildSettings.scenes = settings.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Connected Guild Hub and Village Forest scenes prepared. Existing movement and packages preserved.");
    }

    private static void AddArea(GameObject player, string defaultSpawn)
    {
        var area = new GameObject("JourneyArea").AddComponent<JourneyArea>();
        area.player = player.GetComponent<PlayerMovement>();
        area.defaultSpawnId = defaultSpawn;
    }

    private static void Spawn(string id, Vector2 position)
    {
        var spawn = new GameObject("Arrival - " + id).AddComponent<JourneySpawnPoint>();
        spawn.id = id;
        spawn.transform.position = position;
    }

    private static GameObject Rectangle(string name, Vector2 position, Vector2 size, Color color, int order, bool solid)
    {
        var rectangle = new GameObject(name);
        rectangle.transform.position = position;
        rectangle.transform.localScale = new Vector3(size.x, size.y, 1);
        var renderer = rectangle.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        if (solid) rectangle.AddComponent<BoxCollider2D>();
        return rectangle;
    }

    private static void Tree(string name, Vector2 position)
    {
        Rectangle(name, position, new Vector2(0.85f, 0.8f), new Color(0.35f, 0.25f, 0.16f), 0, true);
        Rectangle(name + " canopy", position + Vector2.up * 0.65f, new Vector2(1.7f, 1.35f), new Color(0.18f, 0.35f, 0.22f), 2, false);
        Rectangle(name + " crown", position + Vector2.up * 1.2f, new Vector2(1.05f, 0.65f), new Color(0.25f, 0.42f, 0.25f), 2, false);
    }

    private static void WorldLabel(string name, string text, Vector2 position, Color color, float scale)
    {
        var label = new GameObject(name).AddComponent<TextMesh>();
        label.transform.position = position;
        label.transform.localScale = Vector3.one * scale;
        label.text = text;
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 48;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = color;
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.GetComponent<MeshRenderer>().sortingOrder = 5;
    }
}
