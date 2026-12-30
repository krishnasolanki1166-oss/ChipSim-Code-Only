using System;
using System.Collections.Generic;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════════
// USER SESSION
// ═══════════════════════════════════════════════════════════════════════
[Serializable]
public class UserSession
{
    public string userId;
    public string username;
    public string email;
    public string authToken;
    public bool   isLoggedIn;

    private const string PREFS_KEY = "sm_session";
    public static UserSession Current { get; private set; }

    public static void Login(string userId, string username, string email, string token)
    {
        Current = new UserSession { userId=userId, username=username, email=email, authToken=token, isLoggedIn=true };
        PlayerPrefs.SetString(PREFS_KEY, JsonUtility.ToJson(Current));
        PlayerPrefs.Save();
    }

    public static void Logout()
    {
        Current = null;
        PlayerPrefs.DeleteKey(PREFS_KEY);
        PlayerPrefs.Save();
    }

    public static bool TryAutoLogin()
    {
        string json = PlayerPrefs.GetString(PREFS_KEY, "");
        if (string.IsNullOrEmpty(json)) return false;
        try { Current = JsonUtility.FromJson<UserSession>(json); return Current?.isLoggedIn == true; }
        catch { return false; }
    }
}

// ═══════════════════════════════════════════════════════════════════════
// CHIP PROJECT DATA MODEL
// ═══════════════════════════════════════════════════════════════════════
public enum ChipTemplate { Blank, CPU, Memory, GPU, IoT, Neural, Custom }

[Serializable]
public class ChipProject
{
    public string projectId;
    public string projectName;
    public ChipTemplate template;
    public List<ChipComponentData>  components  = new List<ChipComponentData>();
    public List<ChipConnectionData> connections = new List<ChipConnectionData>();
    public Vector2Int boardSize = new Vector2Int(10,10);

    public ChipProject(string name, ChipTemplate t)
    {
        projectId   = Guid.NewGuid().ToString();
        projectName = name;
        template    = t;
    }

    public ChipComponentData AddComponent(string prefabId, Vector3 pos, Quaternion rot)
    {
        var d = new ChipComponentData { instanceId=Guid.NewGuid().ToString(), prefabId=prefabId,
            position=new SV3(pos), rotation=new SQ(rot) };
        components.Add(d);
        return d;
    }

    public void RemoveComponent(string id)
    {
        components.RemoveAll(c => c.instanceId == id);
        connections.RemoveAll(c => c.fromId == id || c.toId == id);
    }

    public ChipConnectionData AddConnection(string fromId, string fp, string toId, string tp)
    {
        var c = new ChipConnectionData { connectionId=Guid.NewGuid().ToString(),
            fromId=fromId, fromPort=fp, toId=toId, toPort=tp };
        connections.Add(c);
        return c;
    }
}

[Serializable] public class ChipComponentData
{
    public string instanceId, prefabId, label;
    public SV3    position;
    public SQ     rotation;
    public bool   isLocked;
}

[Serializable] public class ChipConnectionData
{
    public string connectionId, fromId, fromPort, toId, toPort;
    public float  congestion, signalDelay;
}

[Serializable] public struct SV3
{
    public float x,y,z;
    public SV3(Vector3 v){x=v.x;y=v.y;z=v.z;}
    public Vector3 V() => new Vector3(x,y,z);
}

[Serializable] public struct SQ
{
    public float x,y,z,w;
    public SQ(Quaternion q){x=q.x;y=q.y;z=q.z;w=q.w;}
    public Quaternion Q() => new Quaternion(x,y,z,w);
}

// ═══════════════════════════════════════════════════════════════════════
// EDITOR CONTEXT  (scene-to-scene data passing)
// ═══════════════════════════════════════════════════════════════════════
public static class EditorContext
{
    public static TemplateData SelectedTemplate;
    public static ChipProject  CurrentProject;
}

[Serializable] public class TemplateData
{
    public string displayName, description, iconKey;
    public ChipTemplate template;
    public TemplateData(string n, string d, ChipTemplate t, string icon)
    { displayName=n; description=d; template=t; iconKey=icon; }
}
