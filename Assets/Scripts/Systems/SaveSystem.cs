using UnityEngine;
using System.IO;
using System;

[Serializable]
public class SaveData
{
    public string lastBonfireName;
    public float  spawnX, spawnY, spawnZ;
    public int    playerLevel;
    public int    vitality, endurance, strength, dexterity;
    public int    souls;
}

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    SaveData _data = new();

    // Cached last bonfire transform
    BonfireCheckpoint _lastBonfire;

    void Awake()
    {
        if (Instance) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    public void SaveCheckpoint(string name, Vector3 pos)
    {
        _data.lastBonfireName = name;
        _data.spawnX = pos.x;
        _data.spawnY = pos.y;
        _data.spawnZ = pos.z;
        Write();
    }

    public void SavePlayer(PlayerStats p)
    {
        _data.playerLevel  = p.level;
        _data.vitality     = p.vitality;
        _data.endurance    = p.endurance;
        _data.strength     = p.strength;
        _data.dexterity    = p.dexterity;
        Write();
    }

    public BonfireCheckpoint GetLastBonfire()
    {
        if (_lastBonfire) return _lastBonfire;

        // Find bonfire by name in the scene
        var all = FindObjectsOfType<BonfireCheckpoint>();
        foreach (var b in all)
            if (b.bonfireName == _data.lastBonfireName) { _lastBonfire = b; return b; }

        // If none found but we have position, return any lit bonfire
        if (all.Length > 0) return all[0];
        return null;
    }

    public SaveData GetData() => _data;

    void Write()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(_data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Save] Failed: {e.Message}");
        }
    }

    void Load()
    {
        if (!File.Exists(SavePath)) return;
        try
        {
            _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch
        {
            _data = new SaveData();
        }
    }

    public void DeleteSave()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
        _data = new SaveData();
    }
}
