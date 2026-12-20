using System;
using System.Collections.Generic;

/// <summary>
/// Causal depth-first inspection of every octree node in every time slice.
/// Slice order is the causal order. Child order is octant 0 through 7.
/// </summary>
public static class SpatialGenerator4DRulesWalk
{
    public struct Visit
    {
        public int slice;
        public string path;
        public float tStart;
        public float tEnd;
        public int objectCount;
    }

    public static int InspectCausal(SpatialGenerator4D generator, Action<Visit> visitor)
    {
        if (generator == null)
            return 0;
        int count = Math.Max(1, generator.sliceCount);
        int visited = 0;
        for (int slice = 0; slice < count; slice++)
        {
            generator.SliceIndexToTimeRange(slice, out float tStart, out float tEnd);
            SGOctTree tree = generator.GetSliceTree(tStart);
            if (tree == null)
                continue;
            visited += Walk(tree.GetRoot(), slice, tStart, tEnd, visitor);
        }
        return visited;
    }

    static int Walk(SGOctTree.OctTreeNode node, int slice, float tStart, float tEnd, Action<Visit> visitor)
    {
        if (node == null)
            return 0;
        int visited = 1;
        visitor?.Invoke(new Visit
        {
            slice = slice,
            path = "S" + slice + "." + (node.pathId ?? "R"),
            tStart = tStart,
            tEnd = tEnd,
            objectCount = node.objects != null ? node.objects.Count : 0
        });
        if (node.children == null)
            return visited;
        for (int i = 0; i < node.children.Length; i++)
            visited += Walk(node.children[i], slice, tStart, tEnd, visitor);
        return visited;
    }
}
