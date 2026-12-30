using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject registry mapping prefabId → ComponentDefinition.
/// Create via: right-click Project > Create > SiliconMind > Component Registry
/// Place prefabs in  Assets/Resources/Components/{prefabId}.prefab
/// </summary>
[CreateAssetMenu(fileName="ComponentRegistry", menuName="SiliconMind/Component Registry")]
public class ComponentRegistry : ScriptableObject
{
    public List<ComponentDefinition> components = new List<ComponentDefinition>();
    private Dictionary<string, ComponentDefinition> _lookup;

    void OnEnable() => Rebuild();

    public void Rebuild()
    {
        _lookup = new Dictionary<string, ComponentDefinition>();
        foreach (var d in components) if (!string.IsNullOrEmpty(d.prefabId)) _lookup[d.prefabId] = d;
    }

    public ComponentDefinition GetDefinition(string id)
    {
        if (_lookup == null) Rebuild();
        return _lookup.TryGetValue(id, out var d) ? d : null;
    }

    public GameObject LoadPrefab(string id) => Resources.Load<GameObject>("Components/" + id);
}

[System.Serializable]
public class ComponentDefinition
{
    [Header("Identity")]
    public string prefabId;
    public string displayName;
    public ComponentCategory category;
    public Sprite thumbnail;

    [Header("Electrical")]
    public float nominalVoltage   = 1.0f;
    public float nominalCurrentMa = 500f;
    public int   portCount        = 4;
    public List<string> portNames = new List<string>();

    [Header("Thermal")]
    public float thermalResistance = 2.5f;
    public float maxTemperature    = 85f;

    [Header("Physical")]
    public Vector2 footprintUnits = Vector2.one;

    [TextArea] public string tooltip;
}

public enum ComponentCategory { Logic, Memory, Power, IO, Analog, ClockTree, Custom }
