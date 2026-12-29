using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Abstract base for spatial generators (3D and 4D). Implements ISpatialGeneratorLayer so both can live in the orchestrator list.
/// </summary>
public abstract class SpatialGeneratorBase : MonoBehaviour, ISpatialGeneratorLayer
{
    /// <inheritdoc />
    public abstract Bounds GetSpatialBounds();

    /// <inheritdoc />
    public bool Enabled
    {
        get => enabled;
        set => enabled = value;
    }

    /// <inheritdoc />
    public virtual string DisplayName => gameObject != null ? gameObject.name : GetType().Name;

    [Tooltip("When true, child instance games receive host updates.")]
    public bool updateSubInstances = true;
    public GameInstanceStore instanceStore;
    public List<string> instanceMaskChecks = new List<string>();
    public InstanceMaskOp instanceMaskOp = InstanceMaskOp.Or;

    public GameInstanceStore Instances
    {
        get
        {
            if (instanceStore == null)
                instanceStore = GetComponent<GameInstanceStore>() ?? GameInstanceStore.Instance;
            return instanceStore;
        }
    }
}
