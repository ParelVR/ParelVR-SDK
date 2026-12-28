using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Avatars.Inspectors
{
    /// <summary>
    /// Ctrl+Z for a running preview's own edits: handle drags, resets and its window's settings. The preview's state
    /// object is kept as JSON on a hidden object that Unity's undo records, and undo or redo writes it back and calls
    /// restored. Ending clears those steps, so after the preview Ctrl+Z reaches the scene's own edits again.
    /// </summary>
    internal sealed class ParelPreviewUndo
    {
        private readonly object _state;
        private readonly Action _restored;
        private ParelPreviewUndoSteps _steps;
        private string _written;

        public ParelPreviewUndo(object state, Action restored)
        {
            _state = state;
            _restored = restored;
        }

        public void Begin()
        {
            End();
            _steps = ScriptableObject.CreateInstance<ParelPreviewUndoSteps>();
            _steps.hideFlags = HideFlags.DontSave;
            _steps.saved = _written = EditorJsonUtility.ToJson(_state);
            Undo.undoRedoPerformed += UndoRedoPerformed;
        }

        /// <summary>Makes a change that Ctrl+Z takes back while the preview runs.</summary>
        public void Change(string name, Action change)
        {
            if (_steps != null) Undo.RecordObject(_steps, name);
            change();
            if (_steps != null) _steps.saved = _written = EditorJsonUtility.ToJson(_state);
        }

        public void End()
        {
            if (_steps == null) return;
            Undo.undoRedoPerformed -= UndoRedoPerformed;
            Undo.ClearUndo(_steps);
            Object.DestroyImmediate(_steps);
            _steps = null;
        }

        /// <summary>Only steps of this preview change the saved state; any other undo leaves it as written.</summary>
        private void UndoRedoPerformed()
        {
            if (_steps == null || _steps.saved == _written) return;
            _written = _steps.saved;
            EditorJsonUtility.FromJsonOverwrite(_written, _state);
            _restored();
        }
    }
}
