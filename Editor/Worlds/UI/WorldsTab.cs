using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Build;
using ParelVR.SDK.Build.Quest;
using ParelVR.SDK.Core;
using ParelVR.SDK.Core.ControlPanel;
using ParelVR.SDK.Core.Settings;
using ParelVR.SDK.Core.Auth;
using ParelVR.SDK.Core.Http;
using ParelVR.SDK.Core.Util;
using ParelVR.SDK.Worlds.Components;
using ParelVR.SDK.Worlds.Validation;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ParelVR.SDK.Worlds.UI
{
    public class WorldsTab : IParelTab
    {
        public string TabName => "Builder";
        public int TabOrder => 10;
        public ParelProjectType RequiredMode => ParelProjectType.World;

        // --- UI References ---
        private VisualElement _container;

        private VisualElement _setupContainer;
        private Button _btnSetupScene;

        private VisualElement _publishContainer;
        private Label _publishTitle;
        private Label _blueprintIdLabel;
        private Label _visibilityLabel;
        private Button _btnDetachBlueprint;
        private TextField _worldName;
        private TextField _worldDesc;
        /// <summary>Every ParelVR lobby holds the same number of players; creators cannot change it.</summary>
        private const int LobbyCapacity = 50;
        private const int MaxThumbnailBytes = 8 * 1024 * 1024;
        private const string PublicStatus = "public";

        private Toggle _worldAllowDebug;
        private TextField _worldTagInput;
        private Button _btnAddTag;
        private VisualElement _tagsContainer;
        private Toggle _warningSexual;
        private Toggle _warningAdult;
        private Toggle _warningViolence;
        private Toggle _warningGore;
        private Toggle _warningHorror;

        private Image _thumbnailPreview;
        private Button _btnCaptureThumbnail;
        private Button _btnSelectImage;
        private Button _btnBuildPublish;
        private Button _btnSaveDetails;
        private ParelUploadForOther _forOther;
        private Toggle _platformPc;
        private Toggle _platformStandalone;
        private Label _platformStatus;

        private VisualElement _validationErrorsContainer;
        private Label _validationHeader;
        private ScrollView _validationErrorsList;

        private VisualElement _buildSection;
        private readonly WorldCreditsTab _creditsSection = new WorldCreditsTab();
        private readonly WorldMonetizationTab _monetizationSection = new WorldMonetizationTab();
        private readonly WorldMediaTab _mediaSection = new WorldMediaTab();

        private VisualElement _progressContainer;
        private Label _progressStatus;
        private ProgressBar _progressBar;

        // --- State ---
        private ParelWorldDescriptor _currentDescriptor;
        private byte[] _pendingThumbnailBytes;
        private Texture2D _pendingThumbnailTexture;
        private string _formBlueprintId;
        private string _existingReleaseStatus;
        private bool _blueprintMissing;
        private bool _detailsLoaded;
        private CancellationTokenSource _uploadCts;
        private List<string> _currentTags = new List<string>();

        public void BuildUI(VisualElement container)
        {
            _container = container;
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                ParelVR.SDK.Core.ParelPackagePaths.Combine("Editor/Worlds/UI/WorldsTab.uxml"));
            if (uxml == null)
            {
                Debug.LogError("[WorldsTab] WorldsTab.uxml not found.");
                return;
            }

            var tree = uxml.Instantiate();
            tree.style.flexGrow = 1;
            container.Add(tree);

            // Setup state
            _setupContainer = tree.Q<VisualElement>("setup-container");
            _btnSetupScene = tree.Q<Button>("btn-setup-scene");

            // Publish state
            _publishContainer = tree.Q<VisualElement>("publish-container");
            _publishTitle = tree.Q<Label>("publish-title");
            _blueprintIdLabel = tree.Q<Label>("blueprint-id-label");
            _visibilityLabel = tree.Q<Label>("world-visibility");
            Button switchToAvatar = tree.Q<Button>("btn-switch-to-avatar");
            if (switchToAvatar != null) switchToAvatar.clicked += () => ParelModeManager.SetMode(ParelProjectType.Avatar);
            _btnDetachBlueprint = tree.Q<Button>("btn-detach-blueprint");
            if (_btnDetachBlueprint != null) _btnDetachBlueprint.clicked += DetachBlueprint;
            _worldName = tree.Q<TextField>("world-name");
            _worldDesc = tree.Q<TextField>("world-desc");
            
            _worldAllowDebug = tree.Q<Toggle>("world-allow-debug");
            
            _worldTagInput = tree.Q<TextField>("world-tag-input");
            _btnAddTag = tree.Q<Button>("btn-add-tag");
            _tagsContainer = tree.Q<VisualElement>("tags-container");
            
            _warningSexual = tree.Q<Toggle>("warning-sexual");
            _warningAdult = tree.Q<Toggle>("warning-adult");
            _warningViolence = tree.Q<Toggle>("warning-violence");
            _warningGore = tree.Q<Toggle>("warning-gore");
            _warningHorror = tree.Q<Toggle>("warning-horror");

            _thumbnailPreview = tree.Q<Image>("thumbnail-preview");
            _btnCaptureThumbnail = tree.Q<Button>("btn-capture-thumbnail");
            _btnSelectImage = tree.Q<Button>("btn-select-image");
            _btnBuildPublish = tree.Q<Button>("btn-build-publish");
            _platformPc = tree.Q<Toggle>("platform-pc");
            _platformStandalone = tree.Q<Toggle>("platform-standalone");
            _platformStatus = tree.Q<Label>("platform-status");
            Label platformHint = tree.Q<Label>("platform-hint");
            if (platformHint != null) platformHint.text = ParelQuestBuildMode.PlatformsHint;
            _platformPc?.RegisterValueChangedCallback(_ => RenderPlatformStatus());
            _platformStandalone?.RegisterValueChangedCallback(_ => RenderPlatformStatus());
            // Automatic (background build) or Manual (switch to Android and publish), and the background build's CPU limit.
            if (_platformStandalone?.parent != null)
                _platformStandalone.parent.Insert(_platformStandalone.parent.IndexOf(_platformStandalone) + 1, ParelQuestBuildMode.CreateOptions(RenderPlatformStatus));
            // While the standalone version builds in the background, its line follows what it's doing.
            _platformStatus?.schedule.Execute(() => { if (ParelQuestLocalBuild.IsRunning) RenderPlatformStatus(); }).Every(1000);

            // Validation
            _validationErrorsContainer = tree.Q<VisualElement>("validation-errors-container");
            _validationHeader = tree.Q<Label>("validation-header");
            _validationErrorsList = tree.Q<ScrollView>("validation-errors-list");

            // Progress state
            _progressContainer = tree.Q<VisualElement>("progress-container");
            _progressStatus = tree.Q<Label>("progress-status");
            _progressBar = tree.Q<ProgressBar>("progress-bar");

            // The Build section is docked at the bottom of the window, under the scrolling page.
            _buildSection = tree.Q<VisualElement>("build-section");
            VisualElement footer = ParelControlPanel.FooterFor(container);
            if (footer != null)
            {
                if (_buildSection != null) footer.Add(_buildSection);
                footer.Add(_progressContainer);
            }

            VisualElement creditsHost = tree.Q<VisualElement>("credits-host");
            if (creditsHost != null) _creditsSection.BuildUI(creditsHost);
            VisualElement monetizationHost = tree.Q<VisualElement>("monetization-host");
            if (monetizationHost != null) _monetizationSection.BuildUI(monetizationHost);
            VisualElement mediaHost = tree.Q<VisualElement>("media-host");
            if (mediaHost != null) _mediaSection.BuildUI(mediaHost);

            // Wire events
            _btnSetupScene.clicked += SetupScene;
            _btnCaptureThumbnail.clicked += CaptureThumbnail;
            _btnSelectImage.clicked += SelectCustomThumbnail;
            _btnAddTag.clicked += AddTagFromInput;
            _worldTagInput.RegisterCallback<KeyDownEvent>(evt => 
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    AddTagFromInput();
                    evt.StopPropagation();
                }
            });
            _btnBuildPublish.clicked += () => _ = BuildAndPublishAsync();
            // Name, description, tags, thumbnail, credits and store, without building the world again.
            _btnSaveDetails = new Button(() => _ = SaveDetailsAsync()) { text = "Save Details (no rebuild)" };
            foreach (string c in _btnBuildPublish.GetClasses()) _btnSaveDetails.AddToClassList(c);
            _btnSaveDetails.style.marginTop = 6;
            _btnSaveDetails.style.display = DisplayStyle.None;
            if (_btnBuildPublish.parent != null) _btnBuildPublish.parent.Insert(_btnBuildPublish.parent.IndexOf(_btnBuildPublish) + 1, _btnSaveDetails);

            // Upload for someone else: build here, the other player approves before it goes to their account.
            _forOther = new ParelUploadForOther("world");
            _forOther.style.marginBottom = 8;
            _forOther.Changed += ApplyForOther;
            if (_btnBuildPublish.parent != null) _btnBuildPublish.parent.Insert(_btnBuildPublish.parent.IndexOf(_btnBuildPublish), _forOther);

            ParelSession.OnSessionChanged += RefreshState;
            EditorApplication.hierarchyChanged += RefreshState;
            EditorUserBuildSettings.activeBuildTargetChanged += OnBuildTargetChanged;
            container.RegisterCallback<DetachFromPanelEvent>(evt =>
            {
                ParelSession.OnSessionChanged -= RefreshState;
                EditorApplication.hierarchyChanged -= RefreshState;
                EditorUserBuildSettings.activeBuildTargetChanged -= OnBuildTargetChanged;
            });

            RefreshState();
        }

        private void OnBuildTargetChanged()
        {
            RefreshState();
        }

        /// <summary>
        /// Worlds are built on PC. A project left on another platform (the SDK used to switch it to Android for Quest
        /// builds) is offered the switch back; false when the build can't start yet.
        /// </summary>
        private static bool EnsureEditorOnPc()
        {
            if (WorldBuilder.EditorOnPc) return true;
            BuildTarget target = WorldBuilder.Target;
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
            {
                EditorUtility.DisplayDialog("Windows Build Support Missing",
                    "Worlds are built for Windows (the version every PC player loads, on Linux too), and this Unity Editor has no Windows build support.\n\n" +
                    "Add it in Unity Hub > Installs > this version > Add Modules > Windows Build Support, restart Unity, then publish again.", "OK");
                return false;
            }
            if (EditorUtility.DisplayDialog("Switch to Windows",
                    $"This project is set to build for {EditorUserBuildSettings.activeBuildTarget}. Worlds are built for Windows: it is the version every PC player loads, on Linux too. " +
                    "The Meta / Standalone VR version is built on this PC as well, in the background, without switching the project.\n\nSwitch the project to Windows? Unity reimports the project's assets, which can take a while. Publish again when it's done.",
                    "Switch", "Cancel"))
                EditorUserBuildSettings.SwitchActiveBuildTargetAsync(group, target);
            return false;
        }

        private List<string> SelectedTargets()
        {
            bool standalone = _platformStandalone != null && _platformStandalone.value;
            return ParelPlatformTargets.From(_platformPc == null || _platformPc.value || ParelQuestBuildMode.NeedsPc(standalone), standalone);
        }

        /// <summary>The line under the platform toggles: where the standalone version is at, or what turning it on does.</summary>
        private void RenderPlatformStatus()
        {
            bool standalone = _platformStandalone != null && _platformStandalone.value;
            ParelQuestBuildMode.HoldPc(_platformPc, standalone);
            if (_platformStatus == null) return;
            bool pc = _platformPc == null || _platformPc.value;
            string text;
            bool questBad = false;
            if (!pc && !standalone) text = "Pick at least one platform.";
            else if (ParelQuestBuildMode.ConvertedStatus(standalone) is string converted) text = converted;
            else if (ParelQuestBuildMode.ManualStatus("world", pc, standalone) is string manual) text = manual;
            else if (!standalone) text = "Meta / Standalone VR players won't be able to join this world.";
            else text = ParelQuestLocalBuild.StatusLine(ParelQuestSource.WorldKind, SceneManager.GetActiveScene().path, out questBad);
            if (!WorldBuilder.EditorOnPc && !ParelQuestBuildMode.BuildsHere) text += "\nThis project is set to " + EditorUserBuildSettings.activeBuildTarget + "; publishing asks to switch it to Windows first.";
            _platformStatus.text = text;
            _platformStatus.EnableInClassList("bk-text-bad", (!pc && !standalone) || (questBad && standalone));
        }

        public void OnShown()
        {
            RefreshState();
        }

        // ─────────────────────────────────────────────────────────────────
        //  State Management
        // ─────────────────────────────────────────────────────────────────

        private void RefreshState()
        {
            if (_progressContainer == null) return; // Prevent errors during window teardown

            RenderPlatformStatus();

            if (!ParelSession.IsLoggedIn)
            {
                _setupContainer.style.display = DisplayStyle.None;
                _publishContainer.style.display = DisplayStyle.None;
                ShowBuild(false);
                _currentDescriptor = null;
                return;
            }

            var newDescriptor = UnityEngine.Object.FindAnyObjectByType<ParelWorldDescriptor>();
            
            var allBehaviours = new List<MonoBehaviour>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    allBehaviours.AddRange(root.GetComponentsInChildren<MonoBehaviour>(true));
                }
            }
            bool hasSpawnPoint = allBehaviours.Any(IsSpawnPoint);

            if (newDescriptor == null || !hasSpawnPoint)
            {
                // Missing one or both → show setup button
                _setupContainer.style.display = DisplayStyle.Flex;
                _publishContainer.style.display = DisplayStyle.None;
                ShowBuild(false);
                _currentDescriptor = null;
            }
            else
            {
                // Both found → show publish form
                _setupContainer.style.display = DisplayStyle.None;
                _publishContainer.style.display = DisplayStyle.Flex;

                // The form is filled again for another scene's descriptor and when this one is pointed at another world
                // (Use in This Scene). Detaching keeps what is typed: the next publish makes a new world from it.
                string blueprint = newDescriptor.blueprintId ?? string.Empty;
                bool sameDescriptor = _currentDescriptor == newDescriptor;
                bool detached = sameDescriptor && blueprint.Length == 0 && !string.IsNullOrEmpty(_formBlueprintId);
                bool isNewDescriptor = !sameDescriptor || (blueprint != (_formBlueprintId ?? string.Empty) && !detached);
                if (detached)
                {
                    _existingReleaseStatus = null;
                    _blueprintMissing = false;
                }
                _currentDescriptor = newDescriptor;
                _formBlueprintId = blueprint;
                if (_btnDetachBlueprint != null)
                    _btnDetachBlueprint.style.display = string.IsNullOrEmpty(newDescriptor.blueprintId) ? DisplayStyle.None : DisplayStyle.Flex;
                ShowBuild(true);
                if (isNewDescriptor)
                {
                    _creditsSection.OnShown();
                    _monetizationSection.OnShown();
                    _mediaSection.OnShown();
                    ResetForm();
                }

                if (string.IsNullOrEmpty(_currentDescriptor.blueprintId))
                {
                    _publishTitle.text = "Publish New World";
                    _blueprintIdLabel.text = "Blueprint ID: None (will be assigned on publish)";
                    _btnBuildPublish.text = "Build & Publish New World";
                    if (_btnSaveDetails != null) _btnSaveDetails.style.display = DisplayStyle.None;
                }
                else
                {
                    _publishTitle.text = "Update Existing World";
                    _blueprintIdLabel.text = _blueprintMissing
                        ? $"Blueprint ID: {_currentDescriptor.blueprintId} -- not among your uploaded worlds. If it was deleted, publishing creates a new world."
                        : $"Blueprint ID: {_currentDescriptor.blueprintId}";
                    _btnBuildPublish.text = "Build & Update World";
                    if (_btnSaveDetails != null) _btnSaveDetails.style.display = DisplayStyle.Flex;
                    if (isNewDescriptor) _ = FetchExistingWorldDataAsync(_currentDescriptor.blueprintId);
                }
                RenderVisibility();
                ApplyForOther();
            }
        }

        private void ResetForm()
        {
            _worldName.value = "";
            _worldDesc.value = "";
            _worldAllowDebug.value = false;
            _currentTags.Clear();
            RenderTags();
            ClearWarnings();
            ResetPlatforms();
            ClearPendingThumbnail();
            _existingReleaseStatus = null;
            _blueprintMissing = false;
            _detailsLoaded = false;
        }

        /// <summary>The Visibility line: a new world goes up public, an update keeps what the world has.</summary>
        private void RenderVisibility()
        {
            if (_visibilityLabel == null || _currentDescriptor == null) return;
            if (string.IsNullOrEmpty(_currentDescriptor.blueprintId))
                _visibilityLabel.text = "Public: anyone can find and visit the world as soon as it is published.";
            else if (string.IsNullOrEmpty(_existingReleaseStatus))
                _visibilityLabel.text = "Updating the world keeps the visibility it has.";
            else
                _visibilityLabel.text = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(_existingReleaseStatus) + ". Updating the world keeps it.";
        }

        /// <summary>What a publish sends as the world's visibility: public for a new world, what the world has for an update.</summary>
        private string ReleaseStatusFor(string blueprintId) =>
            string.IsNullOrEmpty(blueprintId) || string.IsNullOrEmpty(_existingReleaseStatus) ? PublicStatus : _existingReleaseStatus;

        /// <summary>
        /// An update sends the whole form, so the form has to hold the world's details first. Without them, saving would
        /// replace its description, tags, content warnings and visibility with an empty form's. False when the creator
        /// has to look at the form again (or the details can't be had).
        /// </summary>
        private async Task<bool> EnsureDetailsLoadedAsync(string title)
        {
            string blueprintId = _currentDescriptor.blueprintId;
            if (string.IsNullOrEmpty(blueprintId) || _detailsLoaded) return true;

            await FetchExistingWorldDataAsync(blueprintId);
            if (_currentDescriptor == null || _currentDescriptor.blueprintId != blueprintId) return false; // the scene changed meanwhile
            if (_blueprintMissing) return true;
            EditorUtility.DisplayDialog(title, _detailsLoaded
                ? "This world's details had not loaded from ParelVR yet. They are in the form now: check them, then try again."
                : "This world's details couldn't be loaded from ParelVR. Saving now would replace its description, tags, content warnings and " +
                  "visibility with what the form shows, so nothing was sent. Check your connection and try again.", "OK");
            return false;
        }

        /// <summary>
        /// Cuts the scene loose from the world it publishes to. The uploaded world is left as it is; the next
        /// publish from this scene makes a new one. What is typed in the form stays.
        /// </summary>
        private void DetachBlueprint()
        {
            if (_currentDescriptor == null || string.IsNullOrEmpty(_currentDescriptor.blueprintId)) return;
            if (!EditorUtility.DisplayDialog("Detach Blueprint ID",
                    "This scene will no longer be linked to the world " + _currentDescriptor.blueprintId + ".\n\n" +
                    "The uploaded world is not deleted or changed. The next Build & Publish from this scene creates a new world. " +
                    "You can link the scene back from the Content Manager with Use in This Scene.",
                    "Detach", "Cancel")) return;

            Undo.RecordObject(_currentDescriptor, "Detach Blueprint ID");
            _currentDescriptor.blueprintId = string.Empty;
            EditorUtility.SetDirty(_currentDescriptor);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(_currentDescriptor.gameObject.scene);
            RefreshState();
        }

        private void ShowBuild(bool show)
        {
            if (_buildSection != null) _buildSection.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ResetPlatforms()
        {
            ParelQuestBuildMode.ShowPlatforms(_platformPc, _platformStandalone, true, true);
            RenderPlatformStatus();
        }

        private void ClearWarnings()
        {
            _warningSexual.value = false;
            _warningAdult.value = false;
            _warningViolence.value = false;
            _warningGore.value = false;
            _warningHorror.value = false;
        }

        private void AddTagFromInput()
        {
            string tag = _worldTagInput.value.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(tag) && !_currentTags.Contains(tag))
            {
                _currentTags.Add(tag);
                _worldTagInput.value = "";
                RenderTags();
            }
        }

        private void RenderTags()
        {
            _tagsContainer.Clear();
            foreach (var tag in _currentTags)
            {
                var pill = new VisualElement();
                pill.style.flexDirection = FlexDirection.Row;
                pill.style.alignItems = Align.Center;
                pill.AddToClassList("bk-pill");
                pill.AddToClassList("bk-pill-neutral");
                pill.style.paddingLeft = 8;
                pill.style.paddingRight = 4;
                pill.style.paddingTop = 2;
                pill.style.paddingBottom = 2;
                pill.style.marginRight = 4;
                pill.style.marginBottom = 4;

                var label = new Label(tag);
                label.style.fontSize = 11;
                pill.Add(label);

                var delBtn = new Button(() => {
                    _currentTags.Remove(tag);
                    RenderTags();
                });
                delBtn.text = "x";
                delBtn.style.backgroundColor = Color.clear;
                delBtn.style.borderTopWidth = 0;
                delBtn.style.borderBottomWidth = 0;
                delBtn.style.borderLeftWidth = 0;
                delBtn.style.borderRightWidth = 0;
                delBtn.style.color = new Color(0.8f, 0.4f, 0.4f);
                delBtn.style.fontSize = 10;
                delBtn.style.marginTop = 0;
                delBtn.style.marginBottom = 0;
                delBtn.style.paddingTop = 0;
                delBtn.style.paddingBottom = 0;
                pill.Add(delBtn);

                _tagsContainer.Add(pill);
            }
        }

        // The SDK's ParelVR Spawn Point (and the game's own SpawnPoint, in projects that have it).
        private static bool IsSpawnPoint(MonoBehaviour s)
        {
            return s != null && (s is global::ParelVR.WorldSDK.ParelVRSpawnPoint || s.GetType().Name == "SpawnPoint");
        }

        private void SetupScene()
        {
            var descriptor = UnityEngine.Object.FindAnyObjectByType<ParelWorldDescriptor>();
            
            var allBehaviours = new List<MonoBehaviour>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    allBehaviours.AddRange(root.GetComponentsInChildren<MonoBehaviour>(true));
                }
            }
            var spawnPoint = allBehaviours.FirstOrDefault(IsSpawnPoint);

            if (descriptor == null && spawnPoint == null)
            {
                var go = new GameObject("[ParelVR World]");
                go.AddComponent<ParelWorldDescriptor>();
                var spawn = new GameObject("Spawn Point");
                spawn.transform.SetParent(go.transform, false);
                spawn.AddComponent<global::ParelVR.WorldSDK.ParelVRSpawnPoint>();
                Undo.RegisterCreatedObjectUndo(go, "Setup ParelVR World");
            }
            else if (descriptor == null && spawnPoint != null)
            {
                Undo.AddComponent<ParelWorldDescriptor>(spawnPoint.gameObject);
            }
            else if (descriptor != null && spawnPoint == null)
            {
                var spawn = new GameObject("Spawn Point");
                spawn.transform.SetParent(descriptor.transform, false);
                spawn.AddComponent<global::ParelVR.WorldSDK.ParelVRSpawnPoint>();
                Undo.RegisterCreatedObjectUndo(spawn, "Add Spawn Point");
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());
            RefreshState();
        }

        private async Task FetchExistingWorldDataAsync(string blueprintId)
        {
            try
            {
                var myWorlds = await WorldApiClient.GetMyWorldsAsync();
                // The scene may have been switched or detached while the answer was on its way.
                if (_currentDescriptor == null || _currentDescriptor.blueprintId != blueprintId) return;
                var world = myWorlds.Find(w => w.id == blueprintId);
                _detailsLoaded = true;
                _blueprintMissing = world == null;
                if (world == null)
                {
                    RefreshState();
                    return;
                }

                _existingReleaseStatus = world.releaseStatus;
                RenderVisibility();
                ShowUploadedThumbnail(world.thumbnailUrl, blueprintId);
                _worldName.value = world.name;
                _worldDesc.value = world.description ?? "";
                _worldAllowDebug.value = world.allowDebugging;

                if (world.tags != null)
                {
                    _currentTags = new List<string>(world.tags);
                    RenderTags();
                }

                ClearWarnings();
                if (world.contentWarnings != null)
                {
                    var warningsLower = world.contentWarnings.Select(w => w.ToLowerInvariant()).ToList();
                    if (warningsLower.Contains("sexually suggestive")) _warningSexual.value = true;
                    if (warningsLower.Contains("adult languages and themes")) _warningAdult.value = true;
                    if (warningsLower.Contains("graphic violence")) _warningViolence.value = true;
                    if (warningsLower.Contains("excessive gore")) _warningGore.value = true;
                    if (warningsLower.Contains("extreme horror")) _warningHorror.value = true;
                }

                ParelQuestBuildMode.ShowPlatforms(_platformPc, _platformStandalone, ParelPlatformTargets.Has(world.targetPlatforms, ParelPlatformTargets.Pc),
                    ParelPlatformTargets.Has(world.targetPlatforms, ParelPlatformTargets.Standalone));
                RenderPlatformStatus();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldsTab] Could not fetch existing world data: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Thumbnail
        // ─────────────────────────────────────────────────────────────────

        private void CaptureThumbnail()
        {
            Texture2D tex = ThumbnailCapturer.CaptureSceneView(800, 600);
            if (tex == null)
            {
                EditorUtility.DisplayDialog("Thumbnail", "Open a Scene View and frame the world the way you want the picture first.", "OK");
                return;
            }
            SetPendingThumbnail(tex, tex.EncodeToJPG(85));
        }

        private void SelectCustomThumbnail()
        {
            string path = EditorUtility.OpenFilePanel("Choose Thumbnail", "", "png,jpg,jpeg");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                bool jpeg = bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
                var tex = new Texture2D(2, 2);
                if (!tex.LoadImage(bytes))
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                    EditorUtility.DisplayDialog("Thumbnail", "That file isn't a PNG or JPEG image.", "OK");
                    return;
                }
                // The world's picture is stored as a JPEG: a JPEG file goes up as it is, a PNG or a very large file is converted.
                if (!jpeg || bytes.Length > MaxThumbnailBytes) bytes = tex.EncodeToJPG(90);
                SetPendingThumbnail(tex, bytes);
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Thumbnail", "Couldn't read that file:\n" + ex.Message, "OK");
            }
        }

        private void SetPendingThumbnail(Texture2D texture, byte[] jpeg)
        {
            if (_pendingThumbnailTexture != null) UnityEngine.Object.DestroyImmediate(_pendingThumbnailTexture);
            _pendingThumbnailTexture = texture;
            _pendingThumbnailBytes = jpeg;
            _thumbnailPreview.image = texture;
        }

        private void ClearPendingThumbnail()
        {
            if (_pendingThumbnailTexture != null) UnityEngine.Object.DestroyImmediate(_pendingThumbnailTexture);
            _pendingThumbnailTexture = null;
            _pendingThumbnailBytes = null;
            if (_thumbnailPreview != null) _thumbnailPreview.image = null;
        }

        private static async Task UploadThumbnailAsync(string worldId, byte[] jpeg, CancellationToken ct)
        {
            WorldResponse answer = await WorldApiClient.UploadImageAsync(worldId, jpeg, ct);
            // The picture's address can stay the same; the Content Manager must not keep showing the old one.
            ParelTextureCache.Forget(answer?.world?.thumbnailUrl);
        }

        /// <summary>Shows the picture the world already has, until one is captured or picked here.</summary>
        private void ShowUploadedThumbnail(string url, string blueprintId)
        {
            if (string.IsNullOrEmpty(url)) return;
            Action<Texture2D> show = texture =>
            {
                bool sameWorld = _currentDescriptor != null && _currentDescriptor.blueprintId == blueprintId;
                if (texture != null && sameWorld && _pendingThumbnailTexture == null && _thumbnailPreview != null) _thumbnailPreview.image = texture;
            };
            show(ParelTextureCache.GetOrFetch(url, show));
        }

        // ─────────────────────────────────────────────────────────────────
        //  Validation
        // ─────────────────────────────────────────────────────────────────

        private async Task<bool> RunValidationAsync()
        {
            _validationErrorsContainer.style.display = DisplayStyle.None;
            _validationErrorsList.Clear();

            var report = await new WorldValidator().ValidateAsync();

            // Warnings don't stop the build, but they are listed so they can be fixed.
            if (report.Issues.All(i => i.Level == Core.Validation.ValidationIssueLevel.Info))
                return true;

            _validationErrorsContainer.style.display = DisplayStyle.Flex;
            if (_validationHeader != null)
                _validationHeader.text = report.CanBuild ? "Worth fixing (the build still works):" : "Fix these before building:";

            var fixable = report.Issues.Where(i => i.HasAutoFix).ToList();
            if (fixable.Count > 1)
            {
                _validationErrorsList.Add(new Button(() =>
                {
                    if (!EditorUtility.DisplayDialog("Auto Fix All",
                            $"Apply all {fixable.Count} fixes?", "Fix All", "Cancel"))
                        return;
                    foreach (var issue in fixable) issue.AutoFix();
                    _ = RunValidationAsync();
                }) { text = "Auto Fix All" });
            }

            foreach (var issue in report.Issues)
            {
                var row = new VisualElement
                {
                    style = { flexDirection = FlexDirection.Row, marginTop = 4 }
                };

                var msg = new Label($"[{issue.Level}] {issue.Message}")
                {
                    style = { whiteSpace = WhiteSpace.Normal, flexShrink = 1 }
                };
                if (issue.Level == Core.Validation.ValidationIssueLevel.Error)
                    msg.style.color = new Color(0.9f, 0.3f, 0.3f);
                else if (issue.Level == Core.Validation.ValidationIssueLevel.Warning)
                    msg.style.color = new Color(0.9f, 0.7f, 0.2f);

                row.Add(msg);

                if (issue.HasAutoFix)
                {
                    var fixBtn = new Button(() =>
                    {
                        issue.AutoFix();
                        _ = RunValidationAsync();
                    })
                    { text = "Auto Fix" };
                    row.Add(fixBtn);
                }

                _validationErrorsList.Add(row);
            }

            return report.CanBuild;
        }

        private List<string> GetSelectedWarnings()
        {
            var warnings = new List<string>();
            if (_warningSexual.value) warnings.Add("Sexually Suggestive");
            if (_warningAdult.value) warnings.Add("Adult Languages and Themes");
            if (_warningViolence.value) warnings.Add("Graphic Violence");
            if (_warningGore.value) warnings.Add("Excessive Gore");
            if (_warningHorror.value) warnings.Add("Extreme Horror");
            return warnings;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Build & Publish (single-button chain)
        // ─────────────────────────────────────────────────────────────────

        private async Task SaveDetailsAsync()
        {
            if (_currentDescriptor == null || string.IsNullOrEmpty(_currentDescriptor.blueprintId)) return;
            if (!await EnsureDetailsLoadedAsync("Save Details")) return;
            if (string.IsNullOrWhiteSpace(_worldName.value))
            {
                EditorUtility.DisplayDialog("Save Details", "Give your world a name first.", "OK");
                return;
            }
            _btnBuildPublish.SetEnabled(false);
            _btnSaveDetails.SetEnabled(false);
            _progressContainer.style.display = DisplayStyle.Flex;
            _progressBar.value = 10;
            _progressStatus.text = "Saving world details...";
            try
            {
                string blueprintId = _currentDescriptor.blueprintId;
                WorldPagePublisher.BuildJson(_currentDescriptor);
                var request = new WorldApiClient.CreateWorldRequest
                {
                    blueprintId = blueprintId,
                    name = _worldName.value,
                    description = _worldDesc.value,
                    authorName = ParelSession.Username ?? "Unknown",
                    releaseStatus = ReleaseStatusFor(blueprintId),
                    tags = new List<string>(_currentTags),
                    recommendedCapacity = LobbyCapacity,
                    maximumCapacity = LobbyCapacity,
                    allowDebugging = _worldAllowDebug.value,
                    portalEnabled = true,
                    contentWarnings = GetSelectedWarnings()
                };
                var worldRecord = await WorldApiClient.CreateWorldAsync(request);
                if (worldRecord == null) throw new Exception("Failed to save the world details.");

                _progressBar.value = 45;
                _progressStatus.text = "Saving credits and store...";
                await WorldPagePublisher.PublishAsync(_currentDescriptor, blueprintId, CancellationToken.None);

                if (_pendingThumbnailBytes != null)
                {
                    _progressBar.value = 75;
                    _progressStatus.text = "Uploading thumbnail...";
                    await UploadThumbnailAsync(blueprintId, _pendingThumbnailBytes, CancellationToken.None);
                    _pendingThumbnailBytes = null;
                }
                _progressBar.value = 100;
                EditorUtility.DisplayDialog("Saved", $"World '{worldRecord.name}' details saved. The world itself was not rebuilt.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldsTab] Save details failed: {ex.Message}");
                EditorUtility.DisplayDialog("Save Error", ex.Message, "OK");
            }
            finally
            {
                _btnBuildPublish.SetEnabled(true);
                _btnSaveDetails.SetEnabled(true);
                _progressContainer.style.display = DisplayStyle.None;
            }
        }

        private async Task BuildAndPublishAsync()
        {
            if (_currentDescriptor == null) return;

            // Upload for someone else makes a new world on their account: this scene's world is not sent anything.
            bool updatesOwnWorld = _forOther == null || !_forOther.Enabled;
            if (updatesOwnWorld && !await EnsureDetailsLoadedAsync("Build & Publish")) return;
            if (string.IsNullOrWhiteSpace(_worldName.value))
            {
                EditorUtility.DisplayDialog("Build & Publish", "Give your world a name first.", "OK");
                return;
            }

            List<string> targets = SelectedTargets();
            bool forPc = targets.Contains(ParelPlatformTargets.Pc);
            bool forStandalone = targets.Contains(ParelPlatformTargets.Standalone);
            if (targets.Count == 0)
            {
                EditorUtility.DisplayDialog("Platforms", "Pick at least one platform under Platforms.", "OK");
                return;
            }
            // Manual with the project on Android: this editor builds the Meta / Standalone VR version itself and only that
            // goes up (the PC version keeps its last upload). Upload for someone else is built on PC.
            bool forOther = _forOther != null && _forOther.Enabled;
            bool androidHere = ParelQuestBuildMode.BuildsHere && !forOther;
            if (androidHere && !forStandalone)
            {
                EditorUtility.DisplayDialog("Platforms", $"This project is on Android. Turn on {ParelPlatformTargets.StandaloneLabel} to publish its version, or switch the project to PC to publish the PC / PCVR version.", "OK");
                return;
            }
            if (!androidHere && !EnsureEditorOnPc()) return;
            // Converted: the server makes the headset version from the PC build; nothing is built here for it.
            if (ParelQuestBuildMode.Converted) forStandalone = false;
            // Manual on PC: only the PC version goes up now; the headset version is published from Android.
            bool manualLater = !androidHere && !forOther && forStandalone && ParelQuestBuildMode.Manual;
            if (manualLater) forStandalone = false;
            if (androidHere)
            {
                forPc = false;
                forStandalone = false; // no background build: the bundle built here is the headset version
            }
            if (forStandalone && !ParelQuestLocalBuild.AndroidSupportInstalled)
            {
                if (!forPc)
                {
                    EditorUtility.DisplayDialog("Meta / Standalone VR", ParelQuestLocalBuild.AndroidSupportMissingMessage, "OK");
                    return;
                }
                if (!EditorUtility.DisplayDialog("Meta / Standalone VR", ParelQuestLocalBuild.AndroidSupportMissingMessage +
                        "\n\nPublish for PC / PCVR only for now? Headset players keep the world's previous Meta / Standalone VR version, if it has one.", "Publish PC Only", "Cancel"))
                    return;
                forStandalone = false;
            }
            if (forStandalone && ParelQuestLocalBuild.IsRunning)
            {
                EditorUtility.DisplayDialog("Meta / Standalone VR", "A Meta / Standalone VR build is still running in the background. Publish again when it's done.", "OK");
                return;
            }
            if (!await ParelSession.ValidateAsync(force: true))
            {
                EditorUtility.DisplayDialog("Build & Publish", "Your ParelVR session has ended. Sign in again on the Authentication tab, then publish.", "OK");
                return;
            }
            if (_forOther != null && _forOther.Enabled)
            {
                if (!_forOther.Ready)
                {
                    EditorUtility.DisplayDialog("Upload for Someone Else", "Pick the player you're uploading for, or turn off \"Upload for someone else\".", "OK");
                    return;
                }
                await PublishForSomeoneElseAsync(targets);
                return;
            }

            // ── 1. Validate ──
            _progressContainer.style.display = DisplayStyle.Flex;
            _progressStatus.text = "Validating scene...";
            _progressBar.value = 0;
            _btnBuildPublish.SetEnabled(false);

            bool isValid = await RunValidationAsync();
            if (!isValid)
            {
                _progressContainer.style.display = DisplayStyle.None;
                _btnBuildPublish.SetEnabled(true);
                return;
            }

            _uploadCts = new CancellationTokenSource();
            var publishTimer = System.Diagnostics.Stopwatch.StartNew();
            string thumbnailNote = null;
            string pageNote = null;
            string sourceNote = null;
            Scene publishScene = SceneManager.GetActiveScene();
            Debug.Log($"[PublishDiag] start scene='{publishScene.path}' name='{publishScene.name}' " +
                      $"playing={Application.isPlaying} loadedScenes={SceneManager.sceneCount}");

            try
            {
                // Credits and Monetization are checked up front: a rejected credit link or a
                // duplicate product id stops the publish before the long build starts.
                WorldPagePublisher.BuildJson(_currentDescriptor);

                // ── 2. Create or Update world profile ──
                _progressStatus.text = "Saving world profile...";
                _progressBar.value = 10;

                string blueprintId = _currentDescriptor.blueprintId;

                var request = new WorldApiClient.CreateWorldRequest
                {
                    blueprintId = blueprintId, // empty → create new, filled → update
                    name = _worldName.value,
                    description = _worldDesc.value,
                    authorName = ParelSession.Username ?? "Unknown",
                    releaseStatus = ReleaseStatusFor(blueprintId),
                    tags = new List<string>(_currentTags),
                    recommendedCapacity = LobbyCapacity,
                    maximumCapacity = LobbyCapacity,
                    allowDebugging = _worldAllowDebug.value,
                    portalEnabled = true,
                    contentWarnings = GetSelectedWarnings()
                };

                WorldRecord worldRecord;
                try
                {
                    worldRecord = await WorldApiClient.CreateWorldAsync(request, _uploadCts.Token);
                }
                catch (ParelApiException deleted) when (deleted.StatusCode == 410 && !string.IsNullOrEmpty(blueprintId))
                {
                    // The Blueprint ID points at a world that was deleted: publish this scene as a new world instead.
                    Debug.LogWarning($"[WorldsTab] {deleted.Message} Publishing as a new world.");
                    blueprintId = string.Empty;
                    request.blueprintId = string.Empty;
                    request.releaseStatus = PublicStatus;
                    worldRecord = await WorldApiClient.CreateWorldAsync(request, _uploadCts.Token);
                }
                if (worldRecord == null)
                    throw new Exception("Failed to create/update world profile.");

                // ── 3. Save blueprintId to descriptor (if new) ──
                bool created = string.IsNullOrEmpty(blueprintId);
                if (created)
                {
                    _currentDescriptor.blueprintId = worldRecord.id;
                    // The form already holds this world's details: it is the one just made from them.
                    _formBlueprintId = worldRecord.id;
                    _existingReleaseStatus = worldRecord.releaseStatus;
                    _blueprintMissing = false;
                    _detailsLoaded = true;
                    EditorUtility.SetDirty(_currentDescriptor);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                        SceneManager.GetActiveScene());
                    UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
                    Debug.Log($"[WorldsTab] New world created. Blueprint ID: {worldRecord.id}");
                }

                blueprintId = worldRecord.id;

                // A platform left out stops being offered (the server keeps its last build aside).
                await ParelQuestApiClient.SetTargetsAsync(ParelQuestApiClient.Worlds, blueprintId, targets, _uploadCts.Token);
                if (targets.Contains(ParelPlatformTargets.Standalone))
                    sourceNote = await ParelQuestApiClient.SetQuestSourceAsync(ParelQuestApiClient.Worlds, blueprintId, ParelQuestBuildMode.SourceName,
                        ParelQuestBuildMode.SourceChosenAt, created, _uploadCts.Token);

                // ── 3b. Credits, shop theme and monetization ──
                _progressStatus.text = "Saving credits and store...";
                _progressBar.value = 15;
                try
                {
                    await WorldPagePublisher.PublishAsync(_currentDescriptor, blueprintId, _uploadCts.Token);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception pageError)
                {
                    // The world itself still publishes; the page can be sent again with Save Details or the next publish.
                    pageNote = "The credits and store weren't saved (" + pageError.Message + "). Use Save Details to send them again.";
                    Debug.LogWarning("[WorldsTab] " + pageNote);
                }

                // ── 4. Build AssetBundle ──
                _progressStatus.text = "Building the world (this may take a while)...";
                _progressBar.value = 20;

                // One PC build. With Meta / Standalone VR on, what it was built from goes to the background Android project,
                // whose build runs while the PC version uploads.
                WorldBuilder.BuildQuestVersion = forStandalone;
                WorldBuilder.BuildOnAndroid = androidHere;
                string bundlePath = await OutsidePlayerLoop.Run(WorldBuilder.BuildWorldBundle);
                if (string.IsNullOrEmpty(bundlePath) || !File.Exists(bundlePath))
                    throw new Exception("AssetBundle build failed. Check the Unity Console.");
                Task<ParelQuestLocalResult> questBuild = StartQuestBuild(forStandalone, publishScene.path, _uploadCts.Token);
                string questJobError = WorldBuilder.QuestJobError;
                string platform = WorldBuilder.BuiltPlatform;
                string voltPackage = WorldBuilder.VoltPackagePathFor(bundlePath);
                var bundleInfo = new FileInfo(bundlePath);
                Debug.Log($"[PublishDiag] build done ms={publishTimer.ElapsedMilliseconds} " +
                          $"scene='{publishScene.path}' playing={Application.isPlaying} " +
                          $"bundle='{bundlePath}' bytes={bundleInfo.Length} platform={platform} " +
                          $"quest={questBuild != null} volt={File.Exists(voltPackage)}");
                _progressBar.value = 45;

                // ── 5. Upload Thumbnail (if captured) ──
                if (_pendingThumbnailBytes != null)
                {
                    _progressStatus.text = "Uploading thumbnail...";
                    _progressBar.value = 50;
                    try
                    {
                        await UploadThumbnailAsync(blueprintId, _pendingThumbnailBytes, _uploadCts.Token);
                        _pendingThumbnailBytes = null;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception thumbError)
                    {
                        // The build is done: a picture that didn't go up shouldn't throw it away. It's kept for the next publish or Save Details.
                        thumbnailNote = "The thumbnail wasn't uploaded (" + thumbError.Message + "). Use Save Details to send it again.";
                        Debug.LogWarning("[WorldsTab] " + thumbnailNote);
                    }
                }

                // ── 6. Upload the PC bundle ──
                // (Manual on Android: the bundle built here is the Meta / Standalone VR version and goes up the same way.)
                float pcEnd = forStandalone ? 65f : 95f;
                if (forPc || androidHere)
                {
                    byte[] bundleBytes = File.ReadAllBytes(bundlePath);
                    Debug.Log($"[PublishDiag] upload start bytes={bundleBytes.Length} " +
                              $"elapsedMs={publishTimer.ElapsedMilliseconds}");
                    string builtFor = androidHere ? "Meta / Standalone VR" : "PC / PCVR";
                    _progressStatus.text = $"Uploading {builtFor} bundle...";
                    var progress = new Progress<float>(p =>
                    {
                        _progressBar.value = 55f + p * (pcEnd - 55f);
                        _progressStatus.text = $"Uploading {builtFor} bundle... {(int)(p * 100)}%";
                    });
                    var response = await WorldApiClient.UploadBundleAsync(blueprintId, platform, bundleBytes, progress, _uploadCts.Token);
                    if (response == null || !response.success)
                        throw new Exception(response?.message ?? "Unknown upload error.");
                    Debug.Log($"[PublishDiag] upload done ms={publishTimer.ElapsedMilliseconds} " +
                              $"world={response.world?.id ?? "?"}");

                    if (WorldBuilder.AfterBundleUploaded != null)
                    {
                        _progressStatus.text = "Uploading scripts...";
                        await WorldBuilder.AfterBundleUploaded(blueprintId, platform, bundlePath, _uploadCts.Token);
                    }
                }

                // ── 7. The Meta / Standalone VR version, built on this PC in the background: wait for it, then upload it ──
                string questNote = forStandalone ? await FinishQuestAsync(questBuild, questJobError, blueprintId, pcEnd, 95f, _uploadCts.Token)
                    : manualLater ? ParelQuestBuildMode.ManualPcNote("world") : null;

                // The bundle cannot be turned back into a project, so the project itself is saved for Import World.
                _progressStatus.text = "Saving the project for Import World...";
                try
                {
                    ProjectSourceStore.Info source = ProjectSourceStore.Save(blueprintId, worldRecord.name, _currentDescriptor.gameObject.scene.path);
                    if (source != null)
                    {
                        _progressStatus.text = "Uploading the project...";
                        await ProjectSourceStore.UploadAsync(source, _uploadCts.Token);
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception sourceError)
                {
                    // The world itself is published; only Import World misses this version.
                    Debug.LogWarning($"[WorldsTab] The project was not saved for Import World: {sourceError.Message}");
                }
                Debug.Log($"[PublishDiag] done totalMs={publishTimer.ElapsedMilliseconds} " +
                          $"scene='{publishScene.path}' playing={Application.isPlaying}");
                _progressBar.value = 100;
                _progressStatus.text = "Done!";

                bool questUp = androidHere || (forStandalone && (questNote == null || questNote.StartsWith(QuestUpPrefix, StringComparison.Ordinal)));
                string message = forPc && questUp ? $"World '{worldRecord.name}' published for PC / PCVR and Meta / Standalone VR."
                    : forPc ? $"World '{worldRecord.name}' published for PC / PCVR."
                    : questUp ? $"World '{worldRecord.name}' published for Meta / Standalone VR."
                    : $"World '{worldRecord.name}' saved.";
                if (questNote != null) message += "\n\n" + questNote;
                if (pageNote != null) message += "\n\n" + pageNote;
                if (sourceNote != null) message += "\n\n" + sourceNote;
                if (ParelQuestBuildMode.NeedsPc(targets.Contains(ParelPlatformTargets.Standalone)))
                    message += "\n\n" + ParelQuestBuildMode.ConvertedPublishNote;
                if (thumbnailNote != null) message += "\n\n" + thumbnailNote;
                EditorUtility.DisplayDialog(forPc || questUp ? "World Published" : "World Saved", message, "OK");
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[WorldsTab] Publish canceled.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldsTab] Publish failed after " +
                               $"{publishTimer.ElapsedMilliseconds} ms " +
                               $"(scene='{publishScene.path}', playing={Application.isPlaying}): {ex.Message}");
                EditorUtility.DisplayDialog("Publish Error", ex.Message, "OK");
            }
            finally
            {
                _btnBuildPublish.SetEnabled(true);
                _progressContainer.style.display = DisplayStyle.None;
                if (_uploadCts != null)
                {
                    _uploadCts.Dispose();
                    _uploadCts = null;
                }
                RefreshState();
                ApplyForOther();
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Upload for someone else
        // ─────────────────────────────────────────────────────────────────

        /// <summary>The upload button's label and state for the "Upload for someone else" box.</summary>
        private void ApplyForOther()
        {
            if (_forOther == null || _btnBuildPublish == null || _currentDescriptor == null) return;
            if (_forOther.Enabled) _btnBuildPublish.text = "Build & Send Upload Request";
            else _btnBuildPublish.text = string.IsNullOrEmpty(_currentDescriptor.blueprintId) ? "Build & Publish New World" : "Build & Update World";
            if (_uploadCts == null) _btnBuildPublish.SetEnabled(!_forOther.Enabled || _forOther.Ready);
        }

        /// <summary>
        /// Build, send the build and its pictures to ParelVR as a request, wait until the other player approves it,
        /// then publish it to their account as a new world (the PC build ParelVR already holds goes live without
        /// being uploaded again). The scene's Blueprint ID is not changed and the project isn't saved for Import
        /// World (it stays yours). Denied or cancelled: nothing is uploaded and the build made here is deleted.
        /// </summary>
        private async Task PublishForSomeoneElseAsync(List<string> targets)
        {
            ParelUploadForOther.Pick target = _forOther.Target;
            bool forPc = targets.Contains(ParelPlatformTargets.Pc);
            bool forStandalone = targets.Contains(ParelPlatformTargets.Standalone) && !ParelQuestBuildMode.Converted;
            string sourceNote = null;

            _progressContainer.style.display = DisplayStyle.Flex;
            _progressStatus.text = "Validating scene...";
            _progressBar.value = 0;
            _btnBuildPublish.SetEnabled(false);
            _forOther.SetLocked(true);
            if (!await RunValidationAsync())
            {
                _progressContainer.style.display = DisplayStyle.None;
                _forOther.SetLocked(false);
                ApplyForOther();
                return;
            }

            _uploadCts = new CancellationTokenSource();
            CancellationToken ct = _uploadCts.Token;
            string bundlePath = null;
            string voltPackage = null;
            Task<ParelQuestLocalResult> questBuild = null;
            try
            {
                WorldPagePublisher.BuildJson(_currentDescriptor); // credits and store are checked before the long build

                // 1. Build, the same as for your own account.
                _progressStatus.text = "Building the world (this may take a while)...";
                _progressBar.value = 5;
                WorldBuilder.BuildQuestVersion = forStandalone;
                bundlePath = await OutsidePlayerLoop.Run(WorldBuilder.BuildWorldBundle);
                if (string.IsNullOrEmpty(bundlePath) || !File.Exists(bundlePath))
                    throw new Exception("AssetBundle build failed. Check the Unity Console.");
                // The Android build runs in the background while the request waits for an answer.
                questBuild = StartQuestBuild(forStandalone, _currentDescriptor.gameObject.scene.path, ct);
                string questJobError = WorldBuilder.QuestJobError;
                string platform = WorldBuilder.BuiltPlatform;
                voltPackage = WorldBuilder.VoltPackagePathFor(bundlePath);

                // 2. The request. The build is held by ParelVR (not public) until the other player answers.
                _progressStatus.text = "Taking pictures of the world for the request...";
                _progressBar.value = 25;
                ParelBuildPictures pictures = ParelBuildPictures.ForWorld(_currentDescriptor.gameObject.scene);
                UploadRequestRecord request = await ParelUploadRequestFlow.SendAndWaitAsync(new ParelUploadRequestFlow.Options
                {
                    Kind = "world",
                    Target = target,
                    Title = _worldName.value,
                    Description = _worldDesc.value,
                    BuildPath = bundlePath,
                    Platform = platform,
                    Platforms = targets,
                    Pictures = pictures,
                    Stats = new UploadRequestApiClient.Stats { triangles = pictures.Triangles, materials = pictures.MaterialSlots, meshes = pictures.Meshes },
                    Cancel = () => _uploadCts?.Cancel(),
                }, _forOther, (p, text) =>
                {
                    _progressBar.value = 25 + p * 35;
                    _progressStatus.text = text;
                }, ct);

                // 3. Approved: a new world on their account (theirs from the start).
                _progressStatus.text = $"Approved. Creating the world on {target.Label}'s account...";
                _progressBar.value = 62;
                var worldRecord = await WorldApiClient.CreateWorldAsync(new WorldApiClient.CreateWorldRequest
                {
                    blueprintId = string.Empty,
                    name = _worldName.value,
                    description = _worldDesc.value,
                    authorName = target.username,
                    releaseStatus = PublicStatus,
                    tags = new List<string>(_currentTags),
                    recommendedCapacity = LobbyCapacity,
                    maximumCapacity = LobbyCapacity,
                    allowDebugging = _worldAllowDebug.value,
                    portalEnabled = true,
                    contentWarnings = GetSelectedWarnings(),
                    uploadRequestId = request.id,
                }, ct);
                if (worldRecord == null || string.IsNullOrEmpty(worldRecord.id)) throw new Exception("ParelVR didn't create the world.");
                string worldId = worldRecord.id;
                await ParelQuestApiClient.SetTargetsAsync(ParelQuestApiClient.Worlds, worldId, targets, ct);
                if (targets.Contains(ParelPlatformTargets.Standalone))
                    sourceNote = await ParelQuestApiClient.SetQuestSourceAsync(ParelQuestApiClient.Worlds, worldId, ParelQuestBuildMode.SourceName,
                        ParelQuestBuildMode.SourceChosenAt, true, ct, forOther: true);

                _progressStatus.text = "Saving credits and store...";
                _progressBar.value = 64;
                try { await WorldPagePublisher.PublishAsync(_currentDescriptor, worldId, ct); }
                catch (OperationCanceledException) { throw; }
                catch (Exception pageError) { Debug.LogWarning($"[WorldsTab] Credits / store were not saved: {pageError.Message}"); }

                if (_pendingThumbnailBytes != null)
                {
                    _progressStatus.text = "Uploading thumbnail...";
                    _progressBar.value = 66;
                    try { await UploadThumbnailAsync(worldId, _pendingThumbnailBytes, ct); }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception thumbError) { Debug.LogWarning($"[WorldsTab] The thumbnail wasn't uploaded: {thumbError.Message}"); }
                }

                // 4. The PC build: the copy ParelVR holds goes live (sent again only if it's gone), then the scripts.
                float pcEnd = forStandalone ? 80f : 95f;
                if (forPc)
                {
                    _progressStatus.text = "Publishing the PC / PCVR build...";
                    _progressBar.value = 70;
                    try
                    {
                        WorldResponse published = await UploadRequestApiClient.PublishHeldBuildAsync<WorldResponse>(request.id, ct);
                        if (published == null || !published.success) throw new Exception(published?.message ?? "The build wasn't published.");
                    }
                    catch (ParelApiException ex) when (ex.StatusCode == 410)
                    {
                        byte[] bundleBytes = File.ReadAllBytes(bundlePath);
                        var progress = new Progress<float>(p =>
                        {
                            _progressBar.value = 70f + p * (pcEnd - 70f);
                            _progressStatus.text = $"Uploading PC / PCVR bundle... {(int)(p * 100)}%";
                        });
                        WorldResponse uploaded = await WorldApiClient.UploadBundleAsync(worldId, platform, bundleBytes, progress, ct);
                        if (uploaded == null || !uploaded.success) throw new Exception(uploaded?.message ?? "Unknown upload error.");
                    }
                    if (WorldBuilder.AfterBundleUploaded != null)
                    {
                        _progressStatus.text = "Uploading scripts...";
                        await WorldBuilder.AfterBundleUploaded(worldId, platform, bundlePath, ct);
                    }
                }

                // 5. The Meta / Standalone VR version, built on this PC in the background.
                string questNote = forStandalone ? await FinishQuestAsync(questBuild, questJobError, worldId, pcEnd, 95f, ct) : null;

                await ParelUploadRequestFlow.FinishAsync(request.id);
                _progressBar.value = 100;
                _progressStatus.text = "Uploaded";
                _forOther.ShowStatus(ParelUploadForOther.Tone.Good, $"Uploaded to {target.Label}'s worlds",
                    $"'{worldRecord.name}' is on {target.LabelWithHandle}'s account. Request ID {request.id}.", "Dismiss", () => _forOther.HideStatus());

                string message = $"World '{worldRecord.name}' is uploaded to {target.LabelWithHandle}'s worlds. It's their world now: it shows on their My Worlds page, not yours, and this scene still publishes to your own world.\n\nRequest ID {request.id}";
                if (sourceNote != null) message += "\n\n" + sourceNote;
                if (ParelQuestBuildMode.NeedsPc(targets.Contains(ParelPlatformTargets.Standalone)))
                    message += "\n\n" + ParelQuestBuildMode.ConvertedPublishNote;
                if (questNote != null) message += "\n\n" + questNote;
                EditorUtility.DisplayDialog("World Uploaded", message, "OK");
            }
            catch (ParelUploadRequestDeniedException denied)
            {
                EditorUtility.DisplayDialog("Upload Request Denied", denied.Message, "OK");
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[WorldsTab] Upload for someone else canceled.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldsTab] Upload for someone else failed: {ex}");
                EditorUtility.DisplayDialog("Upload Failed", ex.Message, "OK");
            }
            finally
            {
                // The build made for them is not kept here (this is also how a denied request's build is removed).
                TryDelete(bundlePath);
                TryDelete(voltPackage);
                _progressContainer.style.display = DisplayStyle.None;
                _uploadCts?.Dispose();
                _uploadCts = null;
                _forOther.SetLocked(false);
                RefreshState();
                ApplyForOther();
            }
        }

        /// <summary>Starts the Android build the last world build prepared (null when it wasn't asked for or couldn't be prepared).</summary>
        private Task<ParelQuestLocalResult> StartQuestBuild(bool forStandalone, string content, CancellationToken ct)
        {
            ParelQuestLocalJob job = forStandalone ? WorldBuilder.QuestJob : null;
            if (job == null) return null;
            Task<ParelQuestLocalResult> task = ParelQuestLocalBuild.BuildAsync(job, content, null, ct);
            RenderPlatformStatus();
            return task;
        }

        private const string QuestUpPrefix = "The Meta / Standalone VR version is up";

        /// <summary>
        /// Waits for the background Android build, then uploads its bundle and the world's scripts for it. Returns why the
        /// Meta / Standalone VR version isn't up (or what to look at), or null when it is up cleanly. Only cancelling
        /// throws: the PC version is up already.
        /// </summary>
        private async Task<string> FinishQuestAsync(Task<ParelQuestLocalResult> build, string prepareError, string worldId, float from, float to, CancellationToken ct)
        {
            if (build == null) return "The Meta / Standalone VR version wasn't built: " + (prepareError ?? "it couldn't be prepared") + ". Publish again to retry.";
            while (!build.IsCompleted)
            {
                _progressStatus.text = "Meta / Standalone VR (on this PC, in the background): " + (ParelQuestLocalBuild.RunningStatus ?? "building...");
                _progressBar.value = from;
                await Task.Delay(500);
            }
            ParelQuestLocalResult result = await build;
            RenderPlatformStatus();
            if (!result.success)
                return "The Meta / Standalone VR version wasn't built: " + result.error + "\nThe Console lists what Unity reported for Android (the [Meta / Standalone VR] lines).";
            try
            {
                byte[] bytes = File.ReadAllBytes(result.bundlePath);
                var progress = new Progress<float>(p =>
                {
                    _progressBar.value = from + p * (to - from);
                    _progressStatus.text = $"Uploading Meta / Standalone VR bundle... {(int)(p * 100)}%";
                });
                WorldResponse uploaded = await WorldApiClient.UploadBundleAsync(worldId, "android", bytes, progress, ct);
                if (uploaded == null || !uploaded.success) throw new Exception(uploaded?.message ?? "Unknown upload error.");
                // The scripts travel with each platform's bundle: ParelVR checks a package against the bundle it came with.
                string scripts = WorldBuilder.PackageScripts?.Invoke(result.bundlePath, "android");
                if (scripts != null && WorldBuilder.AfterBundleUploaded != null)
                {
                    _progressStatus.text = "Uploading scripts for Meta / Standalone VR...";
                    await WorldBuilder.AfterBundleUploaded(worldId, "android", result.bundlePath, ct);
                }
                return result.Errors > 0
                    ? QuestUpPrefix + $", with {result.Errors} error(s) from Unity's Android build: they're in the Console and under Validation."
                    : null;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                string note = "The Meta / Standalone VR version was built but not uploaded: " + ex.Message + " Publish again to retry.";
                Debug.LogWarning("[WorldsTab] " + note);
                return note;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
