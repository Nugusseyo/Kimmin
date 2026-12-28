using System;
using System.Collections.Generic;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>
    /// 모델의 본을 사람 몸 부위로 찾는다. Humanoid 모델은 아바타로, Art/People의 모델은 본 이름으로 찾는다.
    /// 둘 다 아니면 비어 있다.
    /// </summary>
    internal sealed class BodyMap
    {
        private static readonly Dictionary<string, HumanBodyBones> PeopleNames = NamePeopleBones();

        private readonly Dictionary<HumanBodyBones, Transform> bones = new Dictionary<HumanBodyBones, Transform>();
        private readonly Dictionary<Transform, HumanBodyBones> parts = new Dictionary<Transform, HumanBodyBones>();

        internal BodyMap(Animator animator)
        {
            if (animator.avatar && animator.avatar.isHuman)
            {
                for (var part = HumanBodyBones.Hips; part < HumanBodyBones.LastBone; part++)
                    Add(part, animator.GetBoneTransform(part));
                return;
            }
            foreach (var bone in animator.GetComponentsInChildren<Transform>(true))
                if (PeopleNames.TryGetValue(bone.name, out var part)) Add(part, bone);
        }

        internal IReadOnlyDictionary<HumanBodyBones, Transform> Bones => bones;

        internal static bool TryGetPart(string peopleBone, out HumanBodyBones part) =>
            PeopleNames.TryGetValue(peopleBone, out part);

        /// <summary>본이 속한 부위. 사람 뼈대에 없는 본이면 가장 가까운 부모의 부위.</summary>
        internal bool TryGetPart(Transform bone, out HumanBodyBones part)
        {
            for (; bone; bone = bone.parent)
                if (parts.TryGetValue(bone, out part)) return true;
            part = default;
            return false;
        }

        /// <summary>그 부위의 본. 모델에 없는 부위(윗가슴 등)면 가장 가까운 부모 부위의 본.</summary>
        internal Transform Find(HumanBodyBones part)
        {
            for (var index = (int)part; index >= 0; index = HumanTrait.GetParentBone(index))
                if (bones.TryGetValue((HumanBodyBones)index, out var bone)) return bone;
            return null;
        }

        /// <summary>그 부위에 놓인 것의 위치를 재는 점. 손은 크기가 모델마다 달라 손잡이가 닿는 손가락 뿌리에서 잰다.</summary>
        internal Vector3 Anchor(HumanBodyBones part) => Find(part switch
        {
            HumanBodyBones.LeftHand => HumanBodyBones.LeftMiddleProximal,
            HumanBodyBones.RightHand => HumanBodyBones.RightMiddleProximal,
            _ => part,
        }).position;

        /// <summary>
        /// 쉬는 자세나 본의 축 방향이 달라도 같은 부위끼리 맞댈 수 있는 기준 방향.
        /// 팔은 뻗은 방향과 엄지로 정하고, 나머지는 적의 앞을 따른다.
        /// </summary>
        internal Quaternion Facing(HumanBodyBones part, Transform root)
        {
            var isLeft = part is HumanBodyBones.LeftLowerArm or HumanBodyBones.LeftHand;
            var isLowerArm = part is HumanBodyBones.LeftLowerArm or HumanBodyBones.RightLowerArm;
            if (!isLeft && !isLowerArm && part != HumanBodyBones.RightHand) return root.rotation;

            var hand = Find(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position;
            var thumb = Find(isLeft ? HumanBodyBones.LeftThumbIntermediate : HumanBodyBones.RightThumbIntermediate);
            var from = isLowerArm ? Find(part).position : hand;
            var to = isLowerArm ? hand : Anchor(part);
            // 손가락이 없는 모델은 팔 방향으로 대신한다.
            if ((to - from).sqrMagnitude < 0.000001f)
                from = Find(isLeft ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
            var side = thumb.position - hand;
            return Quaternion.LookRotation(to - from, side.sqrMagnitude > 0.000001f ? side : root.forward);
        }

        private void Add(HumanBodyBones part, Transform bone)
        {
            if (!bone) return;
            bones[part] = bone;
            parts[bone] = part;
        }

        // Art/People의 모델은 허리 아래의 'Body'가 다리와 상체를 함께 움직이는 골반이다.
        private static Dictionary<string, HumanBodyBones> NamePeopleBones()
        {
            var names = new Dictionary<string, HumanBodyBones>
            {
                ["Body"] = HumanBodyBones.Hips, ["Abdomen"] = HumanBodyBones.Spine, ["Torso"] = HumanBodyBones.Chest,
                ["Chest"] = HumanBodyBones.UpperChest, ["Neck"] = HumanBodyBones.Neck, ["Head"] = HumanBodyBones.Head,
            };
            var joints = new[] { "Proximal", "Intermediate", "Distal" };
            foreach (var side in new[] { "Left", "Right" })
            {
                void Name(string bone, string part) =>
                    names.Add($"{bone}.{side[0]}", (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), side + part));

                foreach (var part in new[] { "Shoulder", "UpperArm", "LowerArm", "UpperLeg", "LowerLeg", "Foot" })
                    Name(part, part);
                Name("Wrist", "Hand");
                for (var i = 0; i < joints.Length; i++)
                {
                    Name($"Thumb{i + 1}", "Thumb" + joints[i]);
                    // 엄지가 아닌 손가락의 1번은 손바닥 안의 뼈다.
                    foreach (var finger in new[] { "Index", "Middle", "Ring" })
                        Name($"{finger}{i + 2}", finger + joints[i]);
                    Name($"Pinky{i + 2}", "Little" + joints[i]);
                }
            }
            return names;
        }
    }
}
