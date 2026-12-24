using System.Collections.Generic;
using System.Linq;
using ParelVR.ItemSDK;
using ParelVR.SDK.Core.ControlPanel;
using ParelVR.SDK.Core.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ParelVR.SDK.Items.UI
{
    /// <summary>
    /// The Others project's Builder: pick a prop or portal frame in the open scenes (by the project's Props or
    /// Cosmetics setting), name it, give it a picture, work through its checks, then Build &amp; Publish it to the
    /// Market. Publishing uploads it for staff review; listing it (free, or for Credits with ParelVR+) is done in
    /// the Content Manager once it is approved.
    /// </summary>
    public sealed partial class ItemsBuilderTab : IParelTab
    {
        public string TabName => "Builder";
        public int TabOrder => 10;
        public ParelProjectType RequiredMode => ParelProjectType.Other;

        private static bool Cosmetics => ParelModeManager.OtherKind == ParelOtherKind.Cosmetics;
        private static string Noun => Cosmetics ? "portal frame" : "prop";

        private VisualElement _container;
        private readonly List<GameObject> _roots = new List<GameObject>();
        private GameObject _current;

        public void BuildUI(VisualElement container)
        {
            _container = container;
            Render();
        }

        public void OnShown() => Render();

        private void Render()
        {
            if (_container == null) return;
            _container.Clear();
            Scan();
            BuildPickCard(_container);
            if (_current == null) return;
            BuildDetailsCard(_container);
            BuildChecksCard(_container);
            BuildPublishCard(_container);
        }

        private void Scan()
        {
            _roots.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (GameObject top in scene.GetRootGameObjects())
                {
                    if (Cosmetics) _roots.AddRange(top.GetComponentsInChildren<ParelPortalFrame>(true).Select(f => f.gameObject));
                    else _roots.AddRange(top.GetComponentsInChildren<ParelPropDescriptor>(true).Select(p => p.gameObject));
                }
            }
            if (_current == null || !_roots.Contains(_current)) _current = _roots.FirstOrDefault();
        }

        private static IParelItemRoot RootOf(GameObject go) =>
            go == null ? null : (IParelItemRoot)go.GetComponent<ParelPortalFrame>() ?? go.GetComponent<ParelPropDescriptor>();
    }

    /// <summary>The Others project's Content Manager: your props and cosmetics on the Market, their review and their listing.</summary>
    public sealed partial class ItemsContentTab : IParelTab
    {
        public string TabName => "Content Manager";
        public int TabOrder => 20;
        public ParelProjectType RequiredMode => ParelProjectType.Other;

        private VisualElement _container;

        public void BuildUI(VisualElement container)
        {
            _container = container;
            _ = RefreshAsync();
        }

        public void OnShown() => _ = RefreshAsync();
    }
}
