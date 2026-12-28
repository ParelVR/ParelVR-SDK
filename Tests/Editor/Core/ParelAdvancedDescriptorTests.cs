using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ParelVR.AvatarSDK;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Tests
{
    public sealed class ParelAdvancedDescriptorTests
    {
        private static readonly Type[] SectionTypes = typeof(ParelAvatarSection).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ParelAvatarSection)) && !t.IsAbstract)
            .ToArray();

        private static bool IsSetting(Type t) => t == typeof(ParelFloatSetting) || t == typeof(ParelBoolSetting) || t == typeof(ParelChoiceSetting);

        [Test]
        public void EverySettingHasOneSpecWithTheGameValueInRange()
        {
            Assert.IsNotEmpty(SectionTypes);
            foreach (Type type in SectionTypes)
            {
                var section = (ParelAvatarSection)ScriptableObject.CreateInstance(type);
                try
                {
                    string[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => IsSetting(f.FieldType)).Select(f => f.Name).OrderBy(n => n).ToArray();
                    string[] specs = section.Settings.Select(s => s.Field).OrderBy(n => n).ToArray();
                    CollectionAssert.AreEqual(fields, specs, type.Name);
                    CollectionAssert.AllItemsAreUnique(section.Settings.Select(s => s.Label), type.Name);
                    foreach (ParelFloatSpec f in section.Settings.OfType<ParelFloatSpec>())
                    {
                        Assert.That(f.Min < f.Max && f.Game >= f.Min && f.Game <= f.Max, $"{type.Name}.{f.Field}");
                    }
                    foreach (ParelChoiceSpec c in section.Settings.OfType<ParelChoiceSpec>())
                    {
                        Assert.That(c.Game >= 0 && c.Game < c.Choices.Length, $"{type.Name}.{c.Field}");
                    }
                    foreach (ParelSettingSpec spec in section.Settings)
                    {
                        Assert.AreEqual(spec.GameText, section.ValueText(spec), $"{type.Name}.{spec.Field}");
                    }
                    Assert.AreEqual(0, section.ChangedCount, type.Name);
                    CollectionAssert.IsEmpty(section.Conflicts(), type.Name);
                }
                finally
                {
                    Object.DestroyImmediate(section);
                }
            }
        }

        [Test]
        public void OverridesAreClampedAndBadNumbersFallBackToTheGame()
        {
            ParelFloatSpec spec = ParelAvatarBodyIK.StepDistanceSpec;
            Assert.AreEqual(spec.Game, spec.Of(new ParelFloatSetting { on = false, value = 99f }));
            Assert.AreEqual(spec.Max, spec.Of(new ParelFloatSetting { on = true, value = 99f }));
            Assert.AreEqual(spec.Min, spec.Of(new ParelFloatSetting { on = true, value = -5f }));
            Assert.AreEqual(spec.Max, spec.Of(new ParelFloatSetting { on = true, value = float.PositiveInfinity }));
            Assert.AreEqual(spec.Game, spec.Of(new ParelFloatSetting { on = true, value = float.NaN }));

            var choice = new ParelChoiceSpec("choice", "Group", "Choice", 1, new[] { "a", "b", "c" }, "");
            Assert.AreEqual(1, choice.Of(new ParelChoiceSetting { on = true, value = 7 }));
            Assert.AreEqual(1, choice.Of(new ParelChoiceSetting { on = true, value = -1 }));
            Assert.AreEqual(2, choice.Of(new ParelChoiceSetting { on = true, value = 2 }));
        }

        [Test]
        public void KeepGameValuesPinsOnlyTheSettingsLeftOnTheGame()
        {
            var ik = ScriptableObject.CreateInstance<ParelAvatarBodyIK>();
            try
            {
                ik.stepDistance = new ParelFloatSetting { on = true, value = 0.3f };
                ik.KeepGameValues();
                Assert.AreEqual(ik.Settings.Count, ik.ChangedCount);
                Assert.AreEqual(0.3f, ik.StepDistance);
                Assert.IsTrue(ik.bowMax.on);
                Assert.AreEqual(ParelAvatarBodyIK.BowMaxSpec.Game, ik.bowMax.value);
                Assert.IsTrue(ik.handsOffChest.on);
                Assert.AreEqual(ParelAvatarBodyIK.HandsOffChestSpec.Game, ik.handsOffChest.value);
            }
            finally
            {
                Object.DestroyImmediate(ik);
            }
        }

        [Test]
        public void AvatarsWithoutASectionGetTheGamesValues()
        {
            var avatar = new GameObject("Avatar");
            var bone = new GameObject("Bone");
            bone.transform.SetParent(avatar.transform);
            ParelAvatarBodyIK game = ParelAvatarSection.Game<ParelAvatarBodyIK>();
            try
            {
                Assert.AreSame(game, ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(bone.transform));
                Assert.AreSame(game, ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(null));

                var advanced = avatar.AddComponent<ParelAdvancedAvatarDescriptor>();
                Assert.IsNotNull(avatar.GetComponent<ParelAvatarDescriptor>());
                Assert.AreSame(game, ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(bone.transform));

                var ik = ScriptableObject.CreateInstance<ParelAvatarBodyIK>();
                advanced.bodyIK = ik;
                Assert.AreSame(ik, ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(bone.transform));
                Object.DestroyImmediate(ik);
                Assert.AreSame(game, ParelAdvancedAvatarDescriptor.For<ParelAvatarBodyIK>(bone.transform));
            }
            finally
            {
                Object.DestroyImmediate(avatar);
            }
        }

        [Test]
        public void SectionCacheLooksAgainWhenTheAvatarChanges()
        {
            var first = new GameObject("First");
            var second = new GameObject("Second");
            var ik = ScriptableObject.CreateInstance<ParelAvatarBodyIK>();
            try
            {
                second.AddComponent<ParelAdvancedAvatarDescriptor>().bodyIK = ik;
                var cache = new ParelSectionCache<ParelAvatarBodyIK>();
                Assert.AreSame(ParelAvatarSection.Game<ParelAvatarBodyIK>(), cache.For(first.transform));
                Assert.AreSame(ik, cache.For(second.transform));
                Assert.AreSame(ParelAvatarSection.Game<ParelAvatarBodyIK>(), cache.For(null));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(ik);
            }
        }

        [Test]
        public void WhoMayTouchNarrowsAvatarsButNeverTheWorld()
        {
            var owner = new GameObject("Owner");
            var other = new GameObject("Other");
            var contacts = ScriptableObject.CreateInstance<ParelAvatarContacts>();
            Func<Transform, Transform, bool> friends = ParelTouchRules.AreFriends;
            try
            {
                owner.AddComponent<ParelAdvancedAvatarDescriptor>().contacts = contacts;
                Transform me = owner.transform, them = other.transform;
                ParelTouchRules.AreFriends = (a, b) => true;
                foreach (ParelAvatarContacts.Touchers who in Enum.GetValues(typeof(ParelAvatarContacts.Touchers)))
                {
                    contacts.whoMayTouch = new ParelChoiceSetting { on = true, value = (int)who };
                    ParelTouchRules.Forget();
                    Assert.IsTrue(ParelTouchRules.Allows(me, null), who + ": world");
                    Assert.AreEqual(who != ParelAvatarContacts.Touchers.Nobody, ParelTouchRules.Allows(me, me), who + ": self");
                    Assert.AreEqual(who <= ParelAvatarContacts.Touchers.Friends, ParelTouchRules.Allows(me, them), who + ": a friend");
                    Assert.IsTrue(ParelTouchRules.Allows(them, me), who + ": an avatar without the section");
                }

                ParelTouchRules.AreFriends = null;
                contacts.whoMayTouch = new ParelChoiceSetting { on = true, value = (int)ParelAvatarContacts.Touchers.Friends };
                ParelTouchRules.Forget();
                Assert.IsFalse(ParelTouchRules.Allows(me, them), "friendship unknown");
            }
            finally
            {
                ParelTouchRules.AreFriends = friends;
                ParelTouchRules.Forget();
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(other);
                Object.DestroyImmediate(contacts);
            }
        }

        [Test]
        public void AppearanceRowsReachRenderersBelowAndLaterRowsWin()
        {
            var root = new GameObject("Avatar", typeof(Animator));
            var hat = new GameObject("Hat", typeof(MeshRenderer));
            hat.transform.SetParent(root.transform);
            var brim = new GameObject("Brim", typeof(MeshRenderer));
            brim.transform.SetParent(hat.transform);
            var look = ScriptableObject.CreateInstance<ParelAvatarAppearance>();
            try
            {
                look.parts.Add(new ParelAvatarAppearance.Part { target = new ParelBoneRef { kind = ParelBoneRef.Kind.FromRoot, path = "Hat" }, hideInFirstPerson = true });
                look.parts.Add(new ParelAvatarAppearance.Part { target = new ParelBoneRef { kind = ParelBoneRef.Kind.FromRoot, path = "Hat/Brim" }, seenBy = ParelAvatarAppearance.SeenBy.OnlyOthers });
                var rules = new Dictionary<Renderer, ParelAvatarAppearance.Part>();
                look.Resolve(root.GetComponent<Animator>(), rules);

                Assert.AreEqual(2, rules.Count);
                Assert.IsTrue(rules[hat.GetComponent<Renderer>()].hideInFirstPerson);
                ParelAvatarAppearance.Part brimRule = rules[brim.GetComponent<Renderer>()];
                Assert.AreEqual(ParelAvatarAppearance.SeenBy.OnlyOthers, brimRule.seenBy);
                Assert.IsFalse(brimRule.hideInFirstPerson, "the later row replaces the earlier one");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(look);
            }
        }

        [Test]
        public void BodyIKConflictsAreReportedAndResolved()
        {
            var ik = ScriptableObject.CreateInstance<ParelAvatarBodyIK>();
            try
            {
                ik.roomWalkStart = new ParelFloatSetting { on = true, value = 0.5f };
                ik.roomWalkStop = new ParelFloatSetting { on = true, value = 1.5f };
                Assert.AreEqual(0.5f, ik.RoomWalkStop);
                Assert.AreEqual(1, ik.Conflicts().Count());
            }
            finally
            {
                Object.DestroyImmediate(ik);
            }
        }

        [Test]
        public void BoneRefsFindTheSameBoneOnAnotherAvatarWithTheSameRig()
        {
            GameObject a = Rig("A", out Transform tailA);
            GameObject b = Rig("B", out Transform tailB);
            try
            {
                ParelBoneRef reference = ParelBoneRef.For(tailA, a.GetComponent<Animator>());
                Assert.AreEqual(ParelBoneRef.Kind.FromRoot, reference.kind);
                Assert.AreEqual("Armature/Hips/Tail", reference.path);
                Assert.AreSame(tailA, reference.Resolve(a.GetComponent<Animator>()));
                Assert.AreSame(tailB, reference.Resolve(b.GetComponent<Animator>()));
                Assert.IsNull(default(ParelBoneRef).Resolve(a.GetComponent<Animator>()));
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void ParameterAccessFollowsListsAndExtrasAvoidBuiltinNames()
        {
            var rules = ScriptableObject.CreateInstance<ParelAvatarParameters>();
            try
            {
                Assert.IsTrue(rules.WorldMayRead("Outfit") && rules.WorldMaySet("Outfit") && rules.AppMaySet("Outfit") && rules.AppsMayResize);
                rules.worldsSet = new ParelChoiceSetting { on = true, value = (int)ParelAvatarParameters.Access.Listed };
                rules.worldSettable.Add("Toy/*");
                rules.appsSet = new ParelChoiceSetting { on = true, value = (int)ParelAvatarParameters.Access.None };
                rules.worldsRead = new ParelChoiceSetting { on = true, value = (int)ParelAvatarParameters.Access.Listed };
                Assert.IsTrue(rules.WorldMaySet("Toy/Spin"));
                Assert.IsFalse(rules.WorldMaySet("Outfit"));
                Assert.IsFalse(rules.AppMaySet("Toy/Spin"));
                Assert.IsFalse(rules.WorldMayRead("Outfit"));
                Assert.AreEqual(1, rules.Conflicts().Count());
                foreach (var extra in ParelAvatarParameters.ExtraBuiltins)
                    foreach (string name in extra.Names) Assert.IsFalse(ParelAvatarBuiltinParameters.IsBuiltin(name), name);
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void WalkingClipsRetimeToTheGameSpeedOfTheirSlot()
        {
            var clip = new AnimationClip();
            try
            {
                foreach (ParelAvatarWalking.LocomotionClip slot in Enum.GetValues(typeof(ParelAvatarWalking.LocomotionClip)))
                    Assert.GreaterOrEqual(ParelAvatarWalking.GameSpeed(slot), 0f, slot.ToString());
                ParelAvatarWalking.ClipOverride Row(ParelAvatarWalking.LocomotionClip slot, float madeFor) =>
                    new ParelAvatarWalking.ClipOverride { slot = slot, clip = clip, madeFor = madeFor };
                Assert.AreEqual(2f, ParelAvatarWalking.Retiming(Row(ParelAvatarWalking.LocomotionClip.WalkForward, 0.72f)), 1e-4f);
                Assert.AreEqual(1f, ParelAvatarWalking.Retiming(Row(ParelAvatarWalking.LocomotionClip.WalkForward, 0f)));
                Assert.AreEqual(1f, ParelAvatarWalking.Retiming(Row(ParelAvatarWalking.LocomotionClip.RunForward, 3.6f)));
                Assert.AreEqual(1f, ParelAvatarWalking.Retiming(Row(ParelAvatarWalking.LocomotionClip.Idle, 1f)));
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        private static GameObject Rig(string name, out Transform tail)
        {
            var root = new GameObject(name, typeof(Animator));
            var armature = new GameObject("Armature").transform;
            armature.SetParent(root.transform);
            var hips = new GameObject("Hips").transform;
            hips.SetParent(armature);
            tail = new GameObject("Tail").transform;
            tail.SetParent(hips);
            return root;
        }
    }
}
