using System.Collections.Generic;
using UnityEngine;

/// <summary>Trace an outline and deposit chalk as SPH dust or a merged decal texture.</summary>
[AddComponentMenu("Locomotion/Painting/Draw Outline Node")]
public sealed class DrawOutlineNode : BehaviorTreeNode
{
    [Tooltip("True: SPH dust. False: decal merged texture.")]
    public bool sphDust = true;
    public Chalk chalk;
    public PaintCanvas canvas;
    public List<Vector3> outline = new List<Vector3>();
    public Color chalkColor = Color.white;
    public int deposited;

    void Awake()
    {
        nodeType = NodeType.Action;
        if (chalk == null)
            chalk = GetComponent<Chalk>() ?? GetComponentInParent<Chalk>();
        if (canvas == null)
            canvas = GetComponent<PaintCanvas>() ?? FindFirstObjectByType<PaintCanvas>();
    }

    public override BehaviorTreeStatus Execute(BehaviorTree tree)
    {
        deposited = 0;
        if (canvas != null)
            canvas.depositMode = sphDust ? PaintDepositMode.SphDust : PaintDepositMode.DecalMergedTexture;
        if (outline == null || outline.Count == 0)
        {
            status = BehaviorTreeStatus.Failure;
            return status;
        }
        for (int i = 0; i < outline.Count; i++)
        {
            Vector3 point = outline[i];
            chalk?.Use(point, 0.04f);
            Deposit(point);
            deposited++;
        }
        status = BehaviorTreeStatus.Success;
        return status;
    }

    void Deposit(Vector3 world)
    {
        if (canvas == null)
            return;
        if (!canvas.WorldToCanvasUv(world, out Vector2 uv))
            return;
        Color stamp = chalkColor;
        stamp.a = 0.7f;
        canvas.Viscosity?.Stamp(uv, stamp, 0.04f);
        canvas.Viscosity?.Apply();
        if (sphDust)
            canvas.Hydro?.SeedFromStamp(world, chalkColor, 0.35f, wet01: 0.15f, count: 6);
        else
        {
            var decal = canvas.transferDecal ?? canvas.GetComponent<PaintTransferDecal>();
            decal?.TryApply(canvas.GetComponent<Collider>(), world, canvas.transform.forward, chalkColor);
        }
        canvas.BindMaterials();
    }
}
