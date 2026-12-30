using System.Collections.Generic;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════════
// CONNECTION MANAGER — LineRenderer wires between component ports
// ═══════════════════════════════════════════════════════════════════════
public class ConnectionManager : MonoBehaviour
{
    [Header("Wire")]
    public Material wireMaterial;
    public float    wireWidth        = 0.04f;
    public Color    wireDefault      = new Color(0.9f,0.7f,0.1f);
    public Color    wireCongestion   = new Color(1f,0.2f,0.1f);

    [Header("Caution")]
    public GameObject cautionPrefab;

    bool   _connectMode;
    ChipComponentController _pendingSrc;

    readonly Dictionary<string,WireRenderer>  _wires   = new();
    readonly Dictionary<string,GameObject>    _caution = new();

    // ── Connect mode ──────────────────────────────────────────────────
    public void EnterConnectMode(){_connectMode=true;_pendingSrc=null;}
    public void ExitConnectMode(){_connectMode=false;_pendingSrc=null;}
    public bool IsConnectMode=>_connectMode;

    public void HandleClick(ChipComponentController c)
    {
        if(!_connectMode)return;
        if(_pendingSrc==null){_pendingSrc=c;return;}
        if(_pendingSrc==c){_pendingSrc=null;return;}
        Create(_pendingSrc,c); _pendingSrc=null; ExitConnectMode();
    }

    // ── Create ────────────────────────────────────────────────────────
    void Create(ChipComponentController from, ChipComponentController to)
    {
        foreach(var c in EditorManager.Instance.CurrentProject.connections)
            if(c.fromId==from.Data.instanceId&&c.toId==to.Data.instanceId)return;
        var data=EditorManager.Instance.CurrentProject.AddConnection(from.Data.instanceId,"out",to.Data.instanceId,"in");
        SpawnWire(data,from,to);
    }

    public void SpawnWireFromData(ChipConnectionData data)
    {
        var fg=EditorManager.Instance.componentPlacer.GetObject(data.fromId);
        var tg=EditorManager.Instance.componentPlacer.GetObject(data.toId);
        if(!fg||!tg)return;
        var fc=fg.GetComponent<ChipComponentController>();
        var tc=tg.GetComponent<ChipComponentController>();
        if(fc&&tc) SpawnWire(data,fc,tc);
    }

    void SpawnWire(ChipConnectionData data, ChipComponentController from, ChipComponentController to)
    {
        var go=new GameObject("Wire_"+data.connectionId.Substring(0,6));
        go.transform.SetParent(transform);
        var lr=go.AddComponent<LineRenderer>();
        lr.material=wireMaterial; lr.startWidth=wireWidth; lr.endWidth=wireWidth; lr.positionCount=3; lr.useWorldSpace=true;
        var wr=go.AddComponent<WireRenderer>();
        wr.Init(data,lr,from,to,wireDefault);
        _wires[data.connectionId]=wr;
    }

    public void RemoveConnectionsFor(string id)
    {
        var rm=new List<string>();
        foreach(var kv in _wires) if(kv.Value.FromId==id||kv.Value.ToId==id) rm.Add(kv.Key);
        foreach(var k in rm) DestroyWire(k);
    }

    void DestroyWire(string id)
    {
        if(_wires.TryGetValue(id,out var w)){Destroy(w.gameObject);_wires.Remove(id);}
        if(_caution.TryGetValue(id,out var m)){Destroy(m);_caution.Remove(id);}
    }

    // ── Simulation feedback ───────────────────────────────────────────
    public void SetCongestion(string id, float c)
    {
        if(!_wires.TryGetValue(id,out var w))return;
        w.SetColor(Color.Lerp(wireDefault,wireCongestion,Mathf.Clamp01(c)));
        if(c>0.7f&&!_caution.ContainsKey(id)&&cautionPrefab!=null)
        {
            var m=Instantiate(cautionPrefab,w.MidPoint+Vector3.up*0.3f,Quaternion.identity,transform);
            _caution[id]=m;
        }
        else if(c<=0.7f&&_caution.TryGetValue(id,out var m)){Destroy(m);_caution.Remove(id);}
    }

    public void ClearSimVisuals()
    {
        foreach(var kv in _wires) kv.Value.SetColor(wireDefault);
        foreach(var m in _caution.Values) Destroy(m);
        _caution.Clear();
    }
}

// ─── Wire renderer helper ─────────────────────────────────────────────
public class WireRenderer : MonoBehaviour
{
    ChipConnectionData      _data;
    LineRenderer            _lr;
    ChipComponentController _from,_to;
    public string FromId=>_data?.fromId;
    public string ToId  =>_data?.toId;
    public Vector3 MidPoint=>(_from.transform.position+_to.transform.position)*0.5f;

    public void Init(ChipConnectionData d,LineRenderer lr,ChipComponentController from,ChipComponentController to,Color col)
    {_data=d;_lr=lr;_from=from;_to=to;SetColor(col);}

    void LateUpdate()
    {
        if(!_from||!_to||!_lr)return;
        var s=_from.GetPortWorld(0); var e=_to.GetPortWorld(0);
        _lr.SetPosition(0,s); _lr.SetPosition(1,(s+e)*0.5f+Vector3.up*0.25f); _lr.SetPosition(2,e);
    }

    public void SetColor(Color c){if(_lr){_lr.startColor=c;_lr.endColor=c;}}
}
