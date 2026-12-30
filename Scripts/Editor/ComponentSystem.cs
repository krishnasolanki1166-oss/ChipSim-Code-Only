using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

// ═══════════════════════════════════════════════════════════════════════
// COMPONENT PLACER — drag prefabs from palette onto silicon board
// ═══════════════════════════════════════════════════════════════════════
public class ComponentPlacer : MonoBehaviour
{
    [Header("References")]
    public BoardManager  boardManager;
    public Camera        editorCamera;
    public LayerMask     boardLayerMask;
    [Header("Ghost")]
    public Material ghostValid;
    public Material ghostInvalid;
    public float    ghostYOffset = 0.05f;

    string     _pendingId;
    GameObject _ghost;
    bool       _placing, _valid;

    readonly Dictionary<string,GameObject> _placed = new();

    public void BeginPlacement(string id)
    {
        CancelPlacement(); _pendingId=id; _placing=true;
        var pfb=EditorManager.Instance.componentRegistry.LoadPrefab(id);
        if(!pfb){Debug.LogWarning($"Prefab missing: {id}");_placing=false;return;}
        _ghost=Instantiate(pfb); SetMats(_ghost,ghostValid); SetCols(_ghost,false);
    }

    public void CancelPlacement(){_placing=false;_pendingId=null;if(_ghost)Destroy(_ghost);_ghost=null;}

    public GameObject SpawnFromData(ChipComponentData data)
    {
        var pfb=EditorManager.Instance.componentRegistry.LoadPrefab(data.prefabId); if(!pfb)return null;
        var go=Instantiate(pfb,data.position.V(),data.rotation.Q());
        go.name=data.prefabId+"_"+data.instanceId.Substring(0,6);
        var ctrl=go.GetComponent<ChipComponentController>()??go.AddComponent<ChipComponentController>();
        ctrl.Initialize(data); _placed[data.instanceId]=go; return go;
    }

    public GameObject GetObject(string id)=>_placed.TryGetValue(id,out var g)?g:null;

    public void RemoveObject(string id)
    {
        if(_placed.TryGetValue(id,out var go)){Destroy(go);_placed.Remove(id);}
        EditorManager.Instance.CurrentProject.RemoveComponent(id);
    }

    void Update()
    {
        if(!_placing)return;
        Ray ray=editorCamera.ScreenPointToRay(Input.mousePosition);
        if(Physics.Raycast(ray,out RaycastHit hit,200f,boardLayerMask))
        {
            _ghost.transform.position=boardManager.SnapToGrid(hit.point)+Vector3.up*ghostYOffset;
            _valid=true; SetMats(_ghost,ghostValid);
        }
        else{_valid=false;SetMats(_ghost,ghostInvalid);}

        if(Input.GetMouseButtonDown(0)&&_valid) Place();
        if(Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.Escape)) CancelPlacement();
    }

    void Place()
    {
        var data=EditorManager.Instance.CurrentProject.AddComponent(_pendingId,_ghost.transform.position,_ghost.transform.rotation);
        Destroy(_ghost); _ghost=null;
        var pfb=EditorManager.Instance.componentRegistry.LoadPrefab(_pendingId);
        var go=Instantiate(pfb,data.position.V(),data.rotation.Q());
        go.name=_pendingId+"_"+data.instanceId.Substring(0,6);
        var ctrl=go.GetComponent<ChipComponentController>()??go.AddComponent<ChipComponentController>();
        ctrl.Initialize(data); _placed[data.instanceId]=go;
        if(!Input.GetKey(KeyCode.LeftShift)){_placing=false;_pendingId=null;}
        else BeginPlacement(_pendingId);
    }

    void SetMats(GameObject go,Material m){foreach(var r in go.GetComponentsInChildren<Renderer>())r.material=m;}
    void SetCols(GameObject go,bool on){foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=on;}
}

// ═══════════════════════════════════════════════════════════════════════
// CHIP COMPONENT CONTROLLER
// ═══════════════════════════════════════════════════════════════════════
[RequireComponent(typeof(Collider))]
public class ChipComponentController : MonoBehaviour
{
    public ChipComponentData Data { get; private set; }
    public bool IsLocked => Data!=null&&Data.isLocked;

    public Material normalMat, selectedMat, lockedMat;
    Renderer[] _renderers; bool _selected;

    public void Initialize(ChipComponentData d){Data=d;_renderers=GetComponentsInChildren<Renderer>();Refresh();}

    void OnMouseDown() => SelectionManager.Instance.Select(this);
    void OnMouseEnter(){if(!_selected&&!IsLocked)Tint(new(1,1,1,0.9f));}
    void OnMouseExit(){if(!_selected)Refresh();}

    public void SetSelected(bool s){_selected=s;Refresh();}

