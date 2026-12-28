using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.AvatarSDK;
using ParelVR.SDK.Avatars.Build;
using ParelVR.SDK.Avatars.Tools;
using ParelVR.SDK.Avatars.Validation;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Build.Protected;
using ParelVR.SDK.Core.Auth;
using ParelVR.SDK.Core.ControlPanel;
using ParelVR.SDK.Core.Http;
using ParelVR.SDK.Core.Settings;
using ParelVR.SDK.Core.Util;
using ParelVR.SDK.Core.Validation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ParelVR.SDK.Avatars.UI
{
    /// <summary>
    /// The avatar Builder and Content Manager tabs of the ParelVR SDK Control Panel, laid out like
    /// other SDKs' panels.
    /// Builder: pick an avatar in the open scenes, fill in its details and thumbnail, work through
    /// the Validations list, then Build &amp; Test (local only) or Build &amp; Publish.
    /// Content Manager: every avatar you've uploaded with its visibility, platforms and performance,
    /// plus Copy ID / Attach / Delete.
    /// </summary>
    public abstract partial class AvatarsTab : IParelTab
    {
        private readonly bool _contentMode;

        protected AvatarsTab(bool contentMode)
        {
            _contentMode = contentMode;
        }

        public string TabName => _contentMode ? "Content Manager" : "Builder";
        public int TabOrder => _contentMode ? 20 : 10;
        public ParelProjectType RequiredMode => ParelProjectType.Avatar;

        // Shared between the Builder and Content Manager tabs.
        private static ParelAvatarDescriptor _pendingSelection;
        private static ParelAvatarDescriptor _builderSelection;
        private static event Action ContentInvalidated;
        private static event Action SelectionRequested;

        /// <summary>Opens the Control Panel's Builder with this avatar selected.</summary>
        public static void SelectAvatar(ParelAvatarDescriptor descriptor)
        {
            _pendingSelection = descriptor;
            if (descriptor != null) Remember(descriptor);
            ParelControlPanel.ShowTab("Builder");
            SelectionRequested?.Invoke();
        }

        private const string SelectedAvatarKey = "ParelVR.SDK.Avatars.SelectedAvatar";
        private const long MaxWindowsBundleBytes = 1024L * 1024 * 1024;
        private const int MaxThumbnailBytes = 8 * 1024 * 1024;
        private const int MaxTags = 10;

        private static readonly string[] VisibilityLabels = { "Private", "Public", "Friends Only" };
        private static readonly string[] VisibilityValues = { "private", "public", "friends-only" };
        private static readonly string[] WarningLabels =
        {
            "Sexually Suggestive", "Adult Languages and Themes", "Graphic Violence", "Excessive Gore", "Extreme Horror",
        };

        private static readonly Color FrameColor = new Color(0.08f, 0.08f, 0.11f, 1f);

        // Ticked once per editor session.
        private static bool _rightsAccepted;

        // ---- UI ------------------------------------------------------------------------------
        private VisualElement _container;
        private VisualElement _builderPage;
        private VisualElement _contentPage;

        private VisualElement _setupCard;
        private VisualElement _builderBody;
        private VisualElement _buildCard;
        private DropdownField _avatarDropdown;
        private Image _thumbImage;
        private Label _publishTitle;
        private Label _blueprintLabel;
        private Button _detachButton;
        private VisualElement _statPills;
        private Label _statLine;
        private TextField _nameField;
        private TextField _descriptionField;
        private DropdownField _visibilityField;
        private TextField _tagInput;
        private VisualElement _tagsRow;
        private readonly List<Toggle> _warningToggles = new List<Toggle>();
        private Label _validationSummary;
        private Button _fixAllButton;
        private VisualElement _validationList;
        private Toggle _platformPc;
        private Toggle _platformStandalone;
        private Label _platformStatus;
        private Toggle _rightsToggle;
        private Button _testButton;
        private Button _publishButton;
        private ParelUploadForOther _forOther;
        private VisualElement _progressCard;
        private Label _progressLabel;
        private ProgressBar _progressBar;
        private Button _cancelButton;

        private TextField _searchField;
        private Label _contentStatus;
        private VisualElement _contentList;

        // ---- State ---------------------------------------------------------------------------
        private readonly List<ParelAvatarDescriptor> _descriptors = new List<ParelAvatarDescriptor>();
        private ParelAvatarDescriptor _current;
        private string _currentBlueprint;
        private AvatarRecord _existingRecord;
        private string _otherVisibility;
        private bool _blueprintMissing;
        private int _recordRequest;
        private readonly List<string> _tags = new List<string>();
        private Texture2D _pendingTexture;
        private byte[] _pendingThumbnail;
        private bool _pendingThumbnailIsPng;
        private ValidationReport _report;
        private ParelAvatarPerformance _performance;
        private bool _busy;
        private CancellationTokenSource _cts;
        private bool _refreshQueued;
        private bool _subscribed;
        private List<AvatarRecord> _myAvatars;
        private int _contentRequest;

        // =========================================================================================
        // IParelTab
        // =========================================================================================

        public void BuildUI(VisualElement container)
        {
            _container = container;

            var root = new VisualElement();
            root.style.flexGrow = 1;
            container.Add(root);

            if (_contentMode)
            {
                _contentPage = new VisualElement();
                root.Add(_contentPage);
                BuildContentPage(_contentPage);
            }
            else
            {
                _builderPage = new VisualElement();
                root.Add(_builderPage);
                BuildBuilderPage(_builderPage);
            }

            container.RegisterCallback<AttachToPanelEvent>(_ => Subscribe());
            container.RegisterCallback<DetachFromPanelEvent>(_ => Unsubscribe());
            Subscribe();
        }

        public void OnShown()
        {
            if (_contentMode)
            {
                if (_myAvatars == null) _ = RefreshContentAsync();
                else RenderContent();
            }
            else
            {
                RefreshAvatars();
            }
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            EditorApplication.hierarchyChanged += QueueRefresh;
            Undo.undoRedoPerformed += QueueRefresh;
            ObjectChangeEvents.changesPublished += OnObjectChangesPublished;
            ParelSession.OnSessionChanged += OnSessionChanged;
            ContentInvalidated += OnContentInvalidated;
            SelectionRequested += OnSelectionRequested;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EditorApplication.hierarchyChanged -= QueueRefresh;
            Undo.undoRedoPerformed -= QueueRefresh;
            ObjectChangeEvents.changesPublished -= OnObjectChangesPublished;
            ParelSession.OnSessionChanged -= OnSessionChanged;
            ContentInvalidated -= OnContentInvalidated;
            SelectionRequested -= OnSelectionRequested;
        }

        private void OnContentInvalidated()
        {
            _myAvatars = null;
            if (_contentMode && IsVisible()) _ = RefreshContentAsync();
        }

        private void OnSelectionRequested()
        {
            if (!_contentMode) QueueRefresh();
        }

        /// <summary>False while this tab (or the Control Panel) is hidden.</summary>
        private bool IsVisible()
        {
            if (_container == null || _container.panel == null) return false;
            for (VisualElement e = _container; e != null; e = e.parent)
            {
                if (e.style.display.value == DisplayStyle.None) return false;
            }
            return true;
        }

        private void OnObjectChangesPublished(ref ObjectChangeEventStream stream) => QueueRefresh();

        private void OnSessionChanged()
        {
            _myAvatars = null;
            _existingRecord = null;
            _currentBlueprint = null;
            if (ParelSession.IsLoggedIn) QueueRefresh();
        }

        /// <summary>Coalesces scene / inspector changes into one refresh on the next editor tick.</summary>
        private void QueueRefresh()
        {
            if (_refreshQueued) return;
            _refreshQueued = true;
            EditorApplication.delayCall += () =>
            {
                _refreshQueued = false;
                if (_busy || !IsVisible()) return; // OnShown refreshes when the tab comes back
                if (_contentMode) RenderContent();
                else RefreshAvatars();
            };
        }

        // =========================================================================================
        // Builder -- layout
        // =========================================================================================

        private void BuildBuilderPage(VisualElement page)
        {
            // ---- No avatar in the scene yet ------------------------------------------------------
            _setupCard = Card(page);
            _setupCard.Add(Title("No Avatar in the Scene"));
            _setupCard.Add(Hint("Drag your avatar model into the scene (its Rig set to Humanoid), select it in the Hierarchy and click below. ParelVR adds a Parel Avatar Descriptor and fills in the view point, lip sync and blinking for you."));
            Button setup = new Button(SetUpSelectedObject) { text = "Set Up Selected Object as Avatar" };
            setup.AddToClassList("bk-btn");
            setup.AddToClassList("bk-btn-primary");
            setup.style.marginTop = 10;
            _setupCard.Add(setup);
            VisualElement otherType = Row();
            otherType.style.marginTop = 10;
            Label otherHint = Hint("Making a world instead? This project is set to Avatar Project (Settings > Project Type).");
            otherHint.style.marginTop = 0;
            otherHint.style.flexGrow = 1;
            otherHint.style.flexShrink = 1;
            otherType.Add(otherHint);
            otherType.Add(SmallButton("Switch to World Project", () => ParelModeManager.SetMode(ParelProjectType.World)));
            _setupCard.Add(otherType);

            _builderBody = new VisualElement();
            page.Add(_builderBody);

            // ---- Avatar picker ------------------------------------------------------------------
            VisualElement pickCard = Card(_builderBody);
            VisualElement pickRow = Row();
            Label pickLabel = Bold("Selected Avatar");
            pickLabel.style.width = 120;
            pickLabel.style.marginBottom = 0;
            pickRow.Add(pickLabel);
            _avatarDropdown = new DropdownField();
            _avatarDropdown.style.flexGrow = 1;
            _avatarDropdown.RegisterValueChangedCallback(_ => OnAvatarPicked());
            pickRow.Add(_avatarDropdown);
            pickRow.Add(SmallButton("Select", () =>
            {
                if (_current == null) return;
                Selection.activeGameObject = _current.gameObject;
                EditorGUIUtility.PingObject(_current.gameObject);
            }));
            pickCard.Add(pickRow);

            // ---- Thumbnail + summary -------------------------------------------------------------
            VisualElement infoCard = Card(_builderBody);
            VisualElement infoRow = Row();
            infoRow.style.alignItems = Align.FlexStart;

            var thumbColumn = new VisualElement();
            thumbColumn.style.width = 224;
            thumbColumn.style.flexShrink = 0;
            VisualElement frame = ThumbnailFrame(224, 168, out _thumbImage, "No thumbnail yet");
            thumbColumn.Add(frame);
            VisualElement thumbButtons = Row();
            thumbButtons.style.marginTop = 6;
            thumbButtons.Add(SmallButton("Portrait", CapturePortrait, true, 0));
            thumbButtons.Add(SmallButton("Scene View", CaptureSceneView, true));
            thumbButtons.Add(SmallButton("File...", PickThumbnailFile, true));
            thumbColumn.Add(thumbButtons);
            infoRow.Add(thumbColumn);

            var summary = new VisualElement();
            summary.style.flexGrow = 1;
            summary.style.flexShrink = 1;
            summary.style.marginLeft = 16;
            _publishTitle = Bold("New Avatar");
            _publishTitle.style.fontSize = 15;
            summary.Add(_publishTitle);
            _blueprintLabel = Hint(string.Empty);
            summary.Add(_blueprintLabel);
            _detachButton = SmallButton("Detach Blueprint ID", DetachBlueprint, false, 0);
            _detachButton.style.alignSelf = Align.FlexStart;
            _detachButton.style.marginTop = 4;
            _detachButton.style.display = DisplayStyle.None;
            summary.Add(_detachButton);
            _statPills = Row();
            _statPills.style.flexWrap = Wrap.Wrap;
            _statPills.style.marginTop = 10;
            summary.Add(_statPills);
            _statLine = Hint(string.Empty);
            summary.Add(_statLine);
            summary.Add(Hint("Portrait frames the avatar's head and shoulders automatically. Scene View uses whatever your Scene View camera is looking at. New avatars without a thumbnail get a Portrait when you publish."));
            infoRow.Add(summary);
            infoCard.Add(infoRow);

            // ---- Details --------------------------------------------------------------------------
            VisualElement details = Section(_builderBody, "Avatar Info");
            _nameField = new TextField { maxLength = 64 };
            _nameField.AddToClassList("bk-input");
            Prop(details, "Name *").Add(_nameField);

            _descriptionField = new TextField { multiline = true, maxLength = 1000 };
            _descriptionField.AddToClassList("bk-input");
            _descriptionField.style.minHeight = 54;
            _descriptionField.style.whiteSpace = WhiteSpace.Normal;
            Prop(details, "Description").Add(_descriptionField);

            _visibilityField = new DropdownField(new List<string>(VisibilityLabels), 0);
            Prop(details, "Visibility").Add(_visibilityField);
            details.Add(Hint("Everyone in game sees the avatar on you whatever its visibility. Private: only you can wear it. Friends Only: your friends can wear it too. Public: anyone can find and wear it."));

            VisualElement tagRow = Prop(details, "Tags");
            _tagInput = new TextField { maxLength = 32 };
            _tagInput.AddToClassList("bk-input");
            _tagInput.style.flexGrow = 1;
            _tagInput.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                AddTag();
                evt.StopPropagation();
            });
            tagRow.Add(_tagInput);
            tagRow.Add(SmallButton("Add", AddTag));
            _tagsRow = Row();
            _tagsRow.style.flexWrap = Wrap.Wrap;
            _tagsRow.style.marginBottom = 4;
            _tagsRow.style.marginLeft = 150;
            details.Add(_tagsRow);

            VisualElement warnings = Prop(details, "Content Warnings");
            warnings.style.flexDirection = FlexDirection.Column;
            foreach (string label in WarningLabels)
            {
                var toggle = new Toggle(label);
                _warningToggles.Add(toggle);
                warnings.Add(toggle);
            }

            // ---- Platforms --------------------------------------------------------------------------
            VisualElement platforms = Section(_builderBody, "Platforms");
            platforms.Add(Hint(ParelVR.SDK.Build.Quest.ParelQuestBuildMode.PlatformsHint));
            _platformPc = new Toggle(ParelPlatformTargets.PcLabel) { value = true };
            _platformStandalone = new Toggle(ParelPlatformTargets.StandaloneLabel) { value = true };
            _platformPc.RegisterValueChangedCallback(_ => RenderPlatformStatus());
            _platformStandalone.RegisterValueChangedCallback(_ => RenderPlatformStatus());
            platforms.Add(_platformPc);
            platforms.Add(_platformStandalone);
            // Automatic (background build) or Manual (switch to Android and publish), and the background build's CPU limit.
            platforms.Add(ParelVR.SDK.Build.Quest.ParelQuestBuildMode.CreateOptions(RenderPlatformStatus));
            _platformStatus = Hint(string.Empty);
            platforms.Add(_platformStatus);
            // While the standalone version builds in the background, its line follows what it's doing; a protected avatar's
            // server build is fetched again now and then.
            _platformStatus.schedule.Execute(() => { if (ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.IsRunning) RenderPlatformStatus(); }).Every(1000);
            _platformStatus.schedule.Execute(PollQuestStatus).Every(20000);

            // ---- Avatar Tools -----------------------------------------------------------------------
            VisualElement tools = Section(_builderBody, "Avatar Tools");
            tools.Add(Hint("Coming from another platform? Convert its bone physics and colliders to Motion Bones. That platform's SDK must be in the project while you convert."));
            tools.Add(SmallButton("Convert to Motion Bones", ConvertBonePhysics));

            // ---- Validations ------------------------------------------------------------------------
            VisualElement validation = Section(_builderBody, "Validations");
            VisualElement validationHeader = Row();
            validationHeader.Add(Spacer());
            _fixAllButton = SmallButton("Auto Fix All", FixAll);
            validationHeader.Add(_fixAllButton);
            validationHeader.Add(SmallButton("Re-check", () => Revalidate()));
            validation.Add(validationHeader);
            _validationSummary = Hint(string.Empty);
            validation.Add(_validationSummary);
            _validationList = new VisualElement();
            _validationList.style.marginTop = 6;
            validation.Add(_validationList);

            // ---- Build ------------------------------------------------------------------------------
            // The Build section is docked at the bottom of the window, under the scrolling page.
            VisualElement build = Card(ParelControlPanel.FooterFor(_container) ?? _builderBody);
            _buildCard = build;
            // A fold-out like the world panel's, so the docked footer can be made small (state remembered).
            var buildFold = new Foldout { text = "Build", value = EditorPrefs.GetBool(BuildFoldKey, true) };
            buildFold.Q<Toggle>()?.AddToClassList("bk-card-title");
            buildFold.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == buildFold) EditorPrefs.SetBool(BuildFoldKey, evt.newValue);
            });
            build.Add(buildFold);

            VisualElement rightsRow = Row();
            rightsRow.style.alignItems = Align.FlexStart;
            rightsRow.style.marginTop = 10;
            _rightsToggle = new Toggle { value = _rightsAccepted };
            _rightsToggle.RegisterValueChangedCallback(evt =>
            {
                _rightsAccepted = evt.newValue;
                UpdateButtons();
            });
            rightsRow.Add(_rightsToggle);
            var rightsText = new Label("The information provided above is accurate and I have the rights to upload this content to ParelVR.");
            rightsText.style.whiteSpace = WhiteSpace.Normal;
            rightsText.style.flexShrink = 1;
            rightsText.style.marginLeft = 4;
            rightsText.RegisterCallback<ClickEvent>(_ => _rightsToggle.value = !_rightsToggle.value);
            rightsRow.Add(rightsText);
            buildFold.Add(rightsRow);

            // Upload for someone else: build here, the other player approves before it goes to their account.
            _forOther = new ParelUploadForOther("avatar");
            _forOther.Changed += () =>
            {
                UpdateHeader();
                UpdateButtons();
            };
            buildFold.Add(_forOther);

            VisualElement buttons = Row();
            buttons.style.marginTop = 12;
            _testButton = new Button(() => _ = BuildAndTestAsync()) { text = "Build & Test" };
            _testButton.AddToClassList("bk-btn");
            _testButton.style.flexGrow = 1;
            _testButton.style.height = 34;
            buttons.Add(_testButton);
            _publishButton = new Button(() => _ = PublishAsync()) { text = "Build & Publish" };
            _publishButton.AddToClassList("bk-btn");
            _publishButton.AddToClassList("bk-btn-primary");
            _publishButton.style.flexGrow = 2;
            _publishButton.style.height = 34;
            _publishButton.style.marginLeft = 8;
            _publishButton.style.fontSize = 13;
            buttons.Add(_publishButton);
            buildFold.Add(buttons);

            // Name, description, visibility, tags and thumbnail, without building the avatar again.
            Button saveDetails = new Button(() => _ = SaveDetailsAsync()) { text = "Save Details (no rebuild)" };
            saveDetails.AddToClassList("bk-btn");
            saveDetails.style.height = 30;
            saveDetails.style.marginTop = 6;
            buildFold.Add(saveDetails);

            VisualElement testRow = Row();
            testRow.style.marginTop = 6;
            Label testHint = Hint("Build & Test only builds locally: launch ParelVR on this PC and the avatar is on your Avatars page as \"[Test] <name>\" -- only you see it.");
            testHint.style.flexShrink = 1;
            testHint.style.flexGrow = 1;
            testRow.Add(testHint);
            testRow.Add(SmallButton("Open Test Folder", () =>
            {
                Directory.CreateDirectory(ParelAvatarBuilder.TestAvatarFolder);
                EditorUtility.RevealInFinder(ParelAvatarBuilder.TestAvatarFolder);
            }));
            buildFold.Add(testRow);

            VisualElement simulatorRow = Row();
            simulatorRow.style.marginTop = 6;
            Label simulatorHint = Hint("Avatar Simulator: wear this avatar in play mode in the ParelVR Home Hub, with its Expressions Menu on the radial menu (R), gestures, Motion Bones and contacts. Nothing is uploaded.");
            simulatorHint.style.flexShrink = 1;
            simulatorHint.style.flexGrow = 1;
            simulatorRow.Add(simulatorHint);
            simulatorRow.Add(SmallButton("Test in Simulator", () =>
            {
                if (_current != null) Selection.activeGameObject = _current.gameObject;
                EditorApplication.ExecuteMenuItem("ParelVR SDK/Avatar Simulator/Test Avatar in Home Hub");
            }));
            buildFold.Add(simulatorRow);

            // ---- Progress (outside the body so it stays enabled while busy) ---------------------
            _progressCard = Card(page);
            _progressCard.style.display = DisplayStyle.None;
            VisualElement progressHeader = Row();
            _progressLabel = Bold("Working...");
            _progressLabel.style.flexGrow = 1;
            progressHeader.Add(_progressLabel);
            _cancelButton = SmallButton("Cancel", () => _cts?.Cancel());
            progressHeader.Add(_cancelButton);
            _progressCard.Add(progressHeader);
            _progressBar = new ProgressBar { lowValue = 0, highValue = 100 };
            _progressBar.style.marginTop = 8;
            _progressCard.Add(_progressBar);
        }

        // =========================================================================================
        // Builder -- avatar selection
        // =========================================================================================

        private void CollectDescriptors()
        {
            _descriptors.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    _descriptors.AddRange(root.GetComponentsInChildren<ParelAvatarDescriptor>(true));
                }
            }
        }

        private void RefreshAvatars()
        {
            if (_builderBody == null) return;
            CollectDescriptors();

            bool any = _descriptors.Count > 0;
            _setupCard.style.display = any ? DisplayStyle.None : DisplayStyle.Flex;
            _builderBody.style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
            if (_buildCard != null) _buildCard.style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
            if (!any)
            {
                _current = null;
                _report = null;
                UpdateButtons();
                return;
            }

            var names = new List<string>();
            var seen = new Dictionary<string, int>();
            foreach (ParelAvatarDescriptor descriptor in _descriptors)
            {
                string name = descriptor.gameObject.name;
                seen.TryGetValue(name, out int count);
                seen[name] = count + 1;
                names.Add(count == 0 ? name : $"{name} ({count + 1})");
            }
            _avatarDropdown.choices = names;

            ParelAvatarDescriptor pick = null;
            if (_pendingSelection != null && _descriptors.Contains(_pendingSelection)) pick = _pendingSelection;
            _pendingSelection = null;
            if (pick == null && _current != null && _descriptors.Contains(_current)) pick = _current;
            if (pick == null) pick = FindRemembered();
            if (pick == null) pick = _descriptors[0];

            _avatarDropdown.SetValueWithoutNotify(names[_descriptors.IndexOf(pick)]);
            SelectDescriptor(pick);
        }

        private ParelAvatarDescriptor FindRemembered()
        {
            string key = SessionState.GetString(SelectedAvatarKey, string.Empty);
            if (string.IsNullOrEmpty(key)) return null;
            foreach (ParelAvatarDescriptor descriptor in _descriptors)
            {
                if (GlobalObjectId.GetGlobalObjectIdSlow(descriptor).ToString() == key) return descriptor;
            }
            return null;
        }

        private static void Remember(ParelAvatarDescriptor descriptor)
        {
            GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(descriptor);
            if (id.identifierType != 0) SessionState.SetString(SelectedAvatarKey, id.ToString());
        }

        private void OnAvatarPicked()
        {
            int index = _avatarDropdown.index;
            if (index < 0 || index >= _descriptors.Count || _descriptors[index] == null) return;
            Remember(_descriptors[index]);
            SelectDescriptor(_descriptors[index]);
        }

        private void SelectDescriptor(ParelAvatarDescriptor descriptor)
        {
            bool changed = descriptor != _current || descriptor.BlueprintId != (_currentBlueprint ?? string.Empty);
            _current = descriptor;
            _builderSelection = descriptor;
            if (changed)
            {
                _currentBlueprint = descriptor.BlueprintId;
                ResetForm(descriptor);
            }
            UpdateHeader();
            Revalidate();
        }

        private void ResetForm(ParelAvatarDescriptor descriptor)
        {
            _existingRecord = null;
            _blueprintMissing = false;
            _nameField.SetValueWithoutNotify(descriptor.gameObject.name);
            _descriptionField.SetValueWithoutNotify(string.Empty);
            ShowVisibility(VisibilityValues[0]);
            _tags.Clear();
            RenderTags();
            foreach (Toggle toggle in _warningToggles) toggle.SetValueWithoutNotify(false);
            ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ShowPlatforms(_platformPc, _platformStandalone, true, true);
            RenderPlatformStatus();
            ClearPendingThumbnail();
            _thumbImage.image = null;

            int request = ++_recordRequest;
            if (!string.IsNullOrEmpty(descriptor.BlueprintId)) _ = LoadExistingAsync(descriptor.BlueprintId, request);
        }

        private async Task LoadExistingAsync(string avatarId, int request)
        {
            _blueprintLabel.text = $"Blueprint ID: {avatarId} (loading...)";
            try
            {
                AvatarRecord record = await AvatarApiClient.GetAvatarAsync(avatarId);
                if (request != _recordRequest) return;
                if (record == null)
                {
                    _blueprintMissing = true;
                    return;
                }
                _existingRecord = record;
                FillForm(record, request);
            }
            catch (ParelApiException ex) when (ex.StatusCode == 403 || ex.StatusCode == 404)
            {
                if (request == _recordRequest) _blueprintMissing = true;
            }
            catch (Exception ex)
            {
                if (request == _recordRequest) Debug.LogWarning($"[ParelVR SDK] Couldn't load avatar {avatarId}: {ex.Message}");
            }
            finally
            {
                if (request == _recordRequest)
                {
                    UpdateHeader();
                    RenderStats();
                }
            }
        }

        private void FillForm(AvatarRecord record, int request)
        {
            _nameField.SetValueWithoutNotify(record.name ?? string.Empty);
            _descriptionField.SetValueWithoutNotify(record.description ?? string.Empty);
            ShowVisibility(record.releaseStatus);

            _tags.Clear();
            if (record.tags != null) _tags.AddRange(record.tags.Where(t => !string.IsNullOrWhiteSpace(t)));
            RenderTags();

            var warnings = new HashSet<string>((record.contentWarnings ?? new List<string>()).Select(w => (w ?? string.Empty).ToLowerInvariant()));
            for (int i = 0; i < _warningToggles.Count; i++)
            {
                _warningToggles[i].SetValueWithoutNotify(warnings.Contains(WarningLabels[i].ToLowerInvariant()));
            }

            ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ShowPlatforms(_platformPc, _platformStandalone,
                ParelPlatformTargets.Has(record.targetPlatforms, ParelPlatformTargets.Pc), ParelPlatformTargets.Has(record.targetPlatforms, ParelPlatformTargets.Standalone));
            RenderPlatformStatus();

            if (_pendingTexture == null && !string.IsNullOrEmpty(record.thumbnailUrl))
            {
                LoadThumb(record.thumbnailUrl, texture =>
                {
                    if (request == _recordRequest && _pendingTexture == null) _thumbImage.image = texture;
                });
            }
        }

        /// <summary>
        /// An update sends the whole form, so the form has to hold the avatar's details first. Without them, saving
        /// would replace its name, description, visibility, tags and content warnings with the form's defaults.
        /// False when the creator has to look at the form again (or the details can't be had).
        /// </summary>
        private async Task<bool> EnsureDetailsLoadedAsync(ParelAvatarDescriptor descriptor, string title)
        {
            string avatarId = descriptor.BlueprintId;
            if (string.IsNullOrEmpty(avatarId) || _existingRecord != null || _blueprintMissing) return true;

            await LoadExistingAsync(avatarId, ++_recordRequest);
            if (_blueprintMissing) return true;
            EditorUtility.DisplayDialog(title, _existingRecord != null
                ? "This avatar's details had not loaded from ParelVR yet. They are in the form now: check them, then try again."
                : "This avatar's details couldn't be loaded from ParelVR. Saving now would replace its name, description, visibility, tags and " +
                  "content warnings with what the form shows, so nothing was sent. Check your connection and try again.", "OK");
            return false;
        }

        /// <summary>
        /// Cuts the avatar loose from the one it publishes to. The uploaded avatar is left as it is; the next
        /// publish makes a new one. What is typed in the form stays.
        /// </summary>
        private void DetachBlueprint()
        {
            if (_current == null || string.IsNullOrEmpty(_current.BlueprintId)) return;
            if (!EditorUtility.DisplayDialog("Detach Blueprint ID",
                    "This avatar will no longer be linked to " + _current.BlueprintId + ".\n\n" +
                    "The uploaded avatar is not deleted or changed. The next Build & Publish creates a new avatar. " +
                    "You can link it back from the Content Manager with Attach to Selected Avatar.",
                    "Detach", "Cancel")) return;

            ParelBlueprint.Detach(_current);
            _currentBlueprint = string.Empty; // the next refresh sees no change, so the form is not reset
            if (_otherVisibility != null) ShowVisibility(VisibilityValues[0]);
            _recordRequest++; // an answer still on its way belongs to the avatar that was detached
            _existingRecord = null;
            _blueprintMissing = false;
            UpdateHeader();
        }

        private void UpdateHeader()
        {
            if (_current == null) return;
            string avatarId = _current.BlueprintId;
            bool isNew = string.IsNullOrEmpty(avatarId);
            if (_detachButton != null) _detachButton.style.display = isNew ? DisplayStyle.None : DisplayStyle.Flex;

            if (isNew)
            {
                _publishTitle.text = "New Avatar";
                _blueprintLabel.text = "Blueprint ID: assigned the first time you publish.";
                _publishButton.text = "Build & Publish";
            }
            else
            {
                _publishTitle.text = _existingRecord != null ? "Update: " + _existingRecord.name : "Update Avatar";
                _blueprintLabel.text = _blueprintMissing
                    ? $"Blueprint ID: {avatarId} -- not found on your account. Publishing will offer to upload it as a new avatar."
                    : $"Blueprint ID: {avatarId}";
                _publishButton.text = "Build & Publish Update";
            }
            if (_forOther != null && _forOther.Enabled) _publishButton.text = "Build & Send Upload Request";
        }

        private void SetUpSelectedObject()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null || EditorUtility.IsPersistent(selected))
            {
                EditorUtility.DisplayDialog("Set Up Avatar", "Select your avatar in the Hierarchy first. If it isn't in the scene yet, drag the model in from the Project window.", "OK");
                return;
            }

            Animator animator = selected.GetComponentInParent<Animator>(true);
            if (animator == null) animator = selected.GetComponentInChildren<Animator>(true);
            GameObject root = animator != null ? animator.gameObject : selected;

            if (animator == null || !animator.isHuman)
            {
                bool proceed = EditorUtility.DisplayDialog(
                    "Not a Humanoid",
                    $"'{root.name}' isn't a Humanoid rig. ParelVR avatars need Rig > Animation Type set to Humanoid on the model's import settings.\n\nAdd the descriptor anyway?",
                    "Add Anyway",
                    "Cancel");
                if (!proceed) return;
            }

            ParelAvatarDescriptor descriptor = root.GetComponent<ParelAvatarDescriptor>();
            if (descriptor == null) descriptor = Undo.AddComponent<ParelAvatarDescriptor>(root);
            Undo.RecordObject(descriptor, "Auto Detect Avatar");
            descriptor.AutoDetect();
            EditorUtility.SetDirty(descriptor);
            EditorSceneManager.MarkSceneDirty(root.scene);

            _pendingSelection = descriptor;
            Remember(descriptor);
            RefreshAvatars();
        }

        // =========================================================================================
        // Builder -- avatar tools
        // =========================================================================================

        private void ConvertBonePhysics()
        {
            if (_current == null) return;

            GameObject root = _current.gameObject;
            if (!EditorUtility.DisplayDialog("Convert to Motion Bones",
                $"Replace the other platform's bone physics and colliders under '{root.name}' with Motion Bones (same settings) and remove the originals?",
                "Convert", "Cancel")) return;

            ParelBonePhysicsConverter.Convert(root, true,
                out int bones, out int colliders, out int found);
            if (found == 0)
            {
                EditorUtility.DisplayDialog("Convert to Motion Bones", "No bone physics from another platform were found on this avatar.", "OK");
                return;
            }

            if (root.scene.IsValid()) EditorSceneManager.MarkSceneDirty(root.scene);
            Revalidate();
            QueueRefresh();
            EditorUtility.DisplayDialog("Convert to Motion Bones",
                $"Converted {bones} bone chain(s) and {colliders} collider(s).", "OK");
        }

        // =========================================================================================
        // Builder -- validation, stats, tags, thumbnail
        // =========================================================================================

        private ValidationReport Revalidate()
        {
            _validationList.Clear();
            if (_current == null)
            {
                _report = null;
                UpdateButtons();
                return null;
            }

            _report = ParelAvatarDescriptorValidator.Validate(_current);
            _performance = ParelAvatarPerformance.Measure(_current.gameObject);
            RenderStats();

            List<ValidationIssue> issues = _report.Issues.OrderByDescending(i => (int)i.Level).ToList();
            int errors = issues.Count(i => i.Level == ValidationIssueLevel.Error);
            int warnings = issues.Count(i => i.Level == ValidationIssueLevel.Warning);
            int fixable = issues.Count(i => i.HasAutoFix);

            _validationSummary.text = errors == 0 && warnings == 0
                ? "No problems found -- this avatar is ready to build."
                : $"{errors} error(s), {warnings} warning(s). Errors must be fixed before you can build.";
            _fixAllButton.style.display = fixable > 1 ? DisplayStyle.Flex : DisplayStyle.None;

            foreach (ValidationIssue issue in issues)
            {
                VisualElement row = Row();
                row.style.marginTop = 6;
                string level = issue.Level == ValidationIssueLevel.Error ? "ERROR" : issue.Level == ValidationIssueLevel.Warning ? "WARNING" : "INFO";
                string pillClass = issue.Level == ValidationIssueLevel.Error ? "bk-pill-bad" : issue.Level == ValidationIssueLevel.Warning ? "bk-pill-warn" : "bk-pill-neutral";
                Label pill = Pill(level, pillClass);
                pill.style.width = 70;
                pill.style.marginBottom = 0;
                pill.style.marginRight = 10;
                row.Add(pill);

                var message = new Label(issue.Message);
                message.style.whiteSpace = WhiteSpace.Normal;
                message.style.flexShrink = 1;
                message.style.flexGrow = 1;
                row.Add(message);

                if (issue.Context != null)
                {
                    UnityEngine.Object context = issue.Context;
                    row.Add(SmallButton("Select", () =>
                    {
                        if (context == null) return;
                        Selection.activeObject = context is Component component ? component.gameObject : context;
                        EditorGUIUtility.PingObject(Selection.activeObject);
                    }));
                }
                if (issue.HasAutoFix)
                {
                    ValidationIssue captured = issue;
                    row.Add(SmallButton("Auto Fix", () =>
                    {
                        RunFix(captured);
                        Revalidate();
                    }));
                }
                _validationList.Add(row);
            }

            UpdateButtons();
            return _report;
        }

        private void FixAll()
        {
            if (_report == null) return;
            foreach (ValidationIssue issue in _report.Issues.Where(i => i.HasAutoFix).ToList()) RunFix(issue);
            Revalidate();
        }

        private static void RunFix(ValidationIssue issue)
        {
            try
            {
                issue.AutoFix();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ParelVR SDK] Auto Fix failed for \"{issue.Message}\": {ex.Message}");
            }
        }

        private void RenderStats()
        {
            if (_statPills == null) return;
            _statPills.Clear();
            if (_performance != null)
            {
                ParelAvatarPerformance.Rank rank = _performance.OverallRank;
                _statPills.Add(Pill(ParelAvatarPerformance.RankLabel(rank), RankPillClass(ParelAvatarPerformance.RankLabel(rank))));
                _statLine.text = $"{_performance.Triangles:N0} triangles  ·  {_performance.MaterialSlots} material slots  ·  {_performance.SkinnedMeshes} skinned meshes  ·  {_performance.Bones} bones";
            }
            if (_existingRecord != null)
            {
                _statPills.Add(Pill(VisibilityLabel(_existingRecord.releaseStatus), VisibilityPillClass(_existingRecord.releaseStatus)));
                AddPlatformPills(_statPills, _existingRecord);
            }
            RenderPlatformStatus();
        }

        /// <summary>PC when it has a PC build; the Meta / Standalone VR version with where its conversion is at.</summary>
        private static void AddPlatformPills(VisualElement pills, AvatarRecord record)
        {
            if (HasBuild(record.platforms?.windows) && ParelPlatformTargets.Has(record.targetPlatforms, ParelPlatformTargets.Pc))
                pills.Add(Pill("PC", "bk-pill-accent"));
            if (!ParelPlatformTargets.Has(record.targetPlatforms, ParelPlatformTargets.Standalone)) return;
            ParelQuestConversionRecord quest = record.questConversion;
            if (HasBuild(record.platforms?.android)) pills.Add(Pill("Standalone", "bk-pill-accent"));
            else if (quest != null && quest.InProgress) pills.Add(Pill("Standalone: " + quest.Label, "bk-pill-neutral"));
            else if (quest != null && quest.Failed) pills.Add(Pill("Standalone failed", "bk-pill-bad"));
        }

        /// <summary>Starts the Android build the avatar build prepared (null when it couldn't be prepared: result.QuestJobError).</summary>
        private Task<ParelVR.SDK.Build.Quest.ParelQuestLocalResult> StartQuestBuild(ParelAvatarBuildResult windows, string content, CancellationToken ct)
        {
            if (windows?.QuestJob == null) return null;
            Task<ParelVR.SDK.Build.Quest.ParelQuestLocalResult> task = ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.BuildAsync(windows.QuestJob, content, null, ct);
            RenderPlatformStatus();
            return task;
        }

        /// <summary>
        /// Waits for the background Android build, then uploads its bundle. Returns the record the upload answered with
        /// (or null) and what to tell the creator (null when it went up cleanly). Only cancelling throws.
        /// </summary>
        private async Task<(AvatarRecord record, string note)> FinishQuestAsync(Task<ParelVR.SDK.Build.Quest.ParelQuestLocalResult> build, string prepareError,
            string avatarId, float from, float to, CancellationToken ct)
        {
            if (build == null) return (null, "The Meta / Standalone VR version wasn't built: " + (prepareError ?? "it couldn't be prepared") + ". Publish again to retry.");
            while (!build.IsCompleted)
            {
                SetProgress(from, "Meta / Standalone VR (on this PC, in the background): " + (ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.RunningStatus ?? "building..."));
                await Task.Delay(500);
            }
            ParelVR.SDK.Build.Quest.ParelQuestLocalResult result = await build;
            RenderPlatformStatus();
            if (!result.success)
                return (null, "The Meta / Standalone VR version wasn't built: " + result.error + "\nThe Console lists what Unity reported for Android (the [Meta / Standalone VR] lines).");
            try
            {
                byte[] bytes = File.ReadAllBytes(result.bundlePath);
                AvatarResponse uploaded = await AvatarApiClient.UploadBundleAsync(avatarId, "android", bytes,
                    new Progress<float>(p => SetProgress(from + p * (to - from), $"Uploading Meta / Standalone VR build... {(int)(p * 100)}%")), ct);
                AvatarRecord record = uploaded?.avatar != null && !string.IsNullOrEmpty(uploaded.avatar.id) ? uploaded.avatar : null;
                string note = $"Meta / Standalone VR version built on this PC ({EditorUtility.FormatBytes(result.bundleBytes)}" +
                              (string.IsNullOrEmpty(result.rank) ? ")." : ", " + result.rank + ").");
                if (result.Errors > 0) note += $" Unity's Android build reported {result.Errors} error(s): they're in the Console and under Validation.";
                return (record, note);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                return (null, "The Meta / Standalone VR version was built but not uploaded: " + ex.Message + " Publish again to retry.");
            }
        }

        private bool _pollingQuest;

        private async void PollQuestStatus()
        {
            AvatarRecord record = _existingRecord;
            if (_pollingQuest || record == null || record.questConversion == null || !record.questConversion.InProgress || !ParelSession.IsLoggedIn) return;
            _pollingQuest = true;
            try
            {
                ParelQuestApiClient.QuestResponse answer = await ParelQuestApiClient.GetStatusAsync(ParelQuestApiClient.Avatars, record.id);
                if (answer != null && _existingRecord == record)
                {
                    record.questConversion = answer.questConversion;
                    if (record.questConversion != null && record.questConversion.Done)
                    {
                        // The new build changed the record (platforms, performance): load it again.
                        AvatarRecord fresh = await AvatarApiClient.GetAvatarAsync(record.id);
                        if (fresh != null && _existingRecord == record) _existingRecord = fresh;
                    }
                    RenderStats();
                }
            }
            catch (Exception)
            {
                // Offline or signed out: the next tick tries again.
            }
            finally
            {
                _pollingQuest = false;
            }
        }

        private List<string> SelectedTargets() =>
            ParelPlatformTargets.From(_platformPc.value || ParelVR.SDK.Build.Quest.ParelQuestBuildMode.NeedsPc(_platformStandalone.value), _platformStandalone.value);

        /// <summary>The line under the platform toggles: where the standalone version is at, or what turning it on does.</summary>
        private void RenderPlatformStatus()
        {
            ParelVR.SDK.Build.Quest.ParelQuestBuildMode.HoldPc(_platformPc, _platformStandalone.value);
            if (_platformStatus == null) return;
            bool pc = _platformPc.value;
            bool standalone = _platformStandalone.value;
            string text;
            bool questBad = false;
            if (!pc && !standalone) text = "Pick at least one platform.";
            else if (ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ConvertedStatus(standalone) is string converted) text = converted;
            else if (ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ManualStatus("avatar", pc, standalone) is string manual) text = manual;
            else if (!standalone) text = "Meta / Standalone VR players won't be able to wear or see this avatar.";
            else text = ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.StatusLine(ParelVR.SDK.Build.Quest.ParelQuestSource.AvatarKind, _current != null ? _current.gameObject.name : null, out questBad);
            _platformStatus.text = text;
            _platformStatus.EnableInClassList("bk-text-bad", (!pc && !standalone) || (questBad && standalone));
        }

        private void UpdateButtons()
        {
            if (_testButton == null) return;
            bool canBuild = !_busy && _current != null && _report != null && _report.CanBuild;
            _testButton.SetEnabled(canBuild);
            _publishButton.SetEnabled(canBuild && _rightsAccepted && (_forOther == null || !_forOther.Enabled || _forOther.Ready));
        }

        private void AddTag()
        {
            string tag = (_tagInput.value ?? string.Empty).Trim().ToLowerInvariant();
            if (tag.Length == 0) return;
            if (_tags.Count >= MaxTags)
            {
                EditorUtility.DisplayDialog("Tags", $"An avatar can have up to {MaxTags} tags.", "OK");
                return;
            }
            if (!_tags.Contains(tag)) _tags.Add(tag);
            _tagInput.SetValueWithoutNotify(string.Empty);
            RenderTags();
        }

        private void RenderTags()
        {
            _tagsRow.Clear();
            foreach (string tag in _tags)
            {
                string captured = tag;
                Label pill = Pill(tag + "   ×", "bk-pill-neutral");
                pill.tooltip = "Remove tag";
                pill.RegisterCallback<ClickEvent>(_ =>
                {
                    _tags.Remove(captured);
                    RenderTags();
                });
                _tagsRow.Add(pill);
            }
        }

        private void CapturePortrait()
        {
            if (_current == null) return;
            Texture2D texture = ParelAvatarThumbnail.CapturePortrait(_current.gameObject);
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Thumbnail", "Couldn't render the avatar.", "OK");
                return;
            }
            SetPendingThumbnail(texture, texture.EncodeToJPG(92), false);
        }

        private void CaptureSceneView()
        {
            Texture2D texture = ParelAvatarThumbnail.CaptureSceneView();
            if (texture == null)
            {
                EditorUtility.DisplayDialog("Thumbnail", "Open a Scene View and frame your avatar the way you want the picture first.", "OK");
                return;
            }
            SetPendingThumbnail(texture, texture.EncodeToJPG(92), false);
        }

        private void PickThumbnailFile()
        {
            string path = EditorUtility.OpenFilePanel("Choose Thumbnail", string.Empty, "png,jpg,jpeg");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                bool png = bytes.Length > 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
                bool jpg = bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
                var texture = new Texture2D(2, 2);
                if ((!png && !jpg) || !texture.LoadImage(bytes))
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                    EditorUtility.DisplayDialog("Thumbnail", "That file isn't a PNG or JPEG image.", "OK");
                    return;
                }
                if (bytes.Length > MaxThumbnailBytes)
                {
                    bytes = texture.EncodeToJPG(90);
                    png = false;
                }
                SetPendingThumbnail(texture, bytes, png);
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Thumbnail", "Couldn't read that file:\n" + ex.Message, "OK");
            }
        }

        private void SetPendingThumbnail(Texture2D texture, byte[] bytes, bool isPng)
        {
            ClearPendingThumbnail();
            _pendingTexture = texture;
            _pendingThumbnail = bytes;
            _pendingThumbnailIsPng = isPng;
            _thumbImage.image = texture;
        }

        private void ClearPendingThumbnail()
        {
            if (_pendingTexture != null) UnityEngine.Object.DestroyImmediate(_pendingTexture);
            _pendingTexture = null;
            _pendingThumbnail = null;
            _pendingThumbnailIsPng = false;
        }

        // =========================================================================================
        // Builder -- Build & Test / Build & Publish
        // =========================================================================================

        private bool CanStartBuild(out ParelAvatarDescriptor descriptor)
        {
            descriptor = _current;
            if (_busy) return false;
            if (descriptor == null)
            {
                EditorUtility.DisplayDialog("ParelVR SDK", "Pick an avatar first.", "OK");
                return false;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("ParelVR SDK", "Exit Play Mode before building an avatar.", "OK");
                return false;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorUtility.DisplayDialog("ParelVR SDK", "Unity is still compiling or importing. Try again when it's done.", "OK");
                return false;
            }
            ValidationReport report = Revalidate();
            if (report == null || !report.CanBuild)
            {
                EditorUtility.DisplayDialog("ParelVR SDK", "Fix the errors listed under Validations first.", "OK");
                return false;
            }
            return true;
        }

        private async Task BuildAndTestAsync()
        {
            if (!CanStartBuild(out ParelAvatarDescriptor descriptor)) return;
            string avatarName = string.IsNullOrWhiteSpace(_nameField.value) ? descriptor.gameObject.name : _nameField.value.Trim();

            BeginBusy("Building test avatar...", false);
            try
            {
                string path = ParelAvatarBuilder.TestAvatarPath(avatarName);
                ParelAvatarBuildResult result = await ParelVR.SDK.Build.OutsidePlayerLoop.Run(
                    () => ParelAvatarBuilder.Build(descriptor, BuildTarget.StandaloneWindows64, path));
                SetProgress(100, "Test build ready");

                string rank = result.Performance != null ? ParelAvatarPerformance.RankLabel(result.Performance.OverallRank) : "Unknown";
                string message = $"'{avatarName}' is ready to test.\n\nIn ParelVR on this PC, open the Avatars page -- it's at the top of the list as \"[Test] {avatarName}\". Only you can see it; nothing was uploaded.\n\nSize: {EditorUtility.FormatBytes(result.BundleBytes)}    Performance: {rank}";
                if (result.RemovedComponents.Count > 0) message += "\n\nLeft out of the build: " + string.Join(", ", result.RemovedComponents.Distinct());
                if (result.Notes.Count > 0) message += "\n\nAvatar Tools:\n" + string.Join("\n", result.Notes.Distinct());
                EditorUtility.DisplayDialog("Build & Test", message, "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ParelVR SDK] Avatar test build failed: " + ex);
                EditorUtility.DisplayDialog("Build Failed", ex.Message, "OK");
            }
            finally
            {
                EndBusy();
                QueueRefresh();
            }
        }

        private async Task SaveDetailsAsync()
        {
            ParelAvatarDescriptor descriptor = _current;
            if (_busy || descriptor == null) return;
            string avatarId = descriptor.BlueprintId;
            if (string.IsNullOrEmpty(avatarId))
            {
                EditorUtility.DisplayDialog("Save Details", "This avatar hasn't been published yet: use Build & Publish first.", "OK");
                return;
            }
            if (!await EnsureDetailsLoadedAsync(descriptor, "Save Details")) return;
            string avatarName = (_nameField.value ?? string.Empty).Trim();
            if (avatarName.Length == 0)
            {
                EditorUtility.DisplayDialog("Save Details", "Give your avatar a name first.", "OK");
                return;
            }
            BeginBusy("Saving details...", false);
            try
            {
                var request = new AvatarApiClient.AvatarDetailsRequest
                {
                    name = avatarName,
                    description = _descriptionField.value ?? string.Empty,
                    releaseStatus = SelectedVisibility(),
                    tags = new List<string>(_tags),
                    contentWarnings = SelectedWarnings(),
                };
                AvatarRecord record = await AvatarApiClient.UpdateAvatarDetailsAsync(avatarId, request);
                if (_pendingThumbnail != null)
                {
                    SetProgress(70, "Uploading thumbnail...");
                    AvatarResponse image = await AvatarApiClient.UploadImageAsync(avatarId, _pendingThumbnail, _pendingThumbnailIsPng);
                    if (image?.avatar != null && !string.IsNullOrEmpty(image.avatar.id)) record = image.avatar;
                    ForgetCachedThumbnail(record, image);
                    _pendingThumbnail = null;
                }
                SetProgress(100, "Saved");
                if (record != null) _existingRecord = record;
                EditorUtility.DisplayDialog("Saved", $"'{avatarName}' details saved. The avatar itself was not rebuilt.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AvatarsTab] Save details failed: {ex.Message}");
                EditorUtility.DisplayDialog("Save Error", ex.Message, "OK");
            }
            finally
            {
                EndBusy();
            }
        }

        private async Task PublishAsync()
        {
            if (!CanStartBuild(out ParelAvatarDescriptor descriptor)) return;

            string avatarName = (_nameField.value ?? string.Empty).Trim();
            if (avatarName.Length == 0)
            {
                EditorUtility.DisplayDialog("Build & Publish", "Give your avatar a name first.", "OK");
                return;
            }
            if (!_rightsAccepted)
            {
                EditorUtility.DisplayDialog("Build & Publish", "Tick the box confirming you have the rights to upload this avatar.", "OK");
                return;
            }
            if (!ParelSession.IsLoggedIn || !await ParelSession.ValidateAsync(force: true))
            {
                EditorUtility.DisplayDialog("Build & Publish", "Sign in to the ParelVR SDK first" + (string.IsNullOrEmpty(ParelSession.EndedReason) ? "." : ": your session has ended."), "OK");
                return;
            }

            List<string> targets = SelectedTargets();
            bool forPc = targets.Contains(ParelPlatformTargets.Pc);
            bool forStandalone = targets.Contains(ParelPlatformTargets.Standalone);
            if (targets.Count == 0)
            {
                EditorUtility.DisplayDialog("Build & Publish", "Pick at least one platform under Platforms.", "OK");
                return;
            }

            // Protected content by another creator: the project only has stand-ins, so ParelVR's build server builds it.
            List<ParelLockedMap> locked = ParelLocked.MapsUsedBy(descriptor.gameObject);
            bool serverBuild = locked.Count > 0;

            // Manual Meta / Standalone VR builds: on Android this editor builds the headset version itself and only that
            // goes up (the PC version keeps its last upload); on PC only the PC version goes up.
            bool forOther = _forOther != null && _forOther.Enabled;
            // Upload for someone else makes a new avatar on their account: this one's details are not sent anywhere.
            if (!forOther && !await EnsureDetailsLoadedAsync(descriptor, "Build & Publish")) return;
            bool manualMode = ParelVR.SDK.Build.Quest.ParelQuestBuildMode.Manual && !serverBuild && !forOther;
            bool androidHere = manualMode && ParelVR.SDK.Build.Quest.ParelQuestBuildMode.EditorOnAndroid;
            if (androidHere && !forStandalone)
            {
                EditorUtility.DisplayDialog("Build & Publish", $"This project is on Android. Turn on {ParelPlatformTargets.StandaloneLabel} to publish its version, or switch the project to PC to publish the PC / PCVR version.", "OK");
                return;
            }
            bool manualLater = manualMode && !androidHere && forStandalone;
            if (androidHere)
            {
                forPc = false;
                forStandalone = false; // no background build: the bundle built here is the headset version
            }
            else if (manualLater) forStandalone = false;
            // Converted: the server makes the headset version from the PC build; nothing is built here for it.
            if (ParelVR.SDK.Build.Quest.ParelQuestBuildMode.Converted && !serverBuild) forStandalone = false;

            // Everything else gets its Meta / Standalone VR version built on this PC, in the background.
            if (forStandalone && !serverBuild && !ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.AndroidSupportInstalled)
            {
                string missing = ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.AndroidSupportMissingMessage;
                if (!forPc)
                {
                    EditorUtility.DisplayDialog("Meta / Standalone VR", missing, "OK");
                    return;
                }
                if (!EditorUtility.DisplayDialog("Meta / Standalone VR", missing +
                        "\n\nPublish for PC / PCVR only for now? Headset players keep the avatar's previous Meta / Standalone VR version, if it has one.", "Publish PC Only", "Cancel"))
                    return;
                forStandalone = false;
            }
            if (forStandalone && !serverBuild && ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.IsRunning)
            {
                EditorUtility.DisplayDialog("Meta / Standalone VR", "A Meta / Standalone VR build is still running in the background. Publish again when it's done.", "OK");
                return;
            }

            if (_forOther != null && _forOther.Enabled)
            {
                if (!_forOther.Ready)
                {
                    EditorUtility.DisplayDialog("Upload for Someone Else", "Pick the player you're uploading for, or turn off \"Upload for someone else\".", "OK");
                    return;
                }
                if (serverBuild)
                {
                    EditorUtility.DisplayDialog("Upload for Someone Else", "This avatar uses protected content by another creator, so it can't be uploaded for someone else. Turn off \"Upload for someone else\" to publish it to your own account.", "OK");
                    return;
                }
                await PublishForSomeoneElseAsync(descriptor, avatarName, targets);
                return;
            }

            string workDir = Path.Combine(Path.GetTempPath(), "ParelVRAvatarUpload", Guid.NewGuid().ToString("N"));
            var notes = new List<string>();

            BeginBusy("Building...", true);
            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            try
            {
                // 1. Build first so a broken build never leaves an empty avatar on your account. One PC build; with
                //    Meta / Standalone VR on, what it was built from goes to the background Android project, whose build
                //    runs while the PC version uploads.
                if (serverBuild)
                {
                    foreach (ParelLockedMap map in locked)
                    {
                        ParelProtectedKeyInfo access = await ParelCopyrightApiClient.GetKeyAsync(map.keyId, ct);
                        if (access == null || !access.MayPublish)
                        {
                            string who = string.IsNullOrEmpty(map.owner) ? "its creator" : map.owner;
                            throw new Exception(access != null && access.access == "blacklisted"
                                ? $"This avatar uses '{map.name}', protected by {who}, and they haven't allowed you to publish it."
                                : $"This avatar uses '{map.name}', protected by {who}. You can publish it once they approve you (you're on their pending list).");
                        }
                    }
                }
                bool questLocal = forStandalone && !serverBuild;
                BuildTarget buildTarget = androidHere ? BuildTarget.Android : BuildTarget.StandaloneWindows64;
                ParelAvatarBuildResult windows = await ParelVR.SDK.Build.OutsidePlayerLoop.Run(
                    () => ParelAvatarBuilder.Build(descriptor, buildTarget, Path.Combine(workDir, androidHere ? "android.bundle" : "windows.bundle"), questLocal));
                if (forPc && windows.BundleBytes > MaxWindowsBundleBytes)
                {
                    throw new Exception($"The PC build is {EditorUtility.FormatBytes(windows.BundleBytes)}; the limit is {EditorUtility.FormatBytes(MaxWindowsBundleBytes)}. Lower texture sizes or remove unused meshes.");
                }
                Task<ParelVR.SDK.Build.Quest.ParelQuestLocalResult> questBuild = questLocal ? StartQuestBuild(windows, descriptor.gameObject.name, ct) : null;
                if (windows.RemovedComponents.Count > 0)
                {
                    notes.Add("Left out of the upload: " + string.Join(", ", windows.RemovedComponents.Distinct()));
                }
                if (windows.Notes.Count > 0) notes.Add("Avatar Tools:\n" + string.Join("\n", windows.Notes.Distinct()));

                // 2. Create the avatar (first publish) or update its details.
                SetProgress(30, "Saving avatar details...");
                AvatarApiClient.AvatarUpsertRequest request = BuildRequest(avatarName, windows);
                string previousId = descriptor.BlueprintId;
                AvatarRecord record = await UpsertAsync(descriptor, request, notes, ct);
                bool created = record.id != previousId;

                // A platform left out stops being offered (the server keeps its last build aside).
                ParelQuestApiClient.QuestResponse targetsAnswer = await ParelQuestApiClient.SetTargetsAsync(ParelQuestApiClient.Avatars, record.id, targets, ct);
                if (targets.Contains(ParelPlatformTargets.Standalone)
                    && await ParelQuestApiClient.SetQuestSourceAsync(ParelQuestApiClient.Avatars, record.id, ParelVR.SDK.Build.Quest.ParelQuestBuildMode.SourceName,
                        ParelVR.SDK.Build.Quest.ParelQuestBuildMode.SourceChosenAt, created, ct) is string sourceNote)
                    notes.Add(sourceNote);
                if (!serverBuild && ParelVR.SDK.Build.Quest.ParelQuestBuildMode.NeedsPc(targets.Contains(ParelPlatformTargets.Standalone)))
                    notes.Add(ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ConvertedPublishNote);
                if (targetsAnswer != null)
                {
                    record.targetPlatforms = targetsAnswer.targetPlatforms;
                    record.questConversion = targetsAnswer.questConversion;
                }

                // 3. The PC bundle.
                float pcEnd = questLocal ? 65f : 90f;
                if (serverBuild)
                {
                    // What was built here has stand-ins in it, so it never goes up: the avatar and its stand-ins go to the
                    // build server, which puts the real files back and builds every platform.
                    SetProgress(35, "Packing for ParelVR's build server...");
                    var lockedSource = ParelLocked.ExportLockedSource(descriptor.gameObject, locked, Path.Combine(workDir, "locked.unitypackage"));
                    ParelLockedBuildResponse queued = await ParelCopyrightApiClient.UploadLockedSourceAsync(
                        record.id, lockedSource.PackagePath, locked.Select(m => m.keyId), targets, ParelVR.SDK.Build.Quest.ParelQuestSource.SdkVersion(),
                        new Progress<float>(p => SetProgress(40 + p * 50, $"Sending to ParelVR's build server... {(int)(p * 100)}%")), ct);
                    string owners = string.Join(", ", locked.Select(m => string.IsNullOrEmpty(m.owner) ? m.name : m.owner).Distinct());
                    notes.Add($"This avatar uses content protected by {owners}. ParelVR's build server is putting the real models and textures in and building it now; it shows on the Avatars page when it's ready (usually a few minutes).");
                    if (queued?.protectedBuild != null && queued.protectedBuild.Failed) notes.Add(queued.protectedBuild.message);
                }
                else if (forPc || androidHere)
                {
                    // (Manual on Android: the bundle built here is the Meta / Standalone VR version.)
                    string builtFor = androidHere ? "Meta / Standalone VR" : "PC / PCVR";
                    SetProgress(35, $"Uploading {builtFor} build...");
                    byte[] windowsBytes = File.ReadAllBytes(windows.BundlePath);
                    AvatarResponse uploaded = await AvatarApiClient.UploadBundleAsync(
                        record.id, androidHere ? "android" : "windows", windowsBytes,
                        new Progress<float>(p => SetProgress(35 + p * (pcEnd - 35), $"Uploading {builtFor} build... {(int)(p * 100)}%")),
                        ct);
                    if (uploaded?.avatar != null && !string.IsNullOrEmpty(uploaded.avatar.id)) record = uploaded.avatar;
                }

                // 4. The Meta / Standalone VR version, built on this PC in the background: wait for it, then upload it.
                if (questLocal)
                {
                    var (questRecord, questNote) = await FinishQuestAsync(questBuild, windows.QuestJobError, record.id, pcEnd, 90f, ct);
                    if (questRecord != null) record = questRecord;
                    if (questNote != null) notes.Add(questNote);
                }
                if (manualLater) notes.Add(ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ManualPcNote("avatar"));

                // 5. Thumbnail -- the one you picked, or an automatic portrait for brand-new avatars.
                byte[] thumbnail = _pendingThumbnail;
                bool thumbnailIsPng = _pendingThumbnailIsPng;
                if (thumbnail == null && string.IsNullOrEmpty(record.thumbnailUrl) && !serverBuild)
                {
                    Texture2D portrait = ParelAvatarThumbnail.CapturePortrait(descriptor.gameObject);
                    if (portrait != null)
                    {
                        thumbnail = portrait.EncodeToJPG(92);
                        thumbnailIsPng = false;
                        SetPendingThumbnail(portrait, thumbnail, false);
                    }
                }
                if (thumbnail != null)
                {
                    SetProgress(92, "Uploading thumbnail...");
                    try
                    {
                        AvatarResponse image = await AvatarApiClient.UploadImageAsync(record.id, thumbnail, thumbnailIsPng, ct);
                        if (image?.avatar != null && !string.IsNullOrEmpty(image.avatar.id)) record = image.avatar;
                        else if (!string.IsNullOrEmpty(image?.thumbnailUrl)) record.thumbnailUrl = image.thumbnailUrl;
                        ForgetCachedThumbnail(record, image);
                        _pendingThumbnail = null; // keep the preview, but don't upload it again next time
                    }
                    catch (ParelApiException ex)
                    {
                        notes.Add($"The thumbnail didn't upload ({ex.Message}). Publish again to retry.");
                    }
                }

                if (!serverBuild) await SaveProjectAsync(record, descriptor, notes, ct);

                SetProgress(100, "Published");
                _existingRecord = record;
                _currentBlueprint = descriptor.BlueprintId;
                _blueprintMissing = false;
                ContentInvalidated?.Invoke(); // the Content Manager refetches
                UpdateHeader();
                RenderStats();

                string message = serverBuild
                    ? $"'{record.name}' is saved ({VisibilityLabel(record.releaseStatus)}). It goes live once ParelVR's build server has built it with the protected parts."
                    : androidHere
                    ? $"'{record.name}' is published for Meta / Standalone VR from this Android project ({VisibilityLabel(record.releaseStatus)}). Its PC / PCVR version keeps its last upload."
                    : forPc
                    ? $"'{record.name}' is live on ParelVR ({VisibilityLabel(record.releaseStatus)}).\n\nYou'll find it on the Avatars page in game."
                    : $"'{record.name}' is saved ({VisibilityLabel(record.releaseStatus)}) for Meta / Standalone VR only. It shows on the Avatars page on headsets once its Meta / Standalone VR version is up (see below).";
                if (notes.Count > 0) message += "\n\n" + string.Join("\n\n", notes);
                EditorUtility.DisplayDialog("Avatar Published", message, "OK");
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[ParelVR SDK] Avatar upload canceled.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ParelVR SDK] Avatar publish failed: " + ex);
                EditorUtility.DisplayDialog("Publish Failed", ex.Message, "OK");
            }
            finally
            {
                EndBusy();
                TryDeleteDirectory(workDir);
                QueueRefresh();
            }
        }

        /// <summary>
        /// Upload for someone else: build, send the build and its pictures to ParelVR as a request, wait until the
        /// other player approves it, then publish it to their account the usual way (the PC build ParelVR already
        /// holds goes live without being uploaded again). This project's Blueprint ID is not changed. Denied or
        /// cancelled: nothing is uploaded and the build made here is deleted.
        /// </summary>
        private async Task PublishForSomeoneElseAsync(ParelAvatarDescriptor descriptor, string avatarName, List<string> targets)
        {
            ParelUploadForOther.Pick target = _forOther.Target;
            bool forPc = targets.Contains(ParelPlatformTargets.Pc);
            bool forStandalone = targets.Contains(ParelPlatformTargets.Standalone) && !ParelVR.SDK.Build.Quest.ParelQuestBuildMode.Converted;
            string workDir = Path.Combine(Path.GetTempPath(), "ParelVRAvatarUpload", Guid.NewGuid().ToString("N"));
            var notes = new List<string>();

            BeginBusy("Building...", true);
            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;
            try
            {
                // 1. Build, the same as for your own account. The Android build runs in the background while the request waits.
                if (forStandalone && !ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.AndroidSupportInstalled)
                {
                    notes.Add(ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.AndroidSupportMissingMessage);
                    forStandalone = false;
                }
                if (forStandalone && ParelVR.SDK.Build.Quest.ParelQuestLocalBuild.IsRunning)
                    throw new Exception("A Meta / Standalone VR build is still running in the background. Upload again when it's done.");
                ParelAvatarBuildResult windows = await ParelVR.SDK.Build.OutsidePlayerLoop.Run(
                    () => ParelAvatarBuilder.Build(descriptor, BuildTarget.StandaloneWindows64, Path.Combine(workDir, "windows.bundle"), forStandalone));
                if (windows.BundleBytes > MaxWindowsBundleBytes)
                {
                    throw new Exception($"The PC build is {EditorUtility.FormatBytes(windows.BundleBytes)}; the limit is {EditorUtility.FormatBytes(MaxWindowsBundleBytes)}. Lower texture sizes or remove unused meshes.");
                }
                Task<ParelVR.SDK.Build.Quest.ParelQuestLocalResult> questBuild = forStandalone ? StartQuestBuild(windows, descriptor.gameObject.name, ct) : null;
                if (windows.RemovedComponents.Count > 0) notes.Add("Left out of the upload: " + string.Join(", ", windows.RemovedComponents.Distinct()));

                // 2. The request. The build is held by ParelVR (not public) until the other player answers.
                SetProgress(20, "Taking pictures of the avatar for the request...");
                ParelBuildPictures pictures = ParelBuildPictures.ForAvatar(descriptor.gameObject);
                ParelAvatarPerformance perf = windows.Performance ?? _performance;
                UploadRequestRecord request = await ParelUploadRequestFlow.SendAndWaitAsync(new ParelUploadRequestFlow.Options
                {
                    Kind = "avatar",
                    Target = target,
                    Title = avatarName,
                    Description = _descriptionField.value ?? string.Empty,
                    BuildPath = windows.BundlePath,
                    Platforms = targets,
                    Pictures = pictures,
                    Stats = new UploadRequestApiClient.Stats
                    {
                        triangles = perf?.Triangles ?? pictures.Triangles,
                        materials = perf?.MaterialSlots ?? pictures.MaterialSlots,
                        meshes = pictures.Meshes,
                        rank = perf != null ? ParelAvatarPerformance.RankLabel(perf.OverallRank) : "Unknown",
                    },
                    Cancel = () => _cts?.Cancel(),
                }, _forOther, (p, text) => SetProgress(20 + p * 40, text), ct);

                // 3. Approved: the avatar is created on their account (theirs from the start).
                SetProgress(62, $"Approved. Creating the avatar on {target.Label}'s account...");
                AvatarApiClient.AvatarUpsertRequest details = BuildRequest(avatarName, windows);
                details.uploadRequestId = request.id;
                details.authorName = target.username;
                AvatarRecord record = await AvatarApiClient.CreateAvatarAsync(ForNewAvatar(details), ct);
                if (record == null || string.IsNullOrEmpty(record.id)) throw new Exception("ParelVR didn't create the avatar.");
                await ParelQuestApiClient.SetTargetsAsync(ParelQuestApiClient.Avatars, record.id, targets, ct);
                if (targets.Contains(ParelPlatformTargets.Standalone)
                    && await ParelQuestApiClient.SetQuestSourceAsync(ParelQuestApiClient.Avatars, record.id, ParelVR.SDK.Build.Quest.ParelQuestBuildMode.SourceName,
                        ParelVR.SDK.Build.Quest.ParelQuestBuildMode.SourceChosenAt, true, ct, forOther: true) is string sourceNote)
                    notes.Add(sourceNote);
                if (ParelVR.SDK.Build.Quest.ParelQuestBuildMode.NeedsPc(targets.Contains(ParelPlatformTargets.Standalone)))
                    notes.Add(ParelVR.SDK.Build.Quest.ParelQuestBuildMode.ConvertedPublishNote);

                // 4. The PC build: the copy ParelVR holds goes live (sent again only if it's gone).
                if (forPc)
                {
                    SetProgress(66, "Publishing the PC / PCVR build...");
                    try
                    {
                        await UploadRequestApiClient.PublishHeldBuildAsync<AvatarResponse>(request.id, ct);
                    }
                    catch (ParelApiException ex) when (ex.StatusCode == 410)
                    {
                        byte[] windowsBytes = File.ReadAllBytes(windows.BundlePath);
                        await AvatarApiClient.UploadBundleAsync(record.id, "windows", windowsBytes,
                            new Progress<float>(p => SetProgress(66 + p * 20, $"Uploading PC / PCVR build... {(int)(p * 100)}%")), ct);
                    }
                }

                // 5. The Meta / Standalone VR version, built on this PC in the background.
                if (forStandalone)
                {
                    var (_, questNote) = await FinishQuestAsync(questBuild, windows.QuestJobError, record.id, 86f, 92f, ct);
                    if (questNote != null) notes.Add(questNote);
                }

                // 6. Thumbnail: the one picked here, or a portrait. Your own pending thumbnail is left as it is.
                byte[] thumbnail = _pendingThumbnail;
                bool thumbnailIsPng = _pendingThumbnailIsPng;
                if (thumbnail == null)
                {
                    Texture2D portrait = ParelAvatarThumbnail.CapturePortrait(descriptor.gameObject);
                    if (portrait != null)
                    {
                        thumbnail = portrait.EncodeToJPG(92);
                        thumbnailIsPng = false;
                        UnityEngine.Object.DestroyImmediate(portrait);
                    }
                }
                if (thumbnail != null)
                {
                    SetProgress(94, "Uploading thumbnail...");
                    try { await AvatarApiClient.UploadImageAsync(record.id, thumbnail, thumbnailIsPng, ct); }
                    catch (ParelApiException ex) { notes.Add($"The thumbnail didn't upload ({ex.Message})."); }
                }

                await ParelUploadRequestFlow.FinishAsync(request.id);
                SetProgress(100, "Uploaded");
                _forOther.ShowStatus(ParelUploadForOther.Tone.Good, $"Uploaded to {target.Label}'s avatars",
                    $"'{record.name}' is on {target.LabelWithHandle}'s account ({VisibilityLabel(record.releaseStatus)}). Request ID {request.id}.",
                    "Dismiss", () => _forOther.HideStatus());

                string message = $"'{record.name}' is uploaded to {target.LabelWithHandle}'s avatars ({VisibilityLabel(record.releaseStatus)}). It's their avatar now: it shows on their Avatars page, not yours.\n\nRequest ID {request.id}";
                if (notes.Count > 0) message += "\n\n" + string.Join("\n\n", notes);
                EditorUtility.DisplayDialog("Avatar Uploaded", message, "OK");
            }
            catch (ParelUploadRequestDeniedException denied)
            {
                EditorUtility.DisplayDialog("Upload Request Denied", denied.Message, "OK");
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[ParelVR SDK] Upload for someone else canceled.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ParelVR SDK] Upload for someone else failed: " + ex);
                EditorUtility.DisplayDialog("Upload Failed", ex.Message, "OK");
            }
            finally
            {
                EndBusy();
                TryDeleteDirectory(workDir); // also how a denied request's build is removed
                QueueRefresh();
            }
        }

        private AvatarApiClient.AvatarUpsertRequest BuildRequest(string avatarName, ParelAvatarBuildResult windows)
        {
            ParelAvatarPerformance perf = windows.Performance ?? _performance;
            return new AvatarApiClient.AvatarUpsertRequest
            {
                name = avatarName,
                description = _descriptionField.value ?? string.Empty,
                authorName = string.IsNullOrEmpty(ParelSession.Username) ? ParelSession.DisplayName : ParelSession.Username,
                releaseStatus = SelectedVisibility(),
                tags = new List<string>(_tags),
                contentWarnings = SelectedWarnings(),
                performance = new AvatarPerformanceRecord
                {
                    rank = perf != null ? ParelAvatarPerformance.RankLabel(perf.OverallRank) : "Unknown",
                    downloadBytes = windows.BundleBytes,
                    triangleCount = perf?.Triangles ?? 0,
                    materialCount = perf?.MaterialSlots ?? 0,
                    skinnedMeshCount = perf?.SkinnedMeshes ?? 0,
                },
            };
        }

        /// <summary>
        /// PATCHes the avatar the descriptor's Blueprint ID points at, or creates a new one (first
        /// publish, or the old one is gone and you agree to upload as new) and stores its id on the
        /// descriptor so the next publish updates it.
        /// </summary>
        private async Task<AvatarRecord> UpsertAsync(ParelAvatarDescriptor descriptor, AvatarApiClient.AvatarUpsertRequest request, List<string> notes, CancellationToken ct)
        {
            string avatarId = descriptor.BlueprintId;
            if (!string.IsNullOrEmpty(avatarId))
            {
                try
                {
                    AvatarRecord updated = await AvatarApiClient.UpdateAvatarAsync(avatarId, request, ct);
                    if (updated == null || string.IsNullOrEmpty(updated.id))
                    {
                        updated = await AvatarApiClient.GetAvatarAsync(avatarId, ct);
                    }
                    return updated ?? new AvatarRecord { id = avatarId, name = request.name, releaseStatus = request.releaseStatus };
                }
                catch (ParelApiException ex) when (ex.StatusCode == 403 || ex.StatusCode == 404)
                {
                    bool asNew = EditorUtility.DisplayDialog(
                        "Avatar Not Found",
                        $"This avatar's Blueprint ID ({avatarId}) doesn't match an avatar on your account -- it may have been deleted, or it belongs to someone else.\n\nUpload it as a new avatar instead?",
                        "Upload as New",
                        "Cancel");
                    if (!asNew) throw new OperationCanceledException();
                }
            }

            AvatarRecord created = await AvatarApiClient.CreateAvatarAsync(ForNewAvatar(request), ct);
            if (created == null || string.IsNullOrEmpty(created.id)) throw new Exception("The server didn't return the new avatar.");

            ParelBlueprint.Assign(descriptor, created.id, "Assign Blueprint ID");
            _currentBlueprint = created.id;

            Scene scene = descriptor.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
            else notes.Add("Save your scene so this avatar keeps its Blueprint ID -- otherwise your next publish creates a second avatar.");

            Debug.Log($"[ParelVR SDK] New avatar created: {created.id}");
            return created;
        }

        /// <summary>A new avatar starts on a visibility the SDK can set: one kept from another avatar (Selected Users) becomes Private.</summary>
        private static AvatarApiClient.AvatarUpsertRequest ForNewAvatar(AvatarApiClient.AvatarUpsertRequest request)
        {
            if (Array.IndexOf(VisibilityValues, request.releaseStatus) < 0) request.releaseStatus = VisibilityValues[0];
            return request;
        }

        private List<string> SelectedWarnings()
        {
            var warnings = new List<string>();
            for (int i = 0; i < _warningToggles.Count; i++)
            {
                if (_warningToggles[i].value) warnings.Add(WarningLabels[i]);
            }
            return warnings;
        }

        private void BeginBusy(string status, bool cancellable)
        {
            _busy = true;
            _forOther?.SetLocked(true);
            _builderBody?.SetEnabled(false);
            _contentPage?.SetEnabled(false);
            _progressCard.style.display = DisplayStyle.Flex;
            _cancelButton.style.display = cancellable ? DisplayStyle.Flex : DisplayStyle.None;
            SetProgress(0, status);
            UpdateButtons();
        }

        private void EndBusy()
        {
            _busy = false;
            _forOther?.SetLocked(false);
            _builderBody?.SetEnabled(true);
            _contentPage?.SetEnabled(true);
            _progressCard.style.display = DisplayStyle.None;
            if (_cts != null)
            {
                _cts.Dispose();
                _cts = null;
            }
            UpdateButtons();
        }

        private void SetProgress(float percent, string status)
        {
            _progressBar.value = percent;
            _progressBar.title = $"{(int)percent}%";
            _progressLabel.text = status;
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch
            {
                // It's in the system temp folder, which the system clears.
            }
        }

        // =========================================================================================
        // Content Manager
        // =========================================================================================

        private void BuildContentPage(VisualElement page)
        {
            VisualElement toolbar = Card(page);
            VisualElement row = Row();
            Label searchLabel = Bold("Search");
            searchLabel.style.marginBottom = 0;
            searchLabel.style.marginRight = 8;
            row.Add(searchLabel);
            _searchField = new TextField();
            _searchField.AddToClassList("bk-input");
            _searchField.style.flexGrow = 1;
            _searchField.RegisterValueChangedCallback(_ => RenderContent());
            row.Add(_searchField);
            row.Add(SmallButton("Refresh", () => _ = RefreshContentAsync()));
            toolbar.Add(row);
            _contentStatus = Hint(string.Empty);
            toolbar.Add(_contentStatus);

            _contentList = new VisualElement();
            page.Add(_contentList);
        }

        private async Task RefreshContentAsync()
        {
            int request = ++_contentRequest;
            _contentStatus.text = "Loading your avatars...";
            try
            {
                List<AvatarRecord> avatars = await AvatarApiClient.GetMyAvatarsAsync();
                if (request != _contentRequest) return;
                _myAvatars = avatars ?? new List<AvatarRecord>();
                RenderContent();
            }
            catch (Exception ex)
            {
                if (request != _contentRequest) return;
                _contentStatus.text = "Couldn't load your avatars: " + ex.Message;
            }
        }

        private void RenderContent()
        {
            if (_contentList == null) return;
            _contentList.Clear();
            if (_myAvatars == null) return;

            CollectDescriptors();
            string filter = (_searchField.value ?? string.Empty).Trim();
            List<AvatarRecord> shown = _myAvatars
                .Where(a => a != null && (filter.Length == 0
                    || (a.name ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                    || (a.id ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();

            _contentStatus.text = _myAvatars.Count == 0
                ? "You haven't uploaded any avatars yet. Build & Publish one from the Builder."
                : $"Showing {shown.Count} of {_myAvatars.Count} avatar(s).";

            foreach (AvatarRecord record in shown) _contentList.Add(BuildContentRow(record));
        }

        private VisualElement BuildContentRow(AvatarRecord record)
        {
            var card = new VisualElement();
            card.AddToClassList("bk-card");
            VisualElement row = Row();
            row.style.alignItems = Align.FlexStart;

            VisualElement frame = ThumbnailFrame(144, 108, out Image image, "No thumbnail");
            LoadThumb(record.thumbnailUrl, texture => image.image = texture);
            row.Add(frame);

            var info = new VisualElement();
            info.style.flexGrow = 1;
            info.style.flexShrink = 1;
            info.style.marginLeft = 14;
            Label name = Bold(string.IsNullOrEmpty(record.name) ? "(unnamed)" : record.name);
            name.style.fontSize = 14;
            info.Add(name);
            info.Add(Hint(record.id));

            VisualElement pills = Row();
            pills.style.flexWrap = Wrap.Wrap;
            pills.style.marginTop = 8;
            pills.Add(Pill(VisibilityLabel(record.releaseStatus), VisibilityPillClass(record.releaseStatus)));
            bool pc = HasBuild(record.platforms?.windows);
            bool questBuild = HasBuild(record.platforms?.android);
            AddPlatformPills(pills, record);
            if (!pc && !questBuild && record.questConversion?.InProgress != true) pills.Add(Pill("No build uploaded", "bk-pill-bad"));
            string rank = record.performance?.rank;
            if (!string.IsNullOrEmpty(rank) && rank != "Unknown") pills.Add(Pill(rank, RankPillClass(rank)));
            info.Add(pills);

            string updated = FormatDate(string.IsNullOrEmpty(record.updatedAt) ? record.createdAt : record.updatedAt);
            if (updated != null) info.Add(Hint("Updated " + updated));

            ParelAvatarDescriptor inScene = _descriptors.FirstOrDefault(d => d != null && d.BlueprintId == record.id);
            if (inScene != null) info.Add(Hint($"In this scene: {inScene.gameObject.name}"));
            row.Add(info);

            var actions = new VisualElement();
            actions.style.width = 180;
            actions.style.flexShrink = 0;
            actions.style.marginLeft = 12;
            var visibilityField = new DropdownField(VisibilityChoices(record.releaseStatus, out int visibility), visibility);
            visibilityField.style.marginLeft = 4;
            visibilityField.style.marginBottom = 4;
            visibilityField.RegisterValueChangedCallback(evt => _ = ChangeVisibilityAsync(record, visibilityField, evt.previousValue));
            actions.Add(visibilityField);
            actions.Add(StackButton("Copy ID", () => EditorGUIUtility.systemCopyBuffer = record.id));
            actions.Add(StackButton("Import Project", () => _ = ImportProjectAsync(record)));
            if (inScene != null)
            {
                actions.Add(StackButton("Open in Builder", () => SelectAvatar(inScene)));
            }
            else
            {
                actions.Add(StackButton("Attach to Selected Avatar", () => AttachBlueprint(record)));
            }
            Button delete = StackButton("Delete", () => _ = DeleteAsync(record));
            delete.AddToClassList("bk-btn-danger");
            actions.Add(delete);
            row.Add(actions);

            card.Add(row);
            card.Add(MarketRow(record));
            return card;
        }

        private async Task ChangeVisibilityAsync(AvatarRecord record, DropdownField field, string previousLabel)
        {
            int index = field.index;
            if (index < 0 || index >= VisibilityValues.Length || VisibilityValues[index] == record.releaseStatus) return;

            field.SetEnabled(false);
            try
            {
                AvatarApiClient.AvatarUpsertRequest request = RequestFromRecord(record);
                request.releaseStatus = VisibilityValues[index];
                AvatarRecord updated = await AvatarApiClient.UpdateAvatarAsync(record.id, request);
                record.releaseStatus = updated != null && !string.IsNullOrEmpty(updated.releaseStatus) ? updated.releaseStatus : request.releaseStatus;
                if (_existingRecord != null && _existingRecord.id == record.id) _existingRecord.releaseStatus = record.releaseStatus;
                RenderContent();
            }
            catch (Exception ex)
            {
                field.SetValueWithoutNotify(previousLabel);
                EditorUtility.DisplayDialog("Couldn't Change Visibility", ex.Message, "OK");
            }
            finally
            {
                field.SetEnabled(true);
            }
        }

        private static AvatarApiClient.AvatarUpsertRequest RequestFromRecord(AvatarRecord record)
        {
            return new AvatarApiClient.AvatarUpsertRequest
            {
                name = record.name,
                description = record.description ?? string.Empty,
                authorName = string.IsNullOrEmpty(record.authorName) ? ParelSession.Username : record.authorName,
                releaseStatus = string.IsNullOrEmpty(record.releaseStatus) ? "private" : record.releaseStatus,
                tags = record.tags != null ? new List<string>(record.tags) : new List<string>(),
                contentWarnings = record.contentWarnings != null ? new List<string>(record.contentWarnings) : new List<string>(),
                performance = record.performance ?? new AvatarPerformanceRecord { rank = "Unknown" },
            };
        }

        private void AttachBlueprint(AvatarRecord record)
        {
            CollectDescriptors();
            ParelAvatarDescriptor picked = _contentMode ? _builderSelection : _current;
            ParelAvatarDescriptor target = picked != null && _descriptors.Contains(picked) ? picked : null;
            if (target == null && Selection.activeGameObject != null) target = Selection.activeGameObject.GetComponentInParent<ParelAvatarDescriptor>();
            if (target == null)
            {
                EditorUtility.DisplayDialog("Attach Blueprint", "Pick the avatar to attach it to in the Builder (or select it in the Hierarchy) first.", "OK");
                return;
            }

            string message = string.IsNullOrEmpty(target.BlueprintId)
                ? $"Attach '{record.name}' ({record.id}) to '{target.gameObject.name}'?\n\nPublishing '{target.gameObject.name}' will then update '{record.name}' instead of creating a new avatar."
                : $"'{target.gameObject.name}' is attached to {target.BlueprintId}. Replace that with '{record.name}' ({record.id})?";
            if (!EditorUtility.DisplayDialog("Attach Blueprint", message, "Attach", "Cancel")) return;

            ParelBlueprint.Assign(target, record.id, "Attach Blueprint ID");
            SelectAvatar(target);
        }

        private async Task DeleteAsync(AvatarRecord record)
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Delete Avatar",
                $"Delete '{record.name}'?\n\nIt disappears from ParelVR for everyone, including anyone wearing it. This can't be undone.",
                "Delete",
                "Cancel");
            if (!confirmed) return;

            try
            {
                await AvatarApiClient.DeleteAvatarAsync(record.id);
                _myAvatars?.Remove(record);
                if (_existingRecord != null && _existingRecord.id == record.id)
                {
                    _existingRecord = null;
                    _blueprintMissing = true;
                    UpdateHeader();
                }
                RenderContent();
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Couldn't Delete Avatar", ex.Message, "OK");
            }
        }

        // =========================================================================================
        // Helpers
        // =========================================================================================

        /// <summary>A new picture can keep the old one's address; the Content Manager must not keep showing the old one.</summary>
        private static void ForgetCachedThumbnail(AvatarRecord record, AvatarResponse uploaded)
        {
            ParelTextureCache.Forget(record?.thumbnailUrl);
            ParelTextureCache.Forget(uploaded?.thumbnailUrl);
        }

        /// <summary>Shows a remote thumbnail from the shared cache, now or when it arrives.</summary>
        private static void LoadThumb(string url, Action<Texture2D> apply)
        {
            if (string.IsNullOrEmpty(url)) return;
            Texture2D cached = ParelTextureCache.GetOrFetch(url, apply);
            if (cached != null) apply(cached);
        }

        private static VisualElement ThumbnailFrame(float width, float height, out Image image, string emptyText)
        {
            var frame = new VisualElement();
            frame.style.width = width;
            frame.style.height = height;
            frame.style.flexShrink = 0;
            frame.style.backgroundColor = FrameColor;
            frame.style.borderTopLeftRadius = 0;
            frame.style.borderTopRightRadius = 0;
            frame.style.borderBottomLeftRadius = 0;
            frame.style.borderBottomRightRadius = 0;
            frame.style.overflow = Overflow.Hidden;

            // The note sits underneath the image, so it shows only while there's no picture.
            Label empty = Hint(emptyText);
            empty.style.position = Position.Absolute;
            empty.style.left = 0;
            empty.style.right = 0;
            empty.style.top = 0;
            empty.style.bottom = 0;
            empty.style.marginTop = 0;
            empty.style.unityTextAlign = TextAnchor.MiddleCenter;
            frame.Add(empty);

            image = new Image { scaleMode = ScaleMode.ScaleAndCrop };
            image.style.position = Position.Absolute;
            image.style.left = 0;
            image.style.right = 0;
            image.style.top = 0;
            image.style.bottom = 0;
            frame.Add(image);
            return frame;
        }

        /// <summary>
        /// The visibilities the SDK can set, plus the one the avatar has when it is another (Selected Users), so
        /// showing or saving the avatar never turns that into Private.
        /// </summary>
        private static List<string> VisibilityChoices(string status, out int index)
        {
            var labels = new List<string>(VisibilityLabels);
            index = Array.IndexOf(VisibilityValues, status);
            if (index < 0 && !string.IsNullOrEmpty(status))
            {
                labels.Add(VisibilityLabel(status));
                index = labels.Count - 1;
            }
            index = Mathf.Max(0, index);
            return labels;
        }

        private void ShowVisibility(string status)
        {
            List<string> labels = VisibilityChoices(status, out int index);
            _otherVisibility = labels.Count > VisibilityLabels.Length ? status : null;
            _visibilityField.choices = labels;
            _visibilityField.SetValueWithoutNotify(labels[index]);
        }

        private string SelectedVisibility()
        {
            int index = _visibilityField.index;
            if (index >= 0 && index < VisibilityValues.Length) return VisibilityValues[index];
            return _otherVisibility ?? VisibilityValues[0];
        }

        private static bool HasBuild(AvatarPlatformRecord platform) => platform != null && !string.IsNullOrEmpty(platform.bundleUrl);

        private static string VisibilityLabel(string status)
        {
            switch (status)
            {
                case "public": return "Public";
                case "friends-only": return "Friends Only";
                case "user-list": return "Selected Users";
                case "private":
                case "":
                case null: return "Private";
                default: return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(status.Replace('-', ' '));
            }
        }

        private static string VisibilityPillClass(string status)
        {
            switch (status)
            {
                case "public": return "bk-pill-good";
                case "friends-only":
                case "user-list": return "bk-pill-accent";
                default: return "bk-pill-neutral";
            }
        }

        private static string RankPillClass(string rank)
        {
            switch ((rank ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant())
            {
                case "excellent":
                case "good": return "bk-pill-good";
                case "medium": return "bk-pill-accent";
                case "poor": return "bk-pill-warn";
                case "verypoor": return "bk-pill-bad";
                default: return "bk-pill-neutral";
            }
        }

        private static string FormatDate(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return null;
            if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime utc))
            {
                return utc.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.CurrentCulture);
            }
            return iso;
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("bk-row");
            return row;
        }

        private static VisualElement Spacer()
        {
            var spacer = new VisualElement();
            spacer.AddToClassList("bk-spacer");
            return spacer;
        }

        private const string BuildFoldKey = "ParelVR.SDK.AvatarBuildOpen";

        private static VisualElement Card(VisualElement parent)
        {
            var card = new VisualElement();
            card.AddToClassList("bk-card");
            parent.Add(card);
            return card;
        }

        private static Label Bold(string text)
        {
            var label = new Label(text);
            label.AddToClassList("bk-label");
            return label;
        }

        /// <summary>A section of the page that opens and closes from its header bar.</summary>
        private static VisualElement Section(VisualElement parent, string title, bool open = true)
        {
            var section = new Foldout { text = title, value = open };
            section.AddToClassList("bk-section");
            parent.Add(section);
            return section;
        }

        /// <summary>The title bar across the top of a card.</summary>
        private static Label Title(string text)
        {
            var label = new Label(text);
            label.AddToClassList("bk-card-title");
            return label;
        }

        /// <summary>A property row: the name on the left; what is returned holds the value on the right.</summary>
        private static VisualElement Prop(VisualElement parent, string name)
        {
            var row = new VisualElement();
            row.AddToClassList("bk-prop");
            var label = new Label(name);
            label.AddToClassList("bk-prop-label");
            row.Add(label);
            var value = new VisualElement();
            value.AddToClassList("bk-prop-value");
            row.Add(value);
            parent.Add(row);
            return value;
        }

        private static Label FieldLabel(string text)
        {
            Label label = Bold(text);
            label.style.marginTop = 10;
            return label;
        }

        private static Label Hint(string text)
        {
            var label = new Label(text);
            label.AddToClassList("bk-hint");
            return label;
        }

        private static Label Pill(string text, string modifierClass)
        {
            var pill = new Label(text);
            pill.AddToClassList("bk-pill");
            pill.AddToClassList(modifierClass);
            pill.style.marginRight = 6;
            pill.style.marginBottom = 4;
            return pill;
        }

        private static Button SmallButton(string text, Action onClick, bool grow = false, float marginLeft = 4)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("bk-btn");
            button.style.marginLeft = marginLeft;
            if (grow) button.style.flexGrow = 1;
            return button;
        }

        private static Button StackButton(string text, Action onClick)
        {
            Button button = SmallButton(text, onClick);
            button.style.marginBottom = 4;
            return button;
        }
    }

    /// <summary>The Control Panel's avatar Builder tab.</summary>
    public sealed class AvatarBuilderTab : AvatarsTab
    {
        public AvatarBuilderTab() : base(false)
        {
        }
    }

    /// <summary>The Control Panel's avatar Content Manager tab.</summary>
    public sealed class AvatarContentManagerTab : AvatarsTab
    {
        public AvatarContentManagerTab() : base(true)
        {
        }
    }
}
