using System.Collections.Generic;
using UnityEngine;

/// <summary>Editor-undoable cohort query and candidate lists.</summary>
public sealed class RetinueCohortEditorState : ScriptableObject
{
    public RetinueCohortQuery query = new RetinueCohortQuery();
    public List<RetinueCohortCandidate> available = new List<RetinueCohortCandidate>();
    public List<RetinueCohortCandidate> selected = new List<RetinueCohortCandidate>();
}
