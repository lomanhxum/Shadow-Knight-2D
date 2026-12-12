using System;
using System.IO;
using UnityEngine;

namespace ActionAdventure2D.Core
{
    public static class SaveSystem
    {
        private const string FileName = "save_data.json";
        private const string WebGLPrefsKey = "ActionAdventure2D_SaveJson";

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static PlayerSaveData Load()
        {
            try
            {
                string json = null;

                if (Application.platform == RuntimePlatform.WebGLPlayer)
                {
                    if (PlayerPrefs.HasKey(WebGLPrefsKey))
                    {
                        json = PlayerPrefs.GetString(WebGLPrefsKey);
                    }
                }
                else if (File.Exists(SaveFilePath))
                {
                    json = File.ReadAllText(SaveFilePath);
                }

                if (!string.IsNullOrEmpty(json))
                {
                    PlayerSaveData loaded = JsonUtility.FromJson<PlayerSaveData>(json);
                    if (loaded != null)
                    {
                        loaded.hpLevel = Mathf.Max(1, loaded.hpLevel);
                        loaded.attackLevel = Mathf.Max(1, loaded.attackLevel);
                        loaded.skillLevel = Mathf.Max(1, loaded.skillLevel);
                        loaded.unlockedLevel = Mathf.Clamp(loaded.unlockedLevel, 1, 3);
                        loaded.EnsureLevelRecords();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Khong doc duoc save, khoi tao mac dinh. Ly do: {ex.Message}");
            }

            return PlayerSaveData.CreateDefault();
        }

        public static void Save(PlayerSaveData data)
        {
            if (data == null) return;

            try
            {
                data.EnsureLevelRecords();
                string json = JsonUtility.ToJson(data, true);

                if (Application.platform == RuntimePlatform.WebGLPlayer)
                {
                    PlayerPrefs.SetString(WebGLPrefsKey, json);
                    PlayerPrefs.Save();
                }
                else
                {
                    string dir = Path.GetDirectoryName(SaveFilePath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    File.WriteAllText(SaveFilePath, json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Loi luu JSON: {ex.Message}");
            }
        }

        public static PlayerSaveData ResetSave()
        {
            try
            {
                if (Application.platform == RuntimePlatform.WebGLPlayer)
                {
                    PlayerPrefs.DeleteKey(WebGLPrefsKey);
                    PlayerPrefs.Save();
                }
                else if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Loi xoa save: {ex.Message}");
            }

            PlayerSaveData fresh = PlayerSaveData.CreateDefault();
            Save(fresh);
            return fresh;
        }
    }
}
