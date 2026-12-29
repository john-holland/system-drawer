using System.Collections.Generic;
using SdfMax;
using UnityEngine;

/// <summary>Dynamic SDF Max chalk stick. Use subtracts primitives from the remaining solid.</summary>
[AddComponentMenu("Locomotion/Painting/Chalk")]
public sealed class Chalk : MonoBehaviour
{
    public SdfMaxCompositionAsset composition;
    public float stickRadius = 0.012f;
    public float stickLength = 0.08f;
    public float remaining01 = 1f;
    public int useCount;

    void Awake()
    {
        EnsureComposition();
    }

    public void EnsureComposition()
    {
        if (composition == null)
        {
            composition = ScriptableObject.CreateInstance<SdfMaxCompositionAsset>();
            composition.nodes = new List<SdfMaxNode>();
        }
        if (composition.nodes.Count == 0)
        {
            composition.nodes.Add(new SdfMaxNode
            {
                op = SdfMaxOp.PrimitiveLeaf,
                primitiveType = SdfPrimitiveType.Capsule,
                radius = stickRadius,
                sphereRadius = stickRadius,
                halfExtents = new Vector3(stickRadius, stickLength * 0.5f, stickRadius),
                localPosition = Vector3.zero
            });
            composition.rootNodeIndex = 0;
        }
    }

    public float Use(Vector3 worldPoint, float amount01 = 0.08f)
    {
        EnsureComposition();
        float wear = Mathf.Clamp01(amount01);
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        var nodes = composition.nodes;
        int leaf = nodes.Count;
        nodes.Add(new SdfMaxNode
        {
            op = SdfMaxOp.PrimitiveLeaf,
            primitiveType = SdfPrimitiveType.Sphere,
            radius = Mathf.Max(0.001f, stickRadius * (0.4f + wear)),
            sphereRadius = Mathf.Max(0.001f, stickRadius * (0.4f + wear)),
            localPosition = local
        });
        int prev = composition.ResolveRootIndex();
        nodes.Add(new SdfMaxNode
        {
            op = SdfMaxOp.Subtract,
            childIndexA = prev,
            childIndexB = leaf
        });
        composition.rootNodeIndex = nodes.Count - 1;
        remaining01 = Mathf.Clamp01(remaining01 - wear);
        stickRadius = Mathf.Max(0.001f, stickRadius * (1f - wear * 0.35f));
        useCount++;
        return remaining01;
    }
}
