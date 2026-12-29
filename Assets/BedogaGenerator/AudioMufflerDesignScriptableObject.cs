using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AudioMufflerDesign", menuName = "Locomotion/Audio/Muffler Design")]
public sealed class AudioMufflerDesignScriptableObject : ScriptableObject
{
    public SpatialGenerator4D spatialNode;
    public List<Transform> wantToHear = new List<Transform>();
    public List<Transform> wantToMuffle = new List<Transform>();
    public List<GameObject> absorbers = new List<GameObject>();
    public List<GameObject> bouncers = new List<GameObject>();
    public int placementBudget = 8;
}
