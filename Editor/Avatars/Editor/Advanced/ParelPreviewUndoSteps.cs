using UnityEngine;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>The hidden object a running preview's undo steps are recorded on (<see cref="ParelPreviewUndo"/>).</summary>
    internal sealed class ParelPreviewUndoSteps : ScriptableObject
    {
        public string saved;
    }
}
