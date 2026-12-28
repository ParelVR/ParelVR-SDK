using System;
using System.Collections.Generic;
using NUnit.Framework;
using ParelVR.AvatarSDK;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ParelVR.SDK.Tests
{
    public class ParelMotionBoneTests
    {
        private const int Bones = 4;
        private const float BoneLength = 0.1f;

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<ParelMotionBone> _registered = new List<ParelMotionBone>();
        private readonly List<ParelMotionBoneWorld.Nearby> _world = new List<ParelMotionBoneWorld.Nearby>();

        [TearDown]
        public void TearDown()
        {
            foreach (ParelMotionBone bone in _registered) ParelMotionBoneSystem.Unregister(bone);
            _registered.Clear();
            foreach (GameObject go in _created)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _created.Clear();
            ParelMotionBoneWorld.ReleaseProbe();
        }

        /// <summary>A straight chain of <see cref="Bones"/> bones along +X under a holder object at the origin, which is an avatar root when <paramref name="avatar"/>.</summary>
        private ParelMotionBone MakeChain(out Transform holder, bool avatar = false)
        {
            var go = new GameObject("MotionBoneTest");
            _created.Add(go);
            if (avatar) go.AddComponent<ParelAvatarDescriptor>();
            holder = go.transform;
            Transform parent = holder;
            Transform chainRoot = null;
            for (int i = 0; i < Bones; i++)
            {
                Transform bone = new GameObject("Bone" + i).transform;
                bone.SetParent(parent, false);
                bone.localPosition = i == 0 ? Vector3.zero : Vector3.right * BoneLength;
                if (i == 0) chainRoot = bone;
                parent = bone;
            }
            var motionBone = go.AddComponent<ParelMotionBone>();
            motionBone.rootTransform = chainRoot;
            return motionBone;
        }

        /// <summary>Runs frames the way ParelMotionBoneSystem does (prepare, then simulate if ready).</summary>
        private static void Run(ParelMotionBone bone, float seconds, float fps)
        {
            int frames = Mathf.RoundToInt(seconds * fps);
            for (int i = 0; i < frames; i++) Frame(bone, 1f / fps);
        }

        private static void Frame(ParelMotionBone bone, float deltaTime)
        {
            bone.BeforeAnimation();
            if (bone.PrepareFrame()) bone.Simulate(deltaTime, bone.colliders);
        }

        private static float BoneAngle(Transform bone, Vector3 restDirection) =>
            Vector3.Angle(bone.GetChild(0).position - bone.position, restDirection);

        [Test]
        public void IsAnimated_UnanimatedBonesComeBack()
        {
            ParelMotionBone bone = MakeChain(out _);
            bone.isAnimated = true;
            bone.limitType = ParelMotionBone.LimitType.Angle;
            bone.maxAngleX = 30f;
            bone.ExternalForce = Vector3.up * 2f;
            Run(bone, 1f, 90f);
            Assert.That(BoneAngle(bone.Root, Vector3.right), Is.LessThan(31f), "Is Animated pushed past its limit");

            bone.ExternalForce = Vector3.zero;
            Run(bone, 2f, 90f);
            Assert.That(BoneAngle(bone.Root, Vector3.right), Is.LessThan(1f), "Is Animated bone stayed where it was pushed");
        }

        [Test]
        public void IgnoreRoot_ChildBonesStayOnTheRoot()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            Transform second = new GameObject("Branch").transform;
            second.SetParent(bone.Root, false);
            second.localPosition = Vector3.forward * BoneLength;
            new GameObject("BranchTip").transform.SetParent(second, false);
            second.GetChild(0).localPosition = Vector3.forward * BoneLength;
            bone.multiChildType = ParelMotionBone.MultiChildType.Ignore;
            bone.limitType = ParelMotionBone.LimitType.Angle;
            bone.maxAngleX = 20f;
            Run(bone, 0.2f, 90f);

            Transform first = bone.Root.GetChild(0);
            for (int i = 0; i < 90; i++)
            {
                holder.position = Vector3.up * (0.1f * Mathf.Sin(i * 0.6f));
                Frame(bone, 1f / 90f);
                Assert.That(Vector3.Distance(first.position, holder.position + Vector3.right * BoneLength), Is.LessThan(1e-4f), "child of an unturned root moved");
                Assert.That(BoneAngle(first, Vector3.right), Is.LessThan(21f), $"frame {i} bent past the limit");
            }
        }

        [Test]
        public void LimitRotation_TurnsTheCone()
        {
            ParelMotionBone bone = MakeChain(out _);
            bone.limitType = ParelMotionBone.LimitType.Angle;
            bone.maxAngleX = 10f;
            bone.limitRotation = new Vector3(0f, 0f, 40f);
            Run(bone, 1f, 90f);
            // The rest direction sits outside the turned cone, so the bone rests on its edge, 30° from rest.
            Assert.That(BoneAngle(bone.Root, Vector3.right), Is.InRange(29f, 31f));
        }

        [Test]
        public void Polar_PitchAndYawHaveTheirOwnLimits()
        {
            foreach ((Vector3 push, float limit) in new[] { (Vector3.up * 3f, 40f), (Vector3.forward * 3f, 10f) })
            {
                ParelMotionBone bone = MakeChain(out _);
                bone.limitType = ParelMotionBone.LimitType.Polar;
                bone.maxAngleX = 10f;
                bone.maxAngleZ = 40f;
                bone.pull = 0.05f;
                bone.ExternalForce = push;
                Run(bone, 2f, 90f);
                Assert.That(BoneAngle(bone.Root, Vector3.right), Is.InRange(limit - 2f, limit + 1f), push.ToString());
            }
        }

        private static Vector3 Tip(ParelMotionBone bone) => bone.ParticlePosition(bone.ParticleCount - 1);

        /// <summary>The chain's last bone as shown (bones are simulated at 60 Hz steps and shown eased between them).</summary>
        private static Transform ShownTip(ParelMotionBone bone) => bone.Root.GetChild(0).GetChild(0).GetChild(0);

        [Test]
        public void RestingChain_StaysAtRest()
        {
            ParelMotionBone bone = MakeChain(out _);
            Run(bone, 2f, 72f);
            Assert.That(Vector3.Distance(Tip(bone), new Vector3(0.3f, 0f, 0f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void Gravity_SettlesAlikeAtDifferentFrameRates()
        {
            ParelMotionBone slow = MakeChain(out _);
            ParelMotionBone fast = MakeChain(out _);
            foreach (ParelMotionBone bone in new[] { slow, fast })
            {
                bone.gravity = 0.5f;
                bone.pull = 0.2f;
            }

            Run(slow, 4f, 30f);
            Run(fast, 4f, 144f);

            Assert.That(Tip(slow).y, Is.LessThan(-0.01f), "gravity should bend the chain");
            Assert.That(Vector3.Distance(Tip(slow), Tip(fast)), Is.LessThan(0.02f));
        }

        [Test]
        public void HighRefreshRate_MovesTheChainEveryFrame()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            bone.gravity = 0.3f;
            Run(bone, 0.5f, 120f);

            // Only every other 120 Hz frame takes a 60 Hz step; the shown chain still moves every frame.
            Transform tip = ShownTip(bone);
            for (int i = 0; i < 60; i++)
            {
                Vector3 before = tip.position;
                holder.position += Vector3.forward * (1f / 120f);
                Frame(bone, 1f / 120f);
                Assert.That(Vector3.Distance(before, tip.position), Is.GreaterThan(1e-6f), $"frame {i} did not advance");
            }
        }

        [Test]
        public void Teleport_ResetsInsteadOfWhipping()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            bone.gravity = 0.5f;
            Run(bone, 1f, 90f);

            holder.position += new Vector3(50f, 0f, 0f);
            Frame(bone, 1f / 90f);

            Assert.That(Vector3.Distance(Tip(bone), new Vector3(50.3f, 0f, 0f)), Is.LessThan(0.05f));
        }

        [Test]
        public void SnapTurn_CarriesTheChainRound()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            Run(bone, 0.5f, 90f);

            holder.rotation = Quaternion.Euler(0f, 90f, 0f);
            Frame(bone, 1f / 90f);

            Vector3 expected = Quaternion.Euler(0f, 90f, 0f) * new Vector3(0.3f, 0f, 0f);
            Assert.That(Vector3.Distance(Tip(bone), expected), Is.LessThan(0.01f));
        }

        /// <summary>How far the tip trails behind while the chain walks forward at 1.4 m/s for a second.</summary>
        private float WalkTrail(float immobile)
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            bone.gravity = 0f;
            bone.pull = 0.2f;
            bone.spring = 0.5f;
            bone.immobile = immobile;
            Run(bone, 0.5f, 90f);
            Transform tip = ShownTip(bone);
            float trail = 0f;
            for (int i = 0; i < 90; i++)
            {
                holder.position += Vector3.forward * (1.4f / 90f);
                Frame(bone, 1f / 90f);
                trail = Mathf.Max(trail, holder.position.z - tip.position.z);
            }
            return trail;
        }

        [Test]
        public void Walking_SwingsTheBones_ImmobileTakesItOff()
        {
            Assert.That(WalkTrail(0f), Is.GreaterThan(0.02f), "walking didn't move the bones");
            Assert.That(WalkTrail(1f), Is.LessThan(0.002f), "Immobile 1 still let walking move them");
        }

        [Test]
        public void Grab_StaysInsideTheAngleLimit()
        {
            ParelMotionBone bone = MakeChain(out _);
            bone.limitType = ParelMotionBone.LimitType.Angle;
            bone.maxAngleX = 30f;
            Run(bone, 0.2f, 90f);

            // Pull the tip back behind the root, which would fold the chain over on itself.
            bone.BeginGrab(bone.ParticleCount - 1);
            bone.SetGrabTarget(new Vector3(-0.3f, 0.1f, 0f));
            Run(bone, 1f, 90f);

            for (int i = 1; i < bone.ParticleCount; i++)
            {
                Vector3 dir = bone.ParticlePosition(i) - bone.ParticlePosition(i - 1);
                Assert.That(Vector3.Angle(Vector3.right, dir), Is.LessThan(31f), $"bone {i} bent past its limit");
            }
        }

        [Test]
        public void Stopping_JigglesPastRest()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            bone.gravity = 0f;
            bone.pull = 0.15f;
            bone.spring = 0.7f;
            Run(bone, 0.5f, 90f);
            for (int i = 0; i < 90; i++)
            {
                holder.position += Vector3.forward * (1f / 90f);
                Frame(bone, 1f / 90f);
            }

            float overshoot = 0f;
            for (int i = 0; i < 180; i++)
            {
                Frame(bone, 1f / 90f);
                overshoot = Mathf.Max(overshoot, Tip(bone).z - holder.position.z);
            }

            Assert.That(overshoot, Is.GreaterThan(0.003f), "no bounce when stopping");
            Assert.That(Mathf.Abs(Tip(bone).z - holder.position.z), Is.LessThan(0.002f), "did not settle");
        }

        [Test]
        public void AngleLimit_HoldsUnderGravity()
        {
            ParelMotionBone bone = MakeChain(out _);
            // 1.1: Gravity 1 turns the rest straight down; Pull takes the bones there, the limit stops them.
            bone.gravity = 1f;
            bone.pull = 0.5f;
            bone.spring = 0f;
            bone.limitType = ParelMotionBone.LimitType.Angle;
            bone.maxAngleX = 15f;
            Run(bone, 2f, 90f);

            for (int i = 1; i < bone.ParticleCount; i++)
            {
                Vector3 segment = bone.ParticlePosition(i) - bone.ParticlePosition(i - 1);
                Assert.That(Vector3.Angle(Vector3.right, segment), Is.LessThan(15.5f), $"bone {i}");
            }
        }

        [Test]
        public void DestroyedBone_RebuildsWithoutThrowing()
        {
            ParelMotionBone bone = MakeChain(out _);
            Run(bone, 0.2f, 90f);
            Assert.AreEqual(Bones, bone.ParticleCount);

            Object.DestroyImmediate(bone.Root.GetChild(0).GetChild(0).gameObject);

            Assert.DoesNotThrow(() => Run(bone, 0.2f, 90f));
            Assert.AreEqual(2, bone.ParticleCount);
        }

        [Test]
        public void NaNSetting_LeavesTheBonesInTheirPose()
        {
            ParelMotionBone bone = MakeChain(out _);
            bone.gravity = float.NaN;
            Run(bone, 0.5f, 90f);

            Transform tip = bone.Root.GetChild(0).GetChild(0).GetChild(0);
            Assert.That(Vector3.Distance(tip.position, new Vector3(0.3f, 0f, 0f)), Is.LessThan(1e-4f));
            Assert.IsFalse(float.IsNaN(Tip(bone).x));
        }

        [Test]
        public void Presets_StayInsideTheInspectorRanges()
        {
            ParelMotionBone bone = MakeChain(out _);
            foreach (ParelMotionBonePreset preset in Enum.GetValues(typeof(ParelMotionBonePreset)))
            {
                bone.pullCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                bone.ApplyPreset(preset);

                string name = preset.ToString();
                Assert.That(bone.pull, Is.InRange(0f, 1f), name);
                Assert.That(bone.spring, Is.InRange(0f, 1f), name);
                Assert.That(bone.stiffness, Is.InRange(0f, 1f), name);
                Assert.That(bone.gravity, Is.InRange(-1f, 1f), name);
                Assert.That(bone.gravityFalloff, Is.InRange(0f, 1f), name);
                Assert.That(bone.immobile, Is.InRange(0f, 1f), name);
                Assert.That(bone.maxAngleX, Is.InRange(0f, 180f), name);
                Assert.That(bone.maxStretch, Is.InRange(0f, 5f), name);
                Assert.That(bone.maxSquish, Is.InRange(0f, 1f), name);
                Assert.That(bone.stretchMotion, Is.InRange(0f, 1f), name);
                Assert.AreEqual(0, bone.pullCurve.length, name);
            }
        }

        /// <summary>The shown tip's side-to-side offset over time while the holder shakes for a second, then stands still.</summary>
        private List<Vector2> ShakePath(float fps)
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            bone.pull = 0.15f;
            bone.spring = 0.8f;
            Transform tip = bone.rootTransform.GetChild(0).GetChild(0).GetChild(0);
            var path = new List<Vector2>();
            float dt = 1f / fps, t = 0f;
            Frame(bone, dt);
            while (t < 2.5f)
            {
                t += dt;
                holder.position = Vector3.forward * (t < 1f ? Mathf.Sin(t * Mathf.PI * 3f) * 0.1f : 0f);
                Frame(bone, dt);
                path.Add(new Vector2(t, tip.position.z - holder.position.z));
            }
            return path;
        }

        private static float PathAt(List<Vector2> path, float t)
        {
            for (int i = 1; i < path.Count; i++)
            {
                if (path[i].x < t) continue;
                return Mathf.Lerp(path[i - 1].y, path[i].y, Mathf.InverseLerp(path[i - 1].x, path[i].x, t));
            }
            return path[path.Count - 1].y;
        }

        [Test]
        public void SameMotion_AtEveryFrameRate()
        {
            List<Vector2> reference = ShakePath(300f);
            foreach (float fps in new[] { 45f, 60f, 72f, 90f, 144f })
            {
                List<Vector2> path = ShakePath(fps);
                float worst = 0f;
                for (float t = 0.1f; t < 2.4f; t += 0.01f) worst = Mathf.Max(worst, Mathf.Abs(PathAt(path, t) - PathAt(reference, t)));
                Assert.That(worst, Is.LessThan(0.006f), $"{fps} fps strays {worst * 1000f:0.0} mm from 300 fps");
            }
        }

        [Test]
        public void Gravity11_TurnsTheRestByItsRatio_FalloffKeepsTheModelledPose()
        {
            float Hang(float falloff, float roll)
            {
                ParelMotionBone bone = MakeChain(out Transform holder);
                bone.gravity = 0.5f;
                bone.pull = 0.3f;
                bone.gravityFalloff = falloff;
                Run(bone, 0.05f, 90f);
                holder.rotation = Quaternion.Euler(0f, 0f, roll);
                Run(bone, 5f, 90f);
                return Vector3.Angle(Vector3.up, bone.ParticlePosition(1) - bone.ParticlePosition(0));
            }

            Assert.That(Hang(0f, 0f), Is.EqualTo(135f).Within(1f), "half way from sideways to straight down");
            Assert.That(Hang(1f, 0f), Is.EqualTo(90f).Within(1f), "Falloff 1 leaves the modelled pose alone");
            Assert.That(Hang(1f, 90f), Is.EqualTo(90f).Within(1f), "pointing up, Falloff 1 lets gravity back in");
        }

        [Test]
        public void IgnoreOtherMotionBones_LeavesTheirBonesAlone()
        {
            ParelMotionBone upper = MakeChain(out _);
            Transform lower = upper.rootTransform.GetChild(0).GetChild(0);
            var other = lower.gameObject.AddComponent<ParelMotionBone>();
            Frame(upper, 1f / 90f);
            Frame(other, 1f / 90f);
            Assert.AreEqual(2, upper.ParticleCount);
            Assert.AreEqual(2, other.ParticleCount);
            Assert.AreEqual(2, upper.ChainBoneCount(), "the count the SDK shows matches what is simulated");
        }

        [Test]
        public void Rebuild_KeepsTheRestPose()
        {
            ParelMotionBone bone = MakeChain(out _);
            bone.limitType = ParelMotionBone.LimitType.Angle;
            bone.maxAngleX = 30f;
            bone.ExternalForce = Vector3.up * 2f;
            Run(bone, 1f, 90f);
            Assert.That(BoneAngle(bone.Root, Vector3.right), Is.GreaterThan(20f), "the push should swing the chain");

            bone.Rebuild();
            bone.ExternalForce = Vector3.zero;
            Run(bone, 2f, 90f);
            Assert.That(BoneAngle(bone.Root, Vector3.right), Is.LessThan(1f), "the chain was read again mid-swing and kept that swing as its rest");
        }

        [Test]
        public void PausedFrame_HoldsThePose()
        {
            ParelMotionBone bone = MakeChain(out _);
            bone.ExternalForce = Vector3.up * 2f;
            Run(bone, 0.5f, 90f);
            Transform tip = ShownTip(bone);
            Vector3 swung = tip.position;

            Frame(bone, 0f);
            Assert.That(Vector3.Distance(tip.position, swung), Is.LessThan(1e-3f), "a frame with no time showed the rest pose");
        }

        [Test]
        public void NestedChain_SwingsWithTheChainItHangsFrom()
        {
            ParelMotionBone upper = MakeChain(out _);
            Transform bone1 = upper.Root.GetChild(0);
            Transform bone2 = bone1.GetChild(0);
            Transform bone3 = bone2.GetChild(0);
            var nested = bone2.gameObject.AddComponent<ParelMotionBone>();
            // Added outer chain first: the order that used to lose the outer chain's swing.
            foreach (ParelMotionBone bone in new[] { upper, nested })
            {
                ParelMotionBoneSystem.Register(bone);
                _registered.Add(bone);
            }
            upper.ExternalForce = Vector3.up * 2f;
            for (int i = 0; i < 90; i++)
            {
                ParelMotionBoneSystem.BeforeAnimation();
                ParelMotionBoneSystem.Simulate(1f / 90f);
            }

            Assert.That(BoneAngle(upper.Root, Vector3.right), Is.GreaterThan(20f), "the push should swing the outer chain");
            Assert.That(Vector3.Angle(bone2.position - bone1.position, bone3.position - bone2.position), Is.LessThan(1f), "the inner chain lost the outer chain's swing");
        }

        // ---- World Collision ----------------------------------------------------------------------

        /// <summary>A solid box whose top is at <paramref name="top"/>.</summary>
        private void MakeFloor(float top)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _created.Add(floor);
            floor.transform.localScale = new Vector3(4f, 1f, 4f);
            floor.transform.position = new Vector3(0f, top - 0.5f, 0f);
            Physics.SyncTransforms();
        }

        /// <summary>A one-sided mesh floor (no thickness at all) at height <paramref name="y"/>, facing up.</summary>
        private void MakeSheet(float y)
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-2f, 0f, -2f), new Vector3(-2f, 0f, 2f), new Vector3(2f, 0f, -2f), new Vector3(2f, 0f, 2f) },
                triangles = new[] { 0, 1, 2, 2, 1, 3 },
            };
            mesh.RecalculateNormals();
            var sheet = new GameObject("Sheet");
            _created.Add(sheet);
            sheet.transform.position = new Vector3(0f, y, 0f);
            sheet.AddComponent<MeshCollider>().sharedMesh = mesh;
            Physics.SyncTransforms();
        }

        /// <summary>One frame the way ParelMotionBoneSystem runs a World Collision chain.</summary>
        private void WorldFrame(ParelMotionBone bone, float deltaTime)
        {
            bone.BeforeAnimation();
            if (!bone.PrepareFrame()) return;
            ParelMotionBoneWorld.BeginFrame();
            ParelMotionBoneWorld.Collect(bone, ~0, _world);
            bone.Simulate(deltaTime, bone.colliders, _world);
        }

        private float LowestBone(ParelMotionBone bone)
        {
            float lowest = float.MaxValue;
            for (int i = 1; i < bone.ParticleCount; i++) lowest = Mathf.Min(lowest, bone.ParticlePosition(i).y);
            return lowest;
        }

        /// <summary>The lowest any bone of a gravity-hung chain gets over two seconds, with or without World Collision.</summary>
        private float HangOver(System.Action<float> floor, bool worldCollision)
        {
            ParelMotionBone bone = MakeChain(out _);
            floor(-0.1f);
            bone.worldCollision = worldCollision;
            bone.radius = 0.02f;
            bone.gravity = 1f;
            bone.pull = 0.5f;
            bone.spring = 0.3f;
            float lowest = float.MaxValue;
            for (int i = 0; i < 180; i++)
            {
                WorldFrame(bone, 1f / 90f);
                lowest = Mathf.Min(lowest, LowestBone(bone));
            }
            return lowest;
        }

        [Test]
        public void WorldCollision_BonesRestOnTheFloor()
        {
            Assert.That(HangOver(MakeFloor, false), Is.LessThan(-0.2f), "without World Collision the chain should hang through the floor");
            Assert.That(HangOver(MakeFloor, true), Is.GreaterThan(-0.1f + 0.02f - 0.005f), "a bone sank into the floor");
        }

        [Test]
        public void WorldCollision_ThinFloorCantBeCrossed()
        {
            Assert.That(HangOver(MakeSheet, true), Is.GreaterThan(-0.1f), "a bone passed through a floor with no thickness");
        }

        [Test]
        public void WorldCollision_FastFallStopsAtTheFloor()
        {
            ParelMotionBone bone = MakeChain(out _);
            MakeSheet(-0.1f);
            bone.worldCollision = true;
            bone.version = ParelMotionBone.Version.Version_1_0;
            bone.pull = 0.05f;
            Run(bone, 0.1f, 90f);
            // Pushed down far faster than a bone's own radius per step.
            bone.ExternalForce = Vector3.down * 40f;
            for (int i = 0; i < 60; i++)
            {
                WorldFrame(bone, 1f / 90f);
                Assert.That(LowestBone(bone), Is.GreaterThan(-0.1f), $"frame {i}: a bone got through");
            }
        }

        [Test]
        public void WorldCollision_LeavesItsOwnAvatarAlone()
        {
            ParelMotionBone bone = MakeChain(out Transform holder, true);
            var own = new GameObject("OwnCollider");
            own.transform.SetParent(holder, false);
            own.transform.localPosition = new Vector3(0.2f, 0f, 0f);
            own.AddComponent<SphereCollider>().radius = 0.1f;
            Physics.SyncTransforms();
            bone.worldCollision = true;
            for (int i = 0; i < 30; i++) WorldFrame(bone, 1f / 90f);
            Assert.AreEqual(0, _world.Count, "a collider on the chain's own avatar counted as the world");
            Assert.That(Vector3.Distance(Tip(bone), new Vector3(0.3f, 0f, 0f)), Is.LessThan(1e-3f));
        }

        [Test]
        public void WorldCollision_ChainFollowsItsRootThroughAWall()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _created.Add(wall);
            wall.transform.localScale = new Vector3(0.2f, 4f, 4f);
            wall.transform.position = new Vector3(-0.5f, 0f, 0f);
            Physics.SyncTransforms();
            bone.worldCollision = true;
            WorldFrame(bone, 1f / 90f);

            // The root walks through the wall (no-clip) with the chain trailing behind it.
            for (int i = 1; i <= 90; i++)
            {
                holder.position = Vector3.left * (i / 90f);
                WorldFrame(bone, 1f / 90f);
            }
            for (int i = 0; i < 90; i++) WorldFrame(bone, 1f / 90f);
            Assert.That(Vector3.Distance(Tip(bone), new Vector3(-0.7f, 0f, 0f)), Is.LessThan(0.05f), "the chain stayed caught on the wall");
        }

        [Test]
        public void WorldCollision_BonesBehindAOneSidedFloorComeBack()
        {
            ParelMotionBone bone = MakeChain(out _);
            // Hangs straight down through a floor with no thickness: its last two bones start under it.
            bone.Root.localRotation = Quaternion.Euler(0f, 0f, -90f);
            MakeSheet(-0.15f);
            bone.worldCollision = true;
            bone.radius = 0.02f;
            for (int i = 0; i < 180; i++) WorldFrame(bone, 1f / 90f);
            Assert.That(LowestBone(bone), Is.GreaterThan(-0.15f), "a bone that started under the floor stayed there");
        }

        [Test]
        public void WorldCollision_RestsOnAMovingFloor()
        {
            ParelMotionBone bone = MakeChain(out Transform holder);
            MakeFloor(-0.1f);
            Transform floor = _created[_created.Count - 1].transform;
            bone.worldCollision = true;
            bone.radius = 0.02f;
            bone.gravity = 1f;
            bone.pull = 0.5f;
            for (int i = 0; i < 180; i++) WorldFrame(bone, 1f / 90f);

            // The avatar and the floor go up together, as in a lift, at 3 m/s; steps fall part-way through frames.
            Transform tip = ShownTip(bone);
            for (int i = 0; i < 90; i++)
            {
                Vector3 lift = Vector3.up * (3f / 90f);
                holder.position += lift;
                floor.position += lift;
                WorldFrame(bone, 1f / 90f);
                float gap = tip.position.y - (floor.position.y + 0.5f);
                if (i >= 30) Assert.That(gap, Is.InRange(0.015f, 0.025f), $"frame {i}: the tip should rest one radius above the floor");
            }
        }

        [Test]
        public void WorldCollision_TightBudgetGoesToTheNearestChain()
        {
            ParelMotionBone near = MakeChain(out _);
            ParelMotionBone far = MakeChain(out Transform farHolder);
            farHolder.position = new Vector3(0f, 0f, 1f);
            MakeFloor(-0.1f);
            var viewer = new GameObject("Viewer");
            _created.Add(viewer);
            viewer.transform.position = new Vector3(0f, 0f, -1f);
            foreach (ParelMotionBone bone in new[] { far, near })
            {
                bone.worldCollision = true;
                bone.radius = 0.02f;
                bone.gravity = 1f;
                bone.pull = 0.5f;
                ParelMotionBoneSystem.Register(bone);
                _registered.Add(bone);
            }

            int budget = ParelMotionBoneSystem.MaxWorldChecksPerFrame;
            ParelMotionBoneSystem.Viewer = viewer.transform;
            // Enough for one chain resting on the floor (3 bones, 3 checks each, and finding the floor), not for two.
            ParelMotionBoneSystem.MaxWorldChecksPerFrame = 12;
            try
            {
                for (int i = 0; i < 180; i++)
                {
                    ParelMotionBoneSystem.BeforeAnimation();
                    ParelMotionBoneSystem.Simulate(1f / 90f);
                }
            }
            finally
            {
                ParelMotionBoneSystem.Viewer = null;
                ParelMotionBoneSystem.MaxWorldChecksPerFrame = budget;
            }
            Assert.That(LowestBone(near), Is.GreaterThan(-0.085f), "the nearer chain should have the world");
            Assert.That(LowestBone(far), Is.LessThan(-0.2f), "the farther chain should go without it");
        }
    }
}
