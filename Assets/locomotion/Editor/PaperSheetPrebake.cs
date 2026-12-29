using System.Collections.Generic;
using DestructibleEnvironment;
using UnityEditor;
using UnityEngine;

public static class PaperSheetPrebake
{
    [MenuItem("Window/System Drawer/Civil/Paper Sheet Prebake")]
    public static void PrebakeSelected()
    {
        var sheet = Selection.activeGameObject != null
            ? Selection.activeGameObject.GetComponent<PaperSheet>()
            : null;
        if (sheet == null)
            return;
        Prebake(sheet);
    }

    public static List<int> Prebake(PaperSheet sheet)
    {
        var ids = new List<int>();
        if (sheet == null)
            return ids;
        var filter = sheet.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null)
        {
            ids.Add(0);
            sheet.AssignBakedSections(ids);
            return ids;
        }
        DestructibleTreeBuildResult tree = DestructibleConvexTreeBuilder.BuildFromMesh(mesh, sheet.transform.localToWorldMatrix);
        for (int i = 0; i < tree.Leaves.Count; i++)
            ids.Add(i);
        if (ids.Count == 0)
            ids.Add(0);
        sheet.AssignBakedSections(ids);
        var travel = sheet.GetComponent<PaperTravelAgent>();
        if (travel != null)
            travel.PrebakeSections(ids);
        return ids;
    }
}
