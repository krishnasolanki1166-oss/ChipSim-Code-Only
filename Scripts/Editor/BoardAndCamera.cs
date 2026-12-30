using System.Collections.Generic;
using UnityEngine;

// ═══════════════════════════════════════════════════════════════════════
// BOARD MANAGER — silicon green grid, Alt+Scroll to resize
// ═══════════════════════════════════════════════════════════════════════
public class BoardManager : MonoBehaviour
{
    [Header("Tile")]
    public GameObject tilePrefab;
    public float      tileSize       = 1f;
    public int        minDimension   = 4;
    public int        maxDimension   = 20;

    [Header("Colors")]
    public Color tileA      = new Color(0.086f,0.353f,0.176f);
    public Color tileB      = new Color(0.075f,0.306f,0.149f);
    public Color highlight  = new Color(0.4f,0.8f,0.4f,0.5f);

    [Header("Scroll")] public float scrollSens = 0.3f;

    private Vector2Int                             _size;
    private readonly List<GameObject>              _tiles   = new();
    private readonly Dictionary<Vector2Int,GameObject> _map = new();
    private float _scrollAccum;

    public void Initialize(Vector2Int size) { _size=size; Rebuild(); }

    void Rebuild()
    {
        foreach (var t in _tiles) if(t) Destroy(t);
        _tiles.Clear(); _map.Clear();
        for(int x=0;x<_size.x;x++) for(int z=0;z<_size.y;z++)
        {
            var tile=Instantiate(tilePrefab,GridToWorld(new(x,z)),Quaternion.identity,transform);
            tile.name=$"Tile_{x}_{z}";
            var r=tile.GetComponent<Renderer>();
            if(r) r.material.color=((x+z)%2==0)?tileA:tileB;
            _tiles.Add(tile); _map[new(x,z)]=tile;
        }
        CentreBoard();
    }

    void CentreBoard()
    {
        transform.position=new Vector3(-(_size.x*tileSize)*0.5f+tileSize*0.5f, 0,
                                       -(_size.y*tileSize)*0.5f+tileSize*0.5f);
    }

    void Update()
    {
        if (!Input.GetKey(KeyCode.LeftAlt)) return;
        _scrollAccum += Input.GetAxis("Mouse ScrollWheel");
        if (_scrollAccum>scrollSens)       { _scrollAccum=0; Resize(1); }
        else if(_scrollAccum<-scrollSens)  { _scrollAccum=0; Resize(-1); }
    }

    void Resize(int d)
    {
        int nx=Mathf.Clamp(_size.x+d,minDimension,maxDimension);
        int ny=Mathf.Clamp(_size.y+d,minDimension,maxDimension);
        if(nx==_size.x&&ny==_size.y)return;
        _size=new(nx,ny);
        EditorManager.Instance.CurrentProject.boardSize=_size;
        Rebuild();
    }

    public Vector3    GridToWorld(Vector2Int c) => transform.position+new Vector3(c.x*tileSize,0,c.y*tileSize);
    public Vector3    SnapToGrid(Vector3 wp)
    {
        Vector3 l=wp-transform.position;
        int x=Mathf.Clamp(Mathf.RoundToInt(l.x/tileSize),0,_size.x-1);
        int z=Mathf.Clamp(Mathf.RoundToInt(l.z/tileSize),0,_size.y-1);
        return GridToWorld(new(x,z));
    }
    public Vector2Int WorldToGrid(Vector3 wp)
    {
        Vector3 l=wp-transform.position;
        return new(Mathf.Clamp(Mathf.RoundToInt(l.x/tileSize),0,_size.x-1),
                   Mathf.Clamp(Mathf.RoundToInt(l.z/tileSize),0,_size.y-1));
    }
    public bool       IsOnBoard(Vector3 wp) => _map.ContainsKey(WorldToGrid(wp));
    public Vector2Int BoardSize => _size;

    public void HighlightTile(Vector2Int c, bool on)
    {
        if(!_map.TryGetValue(c,out var t))return;
        var r=t.GetComponent<Renderer>(); if(!r)return;
        r.material.color=on?highlight:((c.x+c.y)%2==0?tileA:tileB);
    }
}

// ═══════════════════════════════════════════════════════════════════════
// EDITOR CAMERA — orbit (RMB), pan (MMB), zoom (scroll)
// ═══════════════════════════════════════════════════════════════════════
public class EditorCameraController : MonoBehaviour
{
    [Header("Orbit")]  public float orbitSpeed=200f, minPitch=10f, maxPitch=85f;
    [Header("Zoom")]   public float zoomSpeed=5f, minZoom=3f, maxZoom=40f;
    [Header("Pan")]    public float panSpeed=0.5f;
    [Header("Start")]  public float initDist=15f, initPitch=55f, initYaw=45f;

    Transform _pivot; float _dist, _pitch, _yaw;

    void Awake()
    {
        _pivot=new GameObject("CamPivot").transform;
        _dist=initDist; _pitch=initPitch; _yaw=initYaw;
        Apply();
    }

    void Update()
    {
        if(Input.GetKey(KeyCode.LeftAlt))return;
        if(Input.GetMouseButton(1)){_yaw+=Input.GetAxis("Mouse X")*orbitSpeed*Time.deltaTime;_pitch-=Input.GetAxis("Mouse Y")*orbitSpeed*Time.deltaTime;_pitch=Mathf.Clamp(_pitch,minPitch,maxPitch);Apply();}
        float s=Input.GetAxis("Mouse ScrollWheel");
        if(Mathf.Abs(s)>0.001f){_dist=Mathf.Clamp(_dist-s*zoomSpeed,minZoom,maxZoom);Apply();}
        if(Input.GetMouseButton(2)){_pivot.position+=transform.right*(-Input.GetAxis("Mouse X")*panSpeed)+transform.up*(-Input.GetAxis("Mouse Y")*panSpeed);Apply();}
    }

    void Apply(){Quaternion r=Quaternion.Euler(_pitch,_yaw,0);transform.position=_pivot.position+r*new Vector3(0,0,-_dist);transform.LookAt(_pivot.position);}
    public void FocusOn(Vector3 p){_pivot.position=p;Apply();}
}

// ═══════════════════════════════════════════════════════════════════════
// SELECTION MANAGER
// ═══════════════════════════════════════════════════════════════════════
public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }
    public ChipComponentController SelectedComponent { get; private set; }
    public ComponentToolbar componentToolbar;
    public Camera editorCamera;

    void Awake(){if(Instance!=null){Destroy(gameObject);return;}Instance=this;}

    public void Select(ChipComponentController c)
    {
        if(SelectedComponent==c)return;
        DeselectAll();
        SelectedComponent=c; c.SetSelected(true);
        componentToolbar.Show(c);
        EditorManager.Instance.editorUI.ShowComponentProperties(c);
    }

    public void DeselectAll()
    {
        if(SelectedComponent!=null){SelectedComponent.SetSelected(false);SelectedComponent=null;}
        componentToolbar.Hide();
        EditorManager.Instance.editorUI.HideComponentProperties();
    }

    void Update()
    {
        if(Input.GetMouseButtonDown(0)&&SelectedComponent!=null)
        {
            Ray r=editorCamera.ScreenPointToRay(Input.mousePosition);
            if(!Physics.Raycast(r,out _,200f))DeselectAll();
        }
    }
}
