using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Adds the combat milestone without rebuilding either existing area.</summary>
public static class ForestPatrolBuilder
{
    [MenuItem("Frieren/Add Forest Patrol Encounter")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before adding the encounter.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var hub = EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
        var player = GameObject.Find("Player");
        if (player.GetComponent<PlayerCombat>() == null) player.AddComponent<PlayerCombat>();
        var sprite = player.GetComponent<SpriteRenderer>().sprite;
        EditorSceneManager.SaveScene(hub);

        var forest = EditorSceneManager.OpenScene("Assets/Scenes/VillageForest/VillageForest.unity");
        player = GameObject.Find("Player");
        if (player.GetComponent<PlayerCombat>() == null) player.AddComponent<PlayerCombat>();
        var area = UnityEngine.Object.FindObjectOfType<JourneyArea>();
        foreach (var root in forest.GetRootGameObjects())
        {
            var existing = root.GetComponentInChildren<ForestSlime>(true);
            if (existing == null) continue;
            area.patrolSlime = existing;
            EditorSceneManager.SaveScene(forest);
            EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
            Debug.Log("Existing Forest Patrol encounter preserved.");
            return;
        }

        var enemy = new GameObject("Forest Patrol Slime");
        enemy.transform.position = new Vector3(4.6f, 0.3f, 0);
        enemy.transform.localScale = new Vector3(0.9f, 0.65f, 1);
        var renderer = enemy.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(0.42f, 0.86f, 0.43f);
        renderer.sortingOrder = 1;
        var body = enemy.AddComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        enemy.AddComponent<CircleCollider2D>().radius = 0.5f;
        var slime = enemy.AddComponent<ForestSlime>();
        Eye(enemy.transform, sprite, -0.2f);
        Eye(enemy.transform, sprite, 0.2f);
        var label = new GameObject("Slime health").AddComponent<TextMesh>();
        label.transform.SetParent(enemy.transform, false);
        label.transform.localPosition = new Vector3(0, 1, 0);
        label.transform.localScale = new Vector3(0.08f / 0.9f, 0.08f / 0.65f, 0.08f);
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 48;
        label.anchor = TextAnchor.LowerCenter;
        label.text = "SLIME  3/3";
        label.color = new Color(0.98f, 0.96f, 0.83f);
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.GetComponent<MeshRenderer>().sortingOrder = 7;
        slime.healthLabel = label;
        area.patrolSlime = slime;
        EditorSceneManager.SaveScene(forest);
        EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Forest Patrol encounter added. Existing scenes, movement and package versions preserved.");
    }

    private static void Eye(Transform parent, Sprite sprite, float x)
    {
        var eye = new GameObject("Slime eye").AddComponent<SpriteRenderer>();
        eye.transform.SetParent(parent, false);
        eye.transform.localPosition = new Vector3(x, 0.1f, 0);
        eye.transform.localScale = new Vector3(0.12f, 0.2f, 1);
        eye.sprite = sprite;
        eye.color = new Color(0.12f, 0.25f, 0.16f);
        eye.sortingOrder = 2;
    }
}