    void Refresh()
    {
        if(_renderers==null)return;
        var m=_selected?selectedMat:IsLocked?lockedMat:normalMat;
        if(m)foreach(var r in _renderers)r.material=m;
    }
    void Tint(Color c){foreach(var r in _renderers)r.material.color=c;}

    public void Lock(){if(Data==null)return;Data.isLocked=!Data.isLocked;Refresh();}
    public void Delete(){if(IsLocked)return;SelectionManager.Instance.DeselectAll();EditorManager.Instance.componentPlacer.RemoveObject(Data.instanceId);EditorManager.Instance.connectionManager.RemoveConnectionsFor(Data.instanceId);}
    public void Rotate(float deg=90){if(IsLocked)return;transform.Rotate(Vector3.up,deg,Space.World);if(Data!=null)Data.rotation=new SQ(transform.rotation);}

    public ChipComponentController Clone()
    {
        if(Data==null)return null;
        var d=EditorManager.Instance.CurrentProject.AddComponent(Data.prefabId,transform.position+new Vector3(1,0,1),transform.rotation);
        d.label=Data.label+"(copy)";
        var go=EditorManager.Instance.componentPlacer.SpawnFromData(d);
        return go?.GetComponent<ChipComponentController>();
    }

    public Vector3 GetPortWorld(int idx)
    {
        var t=transform.Find("Port_"+idx); if(t)return t.position;
        float angle=(360f/Mathf.Max(1,4))*idx;
        return transform.position+new Vector3(Mathf.Cos(angle*Mathf.Deg2Rad)*0.5f,0,Mathf.Sin(angle*Mathf.Deg2Rad)*0.5f);
    }

    void Update(){if(Data!=null)Data.position=new SV3(transform.position);}
}

// ═══════════════════════════════════════════════════════════════════════
// COMPONENT TOOLBAR — world-space floating UI
// Lock(below-left) | Delete(below-mid) | Rotate(below-right)  Clone(above)
// ═══════════════════════════════════════════════════════════════════════
public class ComponentToolbar : MonoBehaviour
{
    [Header("Below buttons")]
    public Button lockBtn, deleteBtn, rotateBtn;
    public Image  lockIcon;
    public Sprite lockSprite, unlockSprite;

    [Header("Above button")]
    public Button cloneBtn;

    [Header("Tooltip")]
    public TextMeshProUGUI tooltipText;

    [Header("Offsets")]
    public float belowY=-1.2f, aboveY=1.2f;
    public Camera editorCamera;

    Canvas _canvas; ChipComponentController _target;
    RectTransform _belowGroup, _aboveGroup;

    void Awake()
    {
        _canvas=GetComponent<Canvas>(); if(_canvas)_canvas.worldCamera=editorCamera;
        lockBtn?.onClick.AddListener(OnLock); deleteBtn?.onClick.AddListener(OnDelete);
        rotateBtn?.onClick.AddListener(OnRotate); cloneBtn?.onClick.AddListener(OnClone);
        _belowGroup=lockBtn?.transform.parent as RectTransform;
        _aboveGroup=cloneBtn?.transform.parent as RectTransform;
        Hide();
    }

    public void Show(ChipComponentController c){_target=c;gameObject.SetActive(true);RefreshLock();Position();}
    public void Hide(){_target=null;gameObject.SetActive(false);}

    void LateUpdate(){if(_target==null)return;Position();Face();}

    void Position()
    {
        if(_target==null)return;
        transform.position=_target.transform.position;
        if(_belowGroup)_belowGroup.localPosition=new(0,belowY,0);
        if(_aboveGroup)_aboveGroup.localPosition=new(0,aboveY,0);
    }

    void Face(){if(editorCamera)transform.rotation=Quaternion.LookRotation(transform.position-editorCamera.transform.position);}

    void OnLock(){if(_target==null)return;_target.Lock();RefreshLock();Tip(_target.IsLocked?"Locked":"Unlocked");}
    void OnDelete(){if(_target==null)return;if(_target.IsLocked){Tip("Unlock first!");return;}_target.Delete();Hide();}
    void OnRotate(){if(_target==null)return;if(_target.IsLocked){Tip("Unlock first!");return;}_target.Rotate(90);Tip("Rotated 90°");}
    void OnClone(){if(_target==null)return;var c=_target.Clone();if(c!=null){SelectionManager.Instance.Select(c);Tip("Cloned!");}}

    void RefreshLock(){if(lockIcon&&_target!=null)lockIcon.sprite=_target.IsLocked?unlockSprite:lockSprite;}
    void Tip(string msg){if(tooltipText){tooltipText.text=msg;StopAllCoroutines();StartCoroutine(ClearTip(1.5f));}}
    System.Collections.IEnumerator ClearTip(float d){yield return new WaitForSeconds(d);if(tooltipText)tooltipText.text="";}
}
