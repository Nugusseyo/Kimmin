using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JCJ.Editor
{
    /// <summary>모델 표면 찾기, 약점 생성과 삭제, 맞을 수 있는 위치인지 검사.</summary>
    internal static class WeakPointPlacer
    {
        internal const string RootName = "WeakPoints";
        internal const float DefaultRadius = 0.25f;
        private const float ViewDistance = 30f;

        /// <param name="bone">애니메이션 중 따라갈 본. 없으면 적 루트에 고정된다</param>
        internal static EnemyWeakPoint Create(Enemy enemy, Vector3 worldPosition, Transform bone = null,
            float radius = DefaultRadius)
        {
            var root = enemy.transform.Find(RootName);
            if (!root)
            {
                root = new GameObject(RootName).transform;
                root.gameObject.layer = enemy.gameObject.layer;
                root.SetParent(enemy.transform, false);
                Undo.RegisterCreatedObjectUndo(root.gameObject, "약점 추가");
            }

            var item = new GameObject($"WeakPoint {root.childCount + 1}",
                typeof(SphereCollider), typeof(EnemyWeakPoint));
            item.layer = enemy.gameObject.layer;
            item.transform.SetParent(root, false);
            item.transform.position = worldPosition;

            var weakPoint = item.GetComponent<EnemyWeakPoint>();
            weakPoint.label = $"약점 {root.childCount}";
            weakPoint.radius = radius;
            weakPoint.followBone = bone;
            weakPoint.ApplyRadius();
            Undo.RegisterCreatedObjectUndo(item, "약점 추가");
            return weakPoint;
        }

        /// <summary>약점을 지우고, 보스 패턴의 목록에서도 뺀다.</summary>
        internal static void Delete(Enemy enemy, EnemyWeakPoint weakPoint)
        {
            foreach (var pattern in enemy.GetComponents<ChargePattern>())
            {
                Undo.RecordObject(pattern, "약점 삭제");
                pattern.weakPoints = Array.FindAll(pattern.weakPoints, item => item && item != weakPoint);
                PrefabUtility.RecordPrefabInstancePropertyModifications(pattern);
            }
            Undo.DestroyObjectImmediate(weakPoint.gameObject);
        }

        /// <summary>적의 정면에서 쐈을 때 몸통 판정에 먼저 막혀 맞지 않는 약점인지 검사한다.</summary>
        internal static bool IsBuried(Enemy enemy, EnemyWeakPoint weakPoint)
        {
            Physics.SyncTransforms();
            var forward = enemy.transform.forward;
            var ray = new Ray(weakPoint.transform.position + forward * ViewDistance, -forward);
            if (!weakPoint.GetComponent<Collider>().Raycast(ray, out var target, ViewDistance * 2f)) return true;
            foreach (var body in enemy.GetComponentsInChildren<Collider>())
                if (!body.GetComponent<EnemyWeakPoint>() && body.Raycast(ray, out var hit, ViewDistance * 2f)
                    && hit.distance < target.distance) return true;
            return false;
        }

        /// <summary>약점을 옆에 복제한다. 차지 중에만 열리는 약점이면 복제본도 함께 열리게 한다.</summary>
        internal static EnemyWeakPoint Duplicate(Enemy enemy, EnemyWeakPoint source)
        {
            var copy = Object.Instantiate(source, source.transform.parent);
            copy.name = source.name + " Copy";
            copy.label = source.label + " 복사";
            Undo.RegisterCreatedObjectUndo(copy.gameObject, "약점 복제");

            var position = source.transform.position + enemy.transform.right * (source.radius * 2f);
            if (TryPickFront(enemy, position, out var point, out var bone))
            {
                position = point;
                copy.followBone = bone;
            }
            copy.transform.position = position;

            foreach (var pattern in enemy.GetComponents<ChargePattern>())
            {
                if (Array.IndexOf(pattern.weakPoints, source) < 0) continue;
                Undo.RecordObject(pattern, "약점 복제");
                ArrayUtility.Add(ref pattern.weakPoints, copy);
                PrefabUtility.RecordPrefabInstancePropertyModifications(pattern);
            }
            return copy;
        }

        /// <summary>약점을 옮기고, 옮긴 자리의 본을 따라가게 한다.</summary>
        internal static void Move(Enemy enemy, EnemyWeakPoint weakPoint, Vector3 position)
        {
            Undo.RecordObjects(new Object[] { weakPoint, weakPoint.transform }, "약점 이동");
            weakPoint.transform.position = position;
            // 앞에 표면이 없는 곳(머리 위 등)으로 옮기면 따라가던 본을 유지한다.
            if (TryPickFront(enemy, position, out _, out var bone)) weakPoint.followBone = bone;
            PrefabUtility.RecordPrefabInstancePropertyModifications(weakPoint);
        }

        /// <summary>차지와 명령이 열어 주지 않아 게임에서 한 번도 맞지 않는 약점인지 검사한다.</summary>
        internal static bool NeverOpens(Enemy enemy, EnemyWeakPoint weakPoint) => !weakPoint.alwaysExposed
            && !Array.Exists(enemy.GetComponents<ChargePattern>(),
                pattern => Array.IndexOf(pattern.weakPoints, weakPoint) >= 0)
            && !Array.Exists(enemy.GetComponents<IncitePattern>(),
                pattern => Array.IndexOf(pattern.weakPoints, weakPoint) >= 0);

        private static bool TryPickFront(Enemy enemy, Vector3 position, out Vector3 point, out Transform bone)
        {
            var forward = enemy.transform.forward;
            return TryPickSurface(enemy, new Ray(position + forward * ViewDistance, -forward), out point, out bone);
        }

        /// <summary>콜라이더 없이 보이는 메시와 직접 교차 검사한다. 스킨 메시도 현재 자세로 검사한다.</summary>
        /// <param name="bone">맞은 자리를 가장 크게 움직이는 본. 움직이지 않는 메시면 그 오브젝트</param>
        internal static bool TryPickSurface(Enemy enemy, Ray ray, out Vector3 point, out Transform bone)
        {
            var best = float.MaxValue;
            var vertex = 0;
            Renderer picked = null;
            foreach (var renderer in enemy.GetComponentsInChildren<Renderer>())
            {
                // 스킨 메시의 bounds는 자세나 체형을 바꾼 만큼 따라오지 않아 믿을 수 없다.
                if (renderer is not SkinnedMeshRenderer && !renderer.bounds.IntersectRay(ray)) continue;
                using var surface = new RendererSurface(renderer);
                if (!Raycast(surface, ray, best, out var distance, out var hitVertex)) continue;
                best = distance;
                vertex = hitVertex;
                picked = renderer;
            }
            point = ray.GetPoint(picked ? best : 0f);
            bone = !picked ? null : picked is SkinnedMeshRenderer skinned ? StrongestBone(skinned, vertex) : picked.transform;
            return picked;
        }

        private static Transform StrongestBone(SkinnedMeshRenderer renderer, int vertex)
        {
            var weights = renderer.sharedMesh.boneWeights;
            // 움직이는 본 없이 표정만 있는 메시
            if (weights.Length == 0) return renderer.transform;
            // 가중치는 큰 것부터 적혀 있다.
            return renderer.bones[weights[vertex].boneIndex0];
        }

        /// <param name="limit">이보다 먼 것은 무시한다</param>
        private static bool Raycast(in RendererSurface surface, Ray ray, float limit, out float distance, out int vertex)
        {
            // 크기까지 되돌린 광선이므로 구한 거리는 월드 거리와 같다.
            var toLocal = surface.ToWorld.inverse;
            var origin = toLocal.MultiplyPoint3x4(ray.origin);
            var direction = toLocal.MultiplyVector(ray.direction);
            distance = limit;
            vertex = -1;
            for (var i = 0; i + 2 < surface.Triangles.Length; i += 3)
            {
                var first = surface.Triangles[i];
                if (!RayTriangle(origin, direction, surface.Vertices[first], surface.Vertices[surface.Triangles[i + 1]],
                        surface.Vertices[surface.Triangles[i + 2]], out var t) || t >= distance) continue;
                distance = t;
                vertex = first;
            }
            return vertex >= 0;
        }

        // Möller–Trumbore 교차 검사
        private static bool RayTriangle(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0f;
            var ab = b - a;
            var ac = c - a;
            var p = Vector3.Cross(direction, ac);
            var determinant = Vector3.Dot(ab, p);
            if (determinant == 0f) return false;
            var s = origin - a;
            var u = Vector3.Dot(s, p) / determinant;
            if (u < 0f || u > 1f) return false;
            var q = Vector3.Cross(s, ab);
            var v = Vector3.Dot(direction, q) / determinant;
            if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(ac, q) / determinant;
            return t > 0f;
        }
    }
}
