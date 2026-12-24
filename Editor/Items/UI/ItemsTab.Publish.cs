using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ParelVR.ItemSDK;
using ParelVR.SDK.Backend;
using ParelVR.SDK.Build.Quest;
using ParelVR.SDK.Core.Auth;
using ParelVR.SDK.Core.Http;
using ParelVR.SDK.Items.Build;
using ParelVR.SDK.Items.Validation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using static ParelVR.SDK.Core.ControlPanel.ParelUi;

namespace ParelVR.SDK.Items.UI
{
    public sealed partial class ItemsBuilderTab
    {
        private const string QuestKey = "ParelVR.SDK.Items.Quest";
        private static bool _rightsAccepted;

        private Toggle _quest;
        private Toggle _rights;
        private Button _publish;
        private ProgressBar _progress;
        private Label _status;
        private CancellationTokenSource _cts;
        private bool _busy;

        private void BuildPublishCard(VisualElement parent)
        {
            VisualElement card = Card(parent, "Build & Publish");
            card.Add(Hint("PC is always built. The Quest version is built on this PC in the background, like avatars; players on a Quest see the item only if it has one."));
            _quest = new Toggle("Build the Quest version too") { value = EditorPrefs.GetBool(QuestKey, true) };
            _quest.RegisterValueChangedCallback(evt => EditorPrefs.SetBool(QuestKey, evt.newValue));
            card.Add(_quest);
            _rights = new Toggle("I made this, or have the rights to sell everything in it") { value = _rightsAccepted };
            _rights.RegisterValueChangedCallback(evt => _rightsAccepted = evt.newValue);
            card.Add(_rights);

            VisualElement row = Row();
            row.style.marginTop = 8;
            _publish = Button("Build & Publish", () => _ = PublishAsync(), "bk-btn-primary");
            _publish.SetEnabled(!_busy);
            row.Add(_publish);
            row.Add(Button("Cancel", () => _cts?.Cancel()));
            card.Add(row);
            _progress = new ProgressBar { lowValue = 0, highValue = 100 };
            _progress.style.marginTop = 8;
            _progress.style.display = _busy ? DisplayStyle.Flex : DisplayStyle.None;
            card.Add(_progress);
            _status = Hint(_busy ? "Working..." : "Staff look at every new item and build before it shows on the Market.");
            card.Add(_status);
        }

        private void SetProgress(float percent, string text)
        {
            if (_progress != null)
            {
                _progress.style.display = DisplayStyle.Flex;
                _progress.value = percent;
                _progress.title = Mathf.RoundToInt(percent) + "%";
            }
            if (_status != null) _status.text = text;
        }

        private bool ReadyToPublish(out string why)
        {
            why = null;
            if (!ParelSession.IsLoggedIn) why = "Sign in on the Authentication tab first.";
            else if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) why = "Leave Play Mode and wait for scripts to finish compiling.";
            else if (!_rightsAccepted) why = "Tick that you have the rights to everything in the " + Noun + ".";
            else if (_checks.Any(c => c.Blocks)) why = "Fix the checks marked Fix first:\n\n" + string.Join("\n", _checks.Where(c => c.Blocks).Select(c => "• " + c.Message));
            return why == null;
        }

