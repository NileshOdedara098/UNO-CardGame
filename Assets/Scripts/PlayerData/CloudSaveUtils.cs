using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.CloudSave;
using Newtonsoft.Json.Linq;
using static AuthenticationUtils;

public static class CloudSaveUtils
{
    #region Default Data

    // Save player data
    public static async Task<bool> SavePlayerData(PlayerData data)
    {
        try
        {
            var saveData = new Dictionary<string, object>
            {
                { "authentication_type", data.AuthenticationType.ToString() }, // Save as string
                { "player_name", data.PlayerName },
                { "player_level", data.Level },
                { "player_xp", data.ExperiencePoints },
                { "player_currency", data.Currency },
                { "games_won", data.GamesWon },
                { "games_lost", data.GamesLost }
            };

            await CloudSaveService.Instance.Data.Player.SaveAsync(saveData);
            Debug.Log("✅ Player data saved successfully.");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Error saving player data: {e.Message}");
            return false;
        }
    }

    // Load player data
    public static async Task<PlayerData> LoadPlayerData()
    {
        try
        {
            var keysToLoad = new HashSet<string> { "authentication_type", "player_name", "player_level", "player_xp", "player_currency", "games_won", "games_lost" };

            var savedData = await CloudSaveService.Instance.Data.Player.LoadAsync(keysToLoad);

            // Safely extract and convert values
            PlayerData playerData = new PlayerData
            {
                AuthenticationType = savedData.ContainsKey("authentication_type") &&
                                     Enum.TryParse(savedData["authentication_type"].ToString(), out AuthenticationType authType)
                                     ? authType
                                     : AuthenticationType.Guest, // Default if parsing fails

                PlayerName = savedData.ContainsKey("player_name") ? savedData["player_name"].ToString() : "Guest",

                Level = TryConvertToInt(savedData, "player_level", 1),
                ExperiencePoints = TryConvertToInt(savedData, "player_xp", 0),
                Currency = TryConvertToInt(savedData, "player_currency", 0),
                GamesWon = TryConvertToInt(savedData, "games_won", 0),
                GamesLost = TryConvertToInt(savedData, "games_lost", 0)
            };

            Debug.Log("✅ Player data loaded successfully.");
            return playerData;
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Error loading player data: {e.Message}");
            return new PlayerData(); // Return default data if loading fails
        }
    }

    private static int TryConvertToInt(Dictionary<string, Unity.Services.CloudSave.Models.Item> data, string key, int defaultValue)
    {
        if (data.ContainsKey(key) && data[key]?.Value != null)
        {
            try
            {
                // Attempt to convert to long first (since Cloud Save might store integers as long)
                if (data[key].Value is Newtonsoft.Json.Linq.JValue jValue)
                {
                    if (jValue.Type == Newtonsoft.Json.Linq.JTokenType.Integer)
                    {
                        return (int)jValue.Value<long>(); // Convert safely
                    }
                }

                // Fallback to parsing from string
                if (int.TryParse(data[key].Value.ToString(), out int intValue))
                    return intValue;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"TryConvertToInt: Failed to convert '{key}' - {ex.Message}");
            }
        }

        return defaultValue;
    }

    // Reset player data (if needed)
    public static async Task<bool> ResetPlayerData()
    {
        try
        {
            await CloudSaveService.Instance.Data.Player.DeleteAllAsync();
            Debug.Log("✅ Player data reset successfully.");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Error resetting player data: {e.Message}");
            return false;
        }
    }

    #endregion
}

// Class to store player data
[Serializable]
public class PlayerData
{
    public AuthenticationType AuthenticationType;
    public string PlayerName;
    public int Level;
    public int ExperiencePoints;
    public int Currency;
    public int GamesWon;
    public int GamesLost;
}
