using System.Collections.Generic;
using UnityEngine;

// QuadTree data structure for 2D spatial partitioning
// Each leaf has 4 sections: upper-right, top-left, bottom-left, lower-right
public class SGQuadTree
{
    public enum Quadrant
    {
        UpperRight,  // y > 0.5 && x > 0.5
        TopLeft,     // y > 0.5 && x < 0.5
        BottomLeft,  // y < 0.5 && x < 0.5
        LowerRight   // y < 0.5 && x > 0.5
    }
    
    public class QuadTreeNode
    {
        public Bounds bounds;
        public List<GameObject> objects = new List<GameObject>();
        public List<object> objectBehaviorTreeProperties = new List<object>();
        public Dictionary<GameObject, string> instanceIds = new Dictionary<GameObject, string>();
        public List<string> activeInstanceList = new List<string>();
        public QuadTreeNode[] children;
        public bool isLeaf = true;
        /// <summary>Stable causality leaf ID (path-based, e.g. "R.2.1"). Only meaningful when isLeaf. Used for export/import compatibility.</summary>
        public string pathId = "R";

        public QuadTreeNode(Bounds bounds) : this(bounds, "R") { }
        public QuadTreeNode(Bounds bounds, string pathId)
        {
            this.bounds = bounds;
            this.pathId = pathId ?? "R";
        }
        /// <summary>Returns stable leaf ID for causality recording. Format: "Q" + quadrant path (e.g. "Q2.1.3").</summary>
        public string LeafId => isLeaf ? ("Q" + (pathId.StartsWith("R.") ? pathId.Substring(2) : (pathId == "R" ? "0" : pathId))) : null;
    }
    
    private QuadTreeNode root;
    private int maxObjectsPerNode;
    private int maxDepth;
    private float minCellSize;
    
    public SGQuadTree(Bounds bounds, int maxObjectsPerNode = 4, int maxDepth = 8, float minCellSize = 0f)
    {
        root = new QuadTreeNode(bounds);
        this.maxObjectsPerNode = Mathf.Max(1, maxObjectsPerNode);
        this.maxDepth = Mathf.Max(0, maxDepth);
        this.minCellSize = Mathf.Max(0f, minCellSize);
    }
    
    public void Insert(Bounds objectBounds, GameObject obj, object behaviorTreeProperties)
    {
        InsertRecursive(root, objectBounds, obj, behaviorTreeProperties, 0);
    }
    
    private void InsertRecursive(QuadTreeNode node, Bounds objectBounds, GameObject obj, object behaviorTreeProperties, int depth)
    {
        if (!node.bounds.Intersects(objectBounds))
        {
            return;
        }
        
        if (node.isLeaf)
        {
            node.objects.Add(obj);
            node.objectBehaviorTreeProperties.Add(behaviorTreeProperties);
            
            // Subdivide only if over bucket size, under max depth, and child size respects minCellSize
            if (node.objects.Count > MaskedMaxObjects() && depth < maxDepth && ShouldSubdivide(node))
            {
                Subdivide(node, depth);
            }
        }
        else
        {
            // Insert into children
            for (int i = 0; i < node.children.Length; i++)
            {
                InsertRecursive(node.children[i], objectBounds, obj, behaviorTreeProperties, depth + 1);
            }
        }
    }
    
    /// <summary>True if child half-size meets minCellSize (when set) so we respect partition/bucket size.</summary>
    private bool ShouldSubdivide(QuadTreeNode node)
    {
        if (minCellSize <= 0f)
            return true;
        Vector3 halfSize = node.bounds.size * 0.5f;
        return halfSize.x >= minCellSize && halfSize.y >= minCellSize;
    }
    
    private void Subdivide(QuadTreeNode node, int depth)
    {
        if (node.isLeaf && node.objects.Count > MaskedMaxObjects() && depth < maxDepth && ShouldSubdivide(node))
        {
            node.isLeaf = false;
            node.children = new QuadTreeNode[4];
            
            Vector3 center = node.bounds.center;
            Vector3 size = node.bounds.size * 0.5f;
            string parentPath = node.pathId ?? "R";
            // Create 4 children with path-based causality leaf IDs
            node.children[(int)Quadrant.UpperRight] = new QuadTreeNode(new Bounds(
                new Vector3(center.x + size.x * 0.5f, center.y + size.y * 0.5f, center.z),
                new Vector3(size.x, size.y, node.bounds.size.z)), parentPath + ".0");
            node.children[(int)Quadrant.TopLeft] = new QuadTreeNode(new Bounds(
                new Vector3(center.x - size.x * 0.5f, center.y + size.y * 0.5f, center.z),
                new Vector3(size.x, size.y, node.bounds.size.z)), parentPath + ".1");
            node.children[(int)Quadrant.BottomLeft] = new QuadTreeNode(new Bounds(
                new Vector3(center.x - size.x * 0.5f, center.y - size.y * 0.5f, center.z),
                new Vector3(size.x, size.y, node.bounds.size.z)), parentPath + ".2");
            node.children[(int)Quadrant.LowerRight] = new QuadTreeNode(new Bounds(
                new Vector3(center.x + size.x * 0.5f, center.y - size.y * 0.5f, center.z),
                new Vector3(size.x, size.y, node.bounds.size.z)), parentPath + ".3");
            
            // Redistribute objects
            List<GameObject> objectsToRedistribute = new List<GameObject>(node.objects);
            List<object> propertiesToRedistribute = new List<object>(node.objectBehaviorTreeProperties);
            
            node.objects.Clear();
            node.objectBehaviorTreeProperties.Clear();
            
            for (int i = 0; i < objectsToRedistribute.Count; i++)
            {
                Bounds objBounds = GetGameObjectBounds(objectsToRedistribute[i]);
                InsertRecursive(node, objBounds, objectsToRedistribute[i], propertiesToRedistribute[i], depth);
            }
        }
    }
    
