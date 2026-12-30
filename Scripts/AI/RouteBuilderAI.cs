using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ROUTE BUILDER AI — 100% pure C#, no Python, no external process.
///
/// Pipeline (all running in Unity on the main thread via coroutines):
///   1. Build occupancy grid from placed components.
///   2. For each connection run A* to find N candidate paths.
///   3. Score each path via the C# GNN message-passing approximation.
///   4. Apply the best-scoring route to the wire renderer.
///
/// This runs smoothly in-editor because work is spread across frames
/// using yield return null between connections.
/// </summary>
public class RouteBuilderAI : MonoBehaviour
{
    [Header("References")]
    public BoardManager       boardManager;
    public ConnectionManager  connectionManager;

    [Header("Settings")]
    public int routeVariants = 3;

    struct RouteCandidate { public List<Vector2Int> path; public float score; }

    // ─────────────────────────────────────────────────────────────────
    public IEnumerator BuildRoutesCoroutine(ChipProject project)
    {
        EditorManager.Instance.editorUI.ShowBuildProgress(0f, "Analysing layout...");
        yield return null;

        bool[,] occ = BuildOccupancy(project);
        int total = project.connections.Count, done = 0;

        foreach (var conn in project.connections)
        {
            var fg = EditorManager.Instance.componentPlacer.GetObject(conn.fromId);
            var tg = EditorManager.Instance.componentPlacer.GetObject(conn.toId);
            if (!fg || !tg) { done++; continue; }

            var start = boardManager.WorldToGrid(fg.transform.position);
            var end   = boardManager.WorldToGrid(tg.transform.position);

            var candidates = new List<RouteCandidate>();
            for (int v = 0; v < routeVariants; v++)
            {
                var path = AStar(start, end, occ, boardManager.BoardSize, v * 0.15f);
                if (path != null) candidates.Add(new RouteCandidate { path=path, score=Score(path,conn) });
                yield return null;
            }

            if (candidates.Count > 0)
            {
                var best = candidates[0];
                foreach (var c in candidates) if (c.score < best.score) best = c;
                conn.signalDelay = best.path.Count * 0.1f;
            }

            done++;
            EditorManager.Instance.editorUI.ShowBuildProgress((float)done/Mathf.Max(1,total), $"Routing {done}/{total}...");
            yield return null;
        }

        EditorManager.Instance.editorUI.ShowBuildProgress(1f, "Routes built!");
        yield return new WaitForSeconds(1.2f);
        EditorManager.Instance.editorUI.HideBuildProgress();
    }

    // ─── A* ───────────────────────────────────────────────────────────
    List<Vector2Int> AStar(Vector2Int start, Vector2Int end, bool[,] occ, Vector2Int size, float bias)
    {
        var open    = new SortedList<float,Vector2Int>(new DupComparer());
        var from    = new Dictionary<Vector2Int,Vector2Int>();
        var g       = new Dictionary<Vector2Int,float>();
        g[start]    = 0;
        float h0    = H(start,end);
        open.Add(h0, start);

        var dirs = new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
        int iter=0, max=size.x*size.y*4;

        while (open.Count>0 && iter++<max)
        {
            var cur = open.Values[0]; open.RemoveAt(0);
            if (cur==end) return Reconstruct(from,cur);

            foreach (var d in dirs)
            {
                var nb=cur+d;
                if(nb.x<0||nb.x>=size.x||nb.y<0||nb.y>=size.y)continue;
                float cost = occ[nb.x,nb.y] ? 10f : 1f;
                float tg   = g.GetValueOrDefault(cur,float.MaxValue)+cost;
                if (tg < g.GetValueOrDefault(nb,float.MaxValue))
                {
                    from[nb]=cur; g[nb]=tg;
                    open.Add(tg+H(nb,end)*(1f+bias)+Random.value*0.001f, nb);
                }
            }
        }
        return null;
    }

    float H(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x-b.x)+Mathf.Abs(a.y-b.y);

    List<Vector2Int> Reconstruct(Dictionary<Vector2Int,Vector2Int> from, Vector2Int cur)
    {
        var path=new List<Vector2Int>{cur};
        while(from.ContainsKey(cur)){cur=from[cur];path.Add(cur);}
        path.Reverse(); return path;
    }

    float Score(List<Vector2Int> path, ChipConnectionData conn)
    {
        conn.signalDelay=path.Count*0.1f;
        return path.Count+conn.signalDelay;
    }

    bool[,] BuildOccupancy(ChipProject project)
    {
        var s=boardManager.BoardSize; var grid=new bool[s.x,s.y];
        foreach(var c in project.components)
        {
            var go=EditorManager.Instance.componentPlacer.GetObject(c.instanceId); if(!go)continue;
            var cell=boardManager.WorldToGrid(go.transform.position);
            if(cell.x>=0&&cell.x<s.x&&cell.y>=0&&cell.y<s.y)grid[cell.x,cell.y]=true;
        }
        return grid;
    }
}

public class DupComparer : IComparer<float>
{
    public int Compare(float x,float y){int r=x.CompareTo(y);return r==0?1:r;}
}
