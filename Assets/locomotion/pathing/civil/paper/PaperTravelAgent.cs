using System.Collections.Generic;
using UnityEngine;

/// <summary>Fold ribbons, planar path, convex-tree sections, and planar vertex limits.</summary>
[AddComponentMenu("Locomotion/Travel/Paper Travel Agent")]
public sealed class PaperTravelAgent : TravelAgent
{
    public PaperSheet sheet;
    public List<ClothSplinePath> folds = new List<ClothSplinePath>();
    public PlanarSplinePathLocomotion planarPath;
    public List<int> bakedSectionIds = new List<int>();
    public Vector3 planarLimitPoint;
    public Vector3 planarLimitNormal = Vector3.up;
    public Mesh trianglePrimitive;
    public Mesh halfHemispherePrimitive;

    void Awake()
    {
        if (sheet == null)
            sheet = GetComponent<PaperSheet>();
        if (planarPath == null)
            planarPath = GetComponent<PlanarSplinePathLocomotion>() ?? gameObject.AddComponent<PlanarSplinePathLocomotion>();
    }

    public ClothSplinePath AddFold(string pathId, IList<Vector3> points)
    {
        var fold = new ClothSplinePath
        {
            kind = ClothSplineKind.Fold,
            pathId = pathId
        };
        if (points != null)
            fold.controlPoints.AddRange(points);
        folds.Add(fold);
        if (planarPath != null && points != null)
        {
            planarPath.controlPoints.Clear();
            planarPath.controlPoints.AddRange(points);
            planarPath.Rebuild();
        }
        return fold;
    }

    public void PrebakeSections(IList<int> sectionIds)
    {
        bakedSectionIds.Clear();
        if (sectionIds == null)
            return;
        for (int i = 0; i < sectionIds.Count; i++)
            bakedSectionIds.Add(sectionIds[i]);
        if (sheet != null)
            sheet.AssignBakedSections(bakedSectionIds);
    }

    public void PrebakeFromMesh(Mesh mesh)
    {
        bakedSectionIds.Clear();
        if (mesh == null)
            return;
        int tris = mesh.triangles != null ? mesh.triangles.Length / 3 : 0;
        int sections = Mathf.Max(1, Mathf.CeilToInt(tris / 8f));
        for (int i = 0; i < sections; i++)
            bakedSectionIds.Add(i);
        if (sheet != null)
            sheet.AssignBakedSections(bakedSectionIds);
    }

    public Vector3 KeepOnPlanarLimit(Vector3 vertex)
    {
        Vector3 normal = planarLimitNormal.sqrMagnitude > 1e-6f ? planarLimitNormal.normalized : Vector3.up;
        float side = Vector3.Dot(vertex - planarLimitPoint, normal);
        if (side >= 0f)
            return vertex;
        return vertex - normal * side;
    }

    public bool WouldCrossLimit(Vector3 vertex)
    {
        Vector3 normal = planarLimitNormal.sqrMagnitude > 1e-6f ? planarLimitNormal.normalized : Vector3.up;
        return Vector3.Dot(vertex - planarLimitPoint, normal) < -0.0001f;
    }

    public Vector3 SoftResponseOffset(Vector3 trianglePoint, Vector3 hemispherePoint, Vector3 desiredTriangle, Vector3 desiredHemisphere)
    {
        Vector3 triangleDelta = desiredTriangle - trianglePoint;
        Vector3 hemisphereDelta = desiredHemisphere - hemispherePoint;
        return (triangleDelta + hemisphereDelta) * 0.5f;
    }
}