    /// <summary>Drop entries whose world bounds sit entirely inside <paramref name="box"/>.</summary>
    public int RemoveInside(Bounds box)
    {
        return root == null ? 0 : RemoveInsideRecursive(root, box);
    }

    int RemoveInsideRecursive(QuadTreeNode node, Bounds box)
    {
        if (node == null || !node.bounds.Intersects(box))
            return 0;
        int removed = 0;
        if (node.isLeaf)
        {
            for (int i = node.objects.Count - 1; i >= 0; i--)
            {
                GameObject obj = node.objects[i];
                if (obj == null)
                    continue;
                if (!StrictlyInside(box, GetGameObjectBounds(obj)))
                    continue;
                node.objects.RemoveAt(i);
                if (i < node.objectBehaviorTreeProperties.Count)
                    node.objectBehaviorTreeProperties.RemoveAt(i);
                removed++;
            }
            return removed;
        }
        if (node.children == null)
            return 0;
        for (int i = 0; i < node.children.Length; i++)
            removed += RemoveInsideRecursive(node.children[i], box);
        return removed;
    }

    static bool StrictlyInside(Bounds outer, Bounds inner)
    {
        return outer.Contains(inner.min) && outer.Contains(inner.max);
    }

    public List<GameObject> Search(Bounds searchBounds)
    {
        List<GameObject> results = new List<GameObject>();
        SearchRecursive(root, searchBounds, results, null);
        return FilterByInstanceMask(results);
    }

    public List<GameObject> FilterByInstanceMask(List<GameObject> results)
    {
        GameInstanceStore store = GameInstanceStore.Instance;
        if (store == null || results == null)
            return results ?? new List<GameObject>();
        return store.FilterSearch(results, go =>
        {
            string id;
            return root != null && TryFindInstance(root, go, out id) ? id : null;
        });
    }

    static bool TryFindInstance(QuadTreeNode node, GameObject go, out string instanceId)
    {
        instanceId = null;
        if (node == null || go == null)
            return false;
        if (node.instanceIds != null && node.instanceIds.TryGetValue(go, out instanceId))
            return true;
        if (node.children == null)
            return false;
        for (int i = 0; i < node.children.Length; i++)
        {
            if (TryFindInstance(node.children[i], go, out instanceId))
                return true;
        }
        return false;
    }

    int MaskedMaxObjects()
    {
        GameInstanceStore store = GameInstanceStore.Instance;
        return store != null ? Mathf.Max(1, store.AllotmentForMask(maxObjectsPerNode)) : maxObjectsPerNode;
    }

    /// <summary>Search and optionally collect stable causality leaf IDs for each result. leafIds can be null to skip.</summary>
    public void SearchWithLeafIds(Bounds searchBounds, List<GameObject> results, List<string> leafIds)
    {
        results?.Clear();
        leafIds?.Clear();
        if (results == null) return;
        SearchRecursive(root, searchBounds, results, leafIds);
        List<GameObject> kept = FilterByInstanceMask(results);
        if (leafIds != null)
        {
            var keptIds = new List<string>();
            for (int i = 0; i < results.Count; i++)
            {
                if (kept.Contains(results[i]))
                    keptIds.Add(i < leafIds.Count ? leafIds[i] : null);
            }
            leafIds.Clear();
            leafIds.AddRange(keptIds);
        }
        if (!ReferenceEquals(kept, results))
        {
            results.Clear();
            results.AddRange(kept);
        }
    }

    private void SearchRecursive(QuadTreeNode node, Bounds searchBounds, List<GameObject> results, List<string> leafIds)
    {
        if (!node.bounds.Intersects(searchBounds))
        {
            return;
        }
        
        if (node.isLeaf)
        {
            string lid = node.LeafId;
            foreach (GameObject obj in node.objects)
            {
                Bounds objBounds = GetGameObjectBounds(obj);
                if (objBounds.Intersects(searchBounds))
                {
                    results.Add(obj);
                    leafIds?.Add(lid);
                }
            }
        }
        else
        {
            for (int i = 0; i < node.children.Length; i++)
            {
                SearchRecursive(node.children[i], searchBounds, results, leafIds);
            }
        }
    }
    
    public bool Intersects(Bounds bounds)
    {
        return root.bounds.Intersects(bounds);
    }
    
    public void Clear()
    {
        root = new QuadTreeNode(root.bounds);
    }
    
    public List<GameObject> GetAllObjects()
    {
        List<GameObject> allObjects = new List<GameObject>();
        GetAllObjectsRecursive(root, allObjects);
        return allObjects;
    }
    
    private void GetAllObjectsRecursive(QuadTreeNode node, List<GameObject> results)
    {
        if (node.isLeaf)
        {
            results.AddRange(node.objects);
        }
        else
        {
            for (int i = 0; i < node.children.Length; i++)
            {
                GetAllObjectsRecursive(node.children[i], results);
            }
        }
    }
    
    public QuadTreeNode GetRoot()
    {
        return root;
    }
    
    private Bounds GetGameObjectBounds(GameObject obj)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            return renderer.bounds;
        }
        
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null)
        {
            return collider.bounds;
        }
        
        RectTransform rectTransform = obj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            Bounds bounds = new Bounds(corners[0], Vector3.zero);
            for (int i = 1; i < corners.Length; i++)
            {
                bounds.Encapsulate(corners[i]);
            }
            return bounds;
        }
        
        return new Bounds(obj.transform.position, Vector3.one);
    }
}