        private async Task PublishAsync()
        {
            if (_busy || _current == null) return;
            _checks = ParelItemChecks.Run(_current, out _);
            if (!ReadyToPublish(out string why))
            {
                EditorUtility.DisplayDialog("Build & Publish", why, "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            _busy = true;
            _publish?.SetEnabled(false);
            _cts = new CancellationTokenSource();
            var notes = new List<string>();
            GameObject root = _current;
            IParelItemRoot item = RootOf(root);
            Draft draft = DraftFor(root);
            try
            {
                SetProgress(5, "Building the PC version...");
                ParelItemBuildResult build = ParelItemBuilder.Build(root, ParelItemBuilder.OutputPath(Key(item, root), "windows"), _quest.value);
                notes.AddRange(build.Notes);
                if (build.RemovedComponents.Count > 0) notes.Add("Left out: " + string.Join(", ", build.RemovedComponents.Distinct()));
                Task<ParelQuestLocalResult> quest = build.QuestJob != null ? ParelQuestLocalBuild.BuildAsync(build.QuestJob, root.name, null, _cts.Token) : null;
                if (_quest.value && build.QuestJob == null) notes.Add("The Quest version wasn't built: " + (build.QuestJobError ?? "it couldn't be prepared") + ".");

                SetProgress(30, "Saving the details...");
                MarketItemRecord record = await SaveRecordAsync(item, root, draft, build.Stats, _cts.Token);
                if (_pictureBytes == null && string.IsNullOrEmpty(record.thumbnailUrl)) SetPicture(ParelItemPicture.Framed(root));
                if (_pictureBytes != null)
                {
                    SetProgress(36, "Uploading the picture...");
                    record = await MarketApiClient.UploadPictureAsync(record.id, _pictureBytes, _picturePng, _cts.Token) ?? record;
                }

                byte[] bytes = File.ReadAllBytes(build.BundlePath);
                record = await MarketApiClient.UploadBundleAsync(record.id, "windows", bytes,
                    new Progress<float>(p => SetProgress(40 + p * 30, $"Uploading the PC version ({EditorUtility.FormatBytes(bytes.Length)})... {(int)(p * 100)}%")), _cts.Token) ?? record;

                SetProgress(72, draft.listed ? "Putting it on the Market..." : "Keeping it private...");
                record = await ApplyVisibilityAsync(record, draft.listed, notes, _cts.Token);

                if (quest != null) notes.Add(await FinishQuestAsync(quest, record.id, _cts.Token));
                SetProgress(100, "Published.");
                Done(record, notes);
            }
            catch (OperationCanceledException)
            {
                SetProgress(0, "Cancelled.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                SetProgress(0, "Didn't publish: " + ex.Message);
                EditorUtility.DisplayDialog("Build & Publish", "The " + Noun + " didn't publish:\n\n" + ex.Message, "OK");
            }
            finally
            {
                _busy = false;
                _publish?.SetEnabled(true);
                _cts?.Dispose();
                _cts = null;
            }
        }

        private static string Key(IParelItemRoot item, GameObject root) =>
            string.IsNullOrEmpty(item.ItemId) ? "new_" + root.GetInstanceID().ToString().Replace("-", "m") : item.ItemId;

        // The Market item this publishes to: the one it remembers, or a new one (remembered in the scene from now on).
        private async Task<MarketItemRecord> SaveRecordAsync(IParelItemRoot item, GameObject root, Draft draft, ParelItemStats stats, CancellationToken ct)
        {
            var request = new MarketItemRequest
            {
                kind = item.Kind,
                slot = item.Slot,
                name = string.IsNullOrWhiteSpace(draft.name) ? root.name : draft.name.Trim(),
                description = draft.description ?? "",
                tags = (draft.tags ?? "").Split(',').Select(t => t.Trim()).Where(t => t.Length > 0).Take(10).ToArray(),
                authorName = string.IsNullOrEmpty(ParelSession.DisplayName) ? ParelSession.Username : ParelSession.DisplayName,
                performance = new MarketPerformance { triangleCount = stats?.Triangles ?? 0, materialCount = stats?.MaterialSlots ?? 0 },
            };
            if (!string.IsNullOrEmpty(item.ItemId))
            {
                try
                {
                    MarketItemRecord updated = await MarketApiClient.UpdateItemAsync(item.ItemId, request, ct);
                    if (updated != null) return updated;
                }
                catch (ParelApiException ex) when (ex.StatusCode == 404)
                {
                    // Deleted on the Market (or made under another account): publish as a new item.
                }
            }
            MarketItemRecord created = await MarketApiClient.CreateItemAsync(request, ct) ?? throw new Exception("The Market didn't answer with the new item.");
            Undo.RecordObject((Component)item, "Remember Market item");
            item.ItemId = created.id;
            EditorUtility.SetDirty((Component)item);
            EditorSceneManager.MarkSceneDirty(root.scene);
            if (!string.IsNullOrEmpty(root.scene.path)) EditorSceneManager.SaveScene(root.scene);
            return created;
        }

        private async Task<string> FinishQuestAsync(Task<ParelQuestLocalResult> build, string itemId, CancellationToken ct)
        {
            while (!build.IsCompleted)
            {
                SetProgress(75, "Quest version (on this PC, in the background): " + (ParelQuestLocalBuild.RunningStatus ?? "building..."));
                await Task.Delay(500, ct);
            }
            ParelQuestLocalResult result = await build;
            if (!result.success) return "The Quest version wasn't built: " + result.error + " The Console has what Unity reported (the [Meta / Standalone VR] lines).";
            byte[] bytes = File.ReadAllBytes(result.bundlePath);
            await MarketApiClient.UploadBundleAsync(itemId, "android", bytes,
                new Progress<float>(p => SetProgress(85 + p * 14, $"Uploading the Quest version... {(int)(p * 100)}%")), ct);
            return $"Quest version built and uploaded ({EditorUtility.FormatBytes(result.bundleBytes)}).";
        }

        // Republishing keeps the price set in the Content Manager. A listing the server refuses (a price without
        // ParelVR+) leaves the upload in place and is reported, not thrown.
        private static async Task<MarketItemRecord> ApplyVisibilityAsync(MarketItemRecord record, bool listed, List<string> notes, CancellationToken ct)
        {
            try
            {
                return await MarketApiClient.SetListingAsync(record.id, listed, record.listing?.price ?? 0, ct) ?? record;
            }
            catch (ParelApiException ex)
            {
                notes.Add("It isn't on the Market yet: " + ex.Message + " Change it in the Content Manager.");
                return record;
            }
        }

        private void Done(MarketItemRecord record, List<string> notes)
        {
            bool listed = record.listing != null && record.listing.listed;
            string state = !listed
                ? "It is private, so it isn't on the Market."
                : record.review == "approved"
                    ? "It is on the Market."
                    : "Staff look at it first (you get a notification), then it shows on the Market.";
            string[] lines = notes.Where(n => !string.IsNullOrEmpty(n)).Select(n => "• " + n).ToArray();
            string extra = lines.Length > 0 ? "\n\n" + string.Join("\n", lines) : "";
            EditorUtility.DisplayDialog("Published", "'" + record.name + "' is uploaded. " + state + extra, "OK");
            Render();
        }
    }
}
