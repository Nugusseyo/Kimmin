using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JCJ.Editor
{
    /// <summary>
    /// Art/People 모델 전용(Generic) 동작을 어떤 Humanoid 모델도 쓸 수 있는 동작으로 옮겨 적는다.
    /// 원래 모델에 동작을 재생하고, 같은 자세를 한 사람 뼈대에서 근육 값을 읽는다.
    /// </summary>
    internal sealed class HumanoidClipBaker : IDisposable
    {
        private const float FrameRate = 30f;
        // 근육 값의 이만한 차이는 눈에 보이지 않는다(약 0.3도).
        private const float Tolerance = 0.004f;
        // 몸의 위치(3)와 방향(4). 그 뒤로 근육 값이 이어진다.
        private const int RootChannels = 7;

        private static readonly string[] Channels = new[]
            { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" }
            .Concat(HumanTrait.MuscleName.Select(ToPropertyName)).ToArray();

        private readonly GameObject source;
        private readonly GameObject skeleton;
        private readonly BodyMap sourceMap;
        // 부모가 앞에 온다. 회전을 차례로 넣어야 자식이 다시 돌아가지 않는다.
        private readonly List<(HumanBodyBones part, Transform from, Transform to)> bones =
            new List<(HumanBodyBones, Transform, Transform)>();
        private readonly Avatar avatar;
        private readonly HumanPoseHandler handler;

        /// <param name="people">Art/People의 모델(또는 그 뼈대를 쓰는 적의 Animator)</param>
        private HumanoidClipBaker(Animator people)
        {
            source = Object.Instantiate(people.gameObject);
            source.hideFlags = HideFlags.HideAndDontSave;
            source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            source.transform.localScale = Vector3.one;
            sourceMap = new BodyMap(source.GetComponent<Animator>());
            // 체형 보정으로 바뀐 본 크기가 뼈대 비율에 섞이지 않게 한다.
            foreach (var bone in sourceMap.Bones.Values) bone.localScale = Vector3.one;

            skeleton = new GameObject("Skeleton") { hideFlags = HideFlags.HideAndDontSave };
            BuildSkeleton();
            StandInTPose();
            avatar = BuildAvatar();
            handler = new HumanPoseHandler(avatar, skeleton.transform);
        }

        public void Dispose()
        {
            handler.Dispose();
            Object.DestroyImmediate(avatar);
            Object.DestroyImmediate(skeleton);
            Object.DestroyImmediate(source);
        }

        /// <summary>적이 쓰던 Animator Controller를 복사해 모든 동작을 Humanoid용으로 바꾼다. 원본은 그대로 둔다.</summary>
        internal static AnimatorController CreateController(Animator people, string path)
        {
            var replaced = people.runtimeAnimatorController as AnimatorOverrideController;
            var original = (AnimatorController)(replaced ? replaced.runtimeAnimatorController
                : people.runtimeAnimatorController);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), path);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);

            using var baker = new HumanoidClipBaker(people);
            var layers = controller.layers;
            var bodyMotions = new Dictionary<string, AnimationClip>();
            for (var i = 0; i < layers.Length; i++)
            {
                var isAdditive = layers[i].blendingMode == AnimatorLayerBlendingMode.Additive;
                var used = new HashSet<AvatarMaskBodyPart>();
                foreach (var child in layers[i].stateMachine.states)
                {
                    if (child.state.motion is not AnimationClip clip) continue;
                    if (replaced) clip = replaced[clip];
                    if (i == 0) bodyMotions[child.state.name] = clip;
                    // 손만 움직이는 동작도 Humanoid에서는 팔 전체를 덮어쓴다. 같은 상태의 몸 동작 위에 얹어 옮긴다.
                    AnimationClip under = null;
                    if (i > 0 && !isAdditive) bodyMotions.TryGetValue(child.state.name, out under);
                    var baked = baker.Bake(clip, under, isAdditive);
                    AssetDatabase.AddObjectToAsset(baked, controller);
                    child.state.motion = baked;
                    used.UnionWith(AnimatedParts(clip));
                }
                if (i == 0 || isAdditive) continue;
                layers[i].avatarMask = CreateMask(layers[i].name, used);
                AssetDatabase.AddObjectToAsset(layers[i].avatarMask, controller);
            }
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            return controller;
        }

        private AnimationClip Bake(AnimationClip clip, AnimationClip under, bool isAdditive)
        {
            var timing = under ? under : clip;
            var frames = Mathf.Max(1, Mathf.RoundToInt(timing.length * FrameRate));
            var keys = new Keyframe[Channels.Length][];
            for (var i = 0; i < keys.Length; i++) keys[i] = new Keyframe[frames + 1];

            var pose = new HumanPose();
            var lastRotation = Quaternion.identity;
            for (var frame = 0; frame <= frames; frame++)
            {
                var time = timing.length * frame / frames;
                if (under) under.SampleAnimation(source, time);
                clip.SampleAnimation(source, Mathf.Min(time, clip.length));
                CopyPose();
                handler.GetHumanPose(ref pose);

                // 같은 방향을 나타내는 두 값 사이를 오가면 중간 프레임에서 몸이 뒤집힌다.
                var rotation = pose.bodyRotation;
                if (Quaternion.Dot(rotation, lastRotation) < 0f)
                    rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                lastRotation = rotation;
                for (var i = 0; i < keys.Length; i++)
                    keys[i][frame] = new Keyframe(time, i < 3 ? pose.bodyPosition[i]
                        : i < RootChannels ? rotation[i - 3] : pose.muscles[i - RootChannels]);
            }

            var baked = new AnimationClip { name = clip.name, frameRate = FrameRate };
            AnimationUtility.SetEditorCurves(baked,
                Channels.Select(name => EditorCurveBinding.FloatCurve("", typeof(Animator), name)).ToArray(),
                keys.Select(ToCurve).ToArray());

            var settings = AnimationUtility.GetAnimationClipSettings(baked);
            settings.loopTime = timing.isLooping;
            // 이동은 EnemyMover가 맡으므로 몸의 움직임을 모두 자세에 담는다.
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            if (isAdditive)
            {
                settings.hasAdditiveReferencePose = true;
                settings.additiveReferencePoseClip = baked;
            }
            AnimationUtility.SetAnimationClipSettings(baked, settings);
            return baked;
        }

        private void CopyPose()
        {
            foreach (var (part, from, to) in bones)
            {
                to.rotation = from.rotation;
                if (part == HumanBodyBones.Hips) to.position = from.position;
            }
        }

        // 원래 모델은 발이 다리의 자식이 아니라 Humanoid 아바타를 바로 만들 수 없다. 사람 순서로 이은 뼈대를 따로 만든다.
        private void BuildSkeleton()
        {
            var made = new Dictionary<HumanBodyBones, Transform>();
            foreach (var part in sourceMap.Bones.Keys.OrderBy(Depth))
            {
                var parent = HumanTrait.GetParentBone((int)part);
                while (parent >= 0 && !made.ContainsKey((HumanBodyBones)parent)) parent = HumanTrait.GetParentBone(parent);
                var from = sourceMap.Bones[part];
                var bone = new GameObject(part.ToString()).transform;
                bone.SetParent(parent < 0 ? skeleton.transform : made[(HumanBodyBones)parent]);
                bone.SetPositionAndRotation(from.position, from.rotation);
                made.Add(part, bone);
                bones.Add((part, from, bone));
            }
        }

        private static int Depth(HumanBodyBones part)
        {
            var depth = 0;
            for (var index = HumanTrait.GetParentBone((int)part); index >= 0; index = HumanTrait.GetParentBone(index)) depth++;
            return depth;
        }

        // 근육 값은 팔을 벌리고 선 자세를 기준으로 잰다. 원래 모델은 싸우는 자세로 서 있어 본마다 돌려 세운다.
        private void StandInTPose()
        {
            var turns = new Dictionary<HumanBodyBones, Quaternion>();
            Vector3 At(HumanBodyBones part) => sourceMap.Bones[part].position;
            void Turn(HumanBodyBones part, Vector3 along, Vector3 bend, Vector3 toAlong, Vector3 toBend) =>
                turns[part] = Quaternion.LookRotation(toAlong, toBend)
                              * Quaternion.Inverse(Quaternion.LookRotation(along, bend));

            Turn(HumanBodyBones.Hips, At(HumanBodyBones.RightUpperLeg) - At(HumanBodyBones.LeftUpperLeg), Vector3.up,
                Vector3.right, Vector3.up);
            foreach (var isLeft in new[] { true, false })
            {
                HumanBodyBones Side(HumanBodyBones left, HumanBodyBones right) => isLeft ? left : right;
                var upperArm = Side(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
                var lowerArm = Side(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm);
                var hand = Side(HumanBodyBones.LeftHand, HumanBodyBones.RightHand);
                var middle = Side(HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal);
                var thumb = Side(HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.RightThumbIntermediate);
                var upperLeg = Side(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg);
                var lowerLeg = Side(HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg);
                var foot = Side(HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot);

                var outward = isLeft ? Vector3.left : Vector3.right;
                var elbow = At(lowerArm) - (At(upperArm) + At(hand)) * 0.5f;
                Turn(upperArm, At(lowerArm) - At(upperArm), elbow, outward, Vector3.back);
                Turn(lowerArm, At(hand) - At(lowerArm), elbow, outward, Vector3.back);
                Turn(hand, At(middle) - At(hand), At(thumb) - At(hand), outward, Vector3.forward);
                foreach (var (part, _, _) in bones)
                    if (BodyPartOf(part) == (isLeft ? AvatarMaskBodyPart.LeftFingers : AvatarMaskBodyPart.RightFingers))
                        turns[part] = turns[hand];

                var knee = At(lowerLeg) - (At(upperLeg) + At(foot)) * 0.5f;
                Turn(upperLeg, At(lowerLeg) - At(upperLeg), knee, Vector3.down, Vector3.forward);
                Turn(lowerLeg, At(foot) - At(lowerLeg), knee, Vector3.down, Vector3.forward);
                var toes = sourceMap.Bones[foot].GetChild(0).position - At(foot);
                Turn(foot, Vector3.ProjectOnPlane(toes, Vector3.up), Vector3.up, Vector3.forward, Vector3.up);
            }
            foreach (var (part, from, to) in bones)
                to.rotation = turns.TryGetValue(part, out var turn) ? turn * from.rotation : from.rotation;
        }

        private Avatar BuildAvatar()
        {
            var built = AvatarBuilder.BuildHumanAvatar(skeleton, new HumanDescription
            {
                human = bones.Select(bone => new HumanBone
                {
                    boneName = bone.to.name,
                    humanName = HumanTrait.BoneName[(int)bone.part],
                    limit = new HumanLimit { useDefaultValues = true },
                }).ToArray(),
                skeleton = skeleton.GetComponentsInChildren<Transform>().Select(bone => new SkeletonBone
                {
                    name = bone.name,
                    position = bone.localPosition,
                    rotation = bone.localRotation,
                    scale = bone.localScale,
                }).ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f,
            });
            built.hideFlags = HideFlags.HideAndDontSave;
            return built;
        }

        private static IEnumerable<AvatarMaskBodyPart> AnimatedParts(AnimationClip clip)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                if (BodyMap.TryGetPart(binding.path.Substring(binding.path.LastIndexOf('/') + 1), out var part))
                    yield return BodyPartOf(part);
        }

        private static AvatarMask CreateMask(string name, HashSet<AvatarMaskBodyPart> used)
        {
            var mask = new AvatarMask { name = name };
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, used.Contains(part));
            return mask;
        }

        private static AvatarMaskBodyPart BodyPartOf(HumanBodyBones part)
        {
            var name = part.ToString();
            var isLeft = name.StartsWith("Left");
            if (name.EndsWith("Proximal") || name.EndsWith("Intermediate") || name.EndsWith("Distal"))
                return isLeft ? AvatarMaskBodyPart.LeftFingers : AvatarMaskBodyPart.RightFingers;
            if (name.EndsWith("Shoulder") || name.EndsWith("Arm") || name.EndsWith("Hand"))
                return isLeft ? AvatarMaskBodyPart.LeftArm : AvatarMaskBodyPart.RightArm;
            if (name.EndsWith("Leg") || name.EndsWith("Foot"))
                return isLeft ? AvatarMaskBodyPart.LeftLeg : AvatarMaskBodyPart.RightLeg;
            return part is HumanBodyBones.Neck or HumanBodyBones.Head ? AvatarMaskBodyPart.Head : AvatarMaskBodyPart.Body;
        }

        // 프레임마다 모두 적으면 파일이 수십 MB가 된다. 앞뒤를 직선으로 이어도 같은 값이 나오는 키는 뺀다.
        private static AnimationCurve ToCurve(Keyframe[] keys)
        {
            var kept = new List<Keyframe> { keys[0] };
            KeepBends(keys, 0, keys.Length - 1, kept);
            kept.Add(keys[^1]);
            var curve = new AnimationCurve(kept.ToArray());
            for (var i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            return curve;
        }

        private static void KeepBends(Keyframe[] keys, int from, int to, List<Keyframe> kept)
        {
            var worst = Tolerance;
            var bend = -1;
            for (var i = from + 1; i < to; i++)
            {
                var line = Mathf.Lerp(keys[from].value, keys[to].value, (float)(i - from) / (to - from));
                var error = Mathf.Abs(keys[i].value - line);
                if (error <= worst) continue;
                worst = error;
                bend = i;
            }
            if (bend < 0) return;
            KeepBends(keys, from, bend, kept);
            kept.Add(keys[bend]);
            KeepBends(keys, bend, to, kept);
        }

        // 손가락은 근육 이름과 클립에 적는 이름이 다르다. "Left Index 1 Stretched"는 "LeftHand.Index.1 Stretched"다.
        private static string ToPropertyName(string muscle)
        {
            var words = muscle.Split(' ');
            return words[1] is "Thumb" or "Index" or "Middle" or "Ring" or "Little"
                ? $"{words[0]}Hand.{words[1]}.{string.Join(" ", words.Skip(2))}"
                : muscle;
        }
    }
}
