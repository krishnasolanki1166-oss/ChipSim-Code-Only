using System.IO;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════════
// PROJECT SAVE / LOAD  (JSON → persistentDataPath)
// ═══════════════════════════════════════════════════════════════════════
public static class ProjectSaveLoad
{
    static string Dir => Path.Combine(Application.persistentDataPath, "ChipProjects");

    public static void Save(ChipProject p)
    {
        if (p == null) return;
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Path.Combine(Dir, p.projectId + ".json"), JsonUtility.ToJson(p, true));
    }

    public static ChipProject Load(string id)
    {
        string path = Path.Combine(Dir, id + ".json");
        return File.Exists(path) ? JsonUtility.FromJson<ChipProject>(File.ReadAllText(path)) : null;
    }

    public static string[] ListIds()
    {
        Directory.CreateDirectory(Dir);
        var files = Directory.GetFiles(Dir, "*.json");
        var ids   = new string[files.Length];
        for (int i = 0; i < files.Length; i++) ids[i] = Path.GetFileNameWithoutExtension(files[i]);
        return ids;
    }
}

// ═══════════════════════════════════════════════════════════════════════
// SCENE BUILDER  (reconstruct GameObjects from saved project)
// ═══════════════════════════════════════════════════════════════════════
public static class SceneBuilder
{
    public static void RebuildScene(ChipProject project, ComponentRegistry registry, ComponentPlacer placer)
    {
        if (project == null) return;
        foreach (var comp in project.components)
        {
            if (registry.LoadPrefab(comp.prefabId) == null)
            { Debug.LogWarning($"Prefab not found: {comp.prefabId}"); continue; }
            placer.SpawnFromData(comp);
        }
        var cm = EditorManager.Instance.connectionManager;
        foreach (var conn in project.connections) cm.SpawnWireFromData(conn);
        Debug.Log($"SceneBuilder: {project.components.Count} components, {project.connections.Count} connections.");
    }
}
