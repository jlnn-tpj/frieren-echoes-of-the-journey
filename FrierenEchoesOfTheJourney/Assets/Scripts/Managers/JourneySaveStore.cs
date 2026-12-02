using System;
using System.IO;
using System.Threading;
using UnityEngine;

[Serializable]
public sealed class JourneySaveData
{
    public int formatVersion = 3;
    public int ledgerStage;
    public int patrolStage;
    public int coins;
    public int healthPotions;
    public int playerHealth = PlayerCombat.MaximumHealth;
    public string sceneName = "GuildHub";
    public string spawnId = "start";
    public bool hasPosition;
    public float playerX;
    public float playerY;
}

/// <summary>A versioned local save, replaced atomically with the preceding save retained.</summary>
public static class JourneySaveStore
{
    public static bool IsValid(JourneySaveData data)
    {
        return data != null && data.formatVersion == 3 && data.ledgerStage >= 0 && data.ledgerStage <= 3 &&
            data.patrolStage >= 0 && data.patrolStage <= 3 && (data.patrolStage == 0 || data.ledgerStage == 3) &&
            data.coins >= 0 && data.coins <= 999999 && data.playerHealth > 0 && data.playerHealth <= PlayerCombat.MaximumHealth &&
            data.healthPotions >= 0 && data.healthPotions <= GuildItems.MaximumHealthPotions &&
            (data.sceneName == "GuildHub" || data.sceneName == "VillageForest") &&
            (data.spawnId == "start" || data.spawnId == "from-forest" || data.spawnId == "from-guild") &&
            !float.IsNaN(data.playerX) && !float.IsInfinity(data.playerX) &&
            !float.IsNaN(data.playerY) && !float.IsInfinity(data.playerY) &&
            Mathf.Abs(data.playerX) <= 20 && Mathf.Abs(data.playerY) <= 12;
    }

    public static bool TryLoad(string path, out JourneySaveData data, out string message)
    {
        if (Read(path, out data)) { message = "Journey loaded."; return true; }
        if (Read(path + ".bak", out data)) { message = "Journey recovered from the previous save."; return true; }
        message = File.Exists(path) || File.Exists(path + ".bak")
            ? "Save could not be read. Starting at the guild." : "A new journey. Progress saves automatically.";
        return false;
    }

    private static bool Read(string path, out JourneySaveData data)
    {
        data = null;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (!File.Exists(path)) return false;
                string json = File.ReadAllText(path);
                // JsonUtility supplies defaults for absent fields; require a recognizable save header.
                if (!json.Contains("\"formatVersion\"") || !json.Contains("\"ledgerStage\"") ||
                    !json.Contains("\"sceneName\"") || !json.Contains("\"spawnId\"")) return false;
                data = JsonUtility.FromJson<JourneySaveData>(json);
                if (data != null && data.formatVersion == 1)
                {
                    // Preserve the connected-area milestone's quest, location and position.
                    data.formatVersion = 3;
                    data.patrolStage = 0;
                    data.coins = 0;
                    data.playerHealth = PlayerCombat.MaximumHealth;
                    data.healthPotions = 0;
                }
                else
                {
                    if (!json.Contains("\"patrolStage\"") || !json.Contains("\"coins\"") || !json.Contains("\"playerHealth\"")) return false;
                    if (data != null && data.formatVersion == 2)
                    {
                        data.formatVersion = 3;
                        data.healthPotions = 0;
                    }
                    else if (!json.Contains("\"healthPotions\"")) return false;
                }
                if (IsValid(data)) return true;
                break;
            }
            catch (IOException) when (attempt < 4) { Thread.Sleep(20); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException) { break; }
        }
        data = null;
        return false;
    }

    public static bool TrySave(string path, JourneySaveData data, out string message)
    {
        if (!IsValid(data)) { message = "Save failed: journey data is invalid."; return false; }
        message = "Could not save. Your current journey is still playable.";
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
                message = "Journey saved.";
                return true;
            }
            catch (IOException) when (attempt < 4) { Thread.Sleep(20); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning("Journey save failed: " + error.GetType().Name + ": " + error.Message);
                return false;
            }
        }
        return false;
    }

    public static bool TryBeginNewGame(string path, JourneySaveData previous, out JourneySaveData fresh, out string message)
    {
        fresh = null;
        message = "Could not start a new game. Current progress is unchanged.";
        if (string.IsNullOrWhiteSpace(path) || !IsValid(previous)) return false;
        var newJourney = new JourneySaveData();
        string previousJson = JsonUtility.ToJson(previous, true);
        string freshJson = JsonUtility.ToJson(newJourney, true);
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Keep the old journey outside automatic backup recovery. Commit the primary last.
                ReplaceContents(path + ".before-new-game", previousJson);
                ReplaceContents(path + ".bak", freshJson);
                ReplaceContents(path, freshJson);
                fresh = newJourney;
                message = "New game saved.";
                return true;
            }
            catch (IOException) when (attempt < 4) { Thread.Sleep(20); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                // If the primary could not be committed, retain the previous journey in its backup too.
                try { ReplaceContents(path + ".bak", previousJson); }
                catch (Exception recoveryError) when (recoveryError is IOException || recoveryError is UnauthorizedAccessException || recoveryError is ArgumentException) { }
                Debug.LogWarning("New game save failed: " + error.GetType().Name + ": " + error.Message);
                return false;
            }
        }
        return false;
    }

    private static void ReplaceContents(string path, string contents)
    {
        string temporary = path + ".reset.tmp";
        File.WriteAllText(temporary, contents);
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }
}
