using System;
using Unity.Collections;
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

        /// <summary>콜라이더 없이 보이는 메시와 직접 교차 검사한다. 스킨 메시도 현재 자세로 검사한다.</summary>
        /// <param name="bone">맞은 자리에서 가장 가까운 본. 움직이지 않는 메시면 그 오브젝트</param>
        internal static bool TryPickSurface(Enemy enemy, Ray ray, out Vector3 point, out Transform bone)
        {
            var best = float.MaxValue;
            point = default;
            Renderer picked = null;
            foreach (var renderer in enemy.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.bounds.IntersectRay(ray)) continue;

                Mesh baked = null;
                Mesh mesh = null;
                if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh)
                {
                    mesh = baked = new Mesh();
                    skinned.BakeMesh(baked, true);
                }
                else if (renderer.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;

                if (mesh && RaycastMesh(mesh, renderer.transform.localToWorldMatrix, ray, out var hit))
                {
                    var distance = Vector3.Dot(hit - ray.origin, ray.direction);
                    if (distance < best)
                    {
                        best = distance;
                        point = hit;
                        picked = renderer;
                    }
                }
                if (baked) Object.DestroyImmediate(baked);
            }
            bone = picked ? NearestBone(picked, point) : null;
            return picked;
        }

        private static Transform NearestBone(Renderer renderer, Vector3 point)
        {
            if (renderer is not SkinnedMeshRenderer skinned) return renderer.transform;
            Transform nearest = null;
            var best = float.MaxValue;
            foreach (var bone in skinned.bones)
            {
                if (!bone) continue;
                var distance = (bone.position - point).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = bone;
            }
            return nearest;
        }

        private static bool RaycastMesh(Mesh mesh, Matrix4x4 matrix, Ray worldRay, out Vector3 worldHit)
        {
            var inverse = matrix.inverse;
            var origin = inverse.MultiplyPoint3x4(worldRay.origin);
            var direction = inverse.MultiplyVector(worldRay.direction);
            var best = float.MaxValue;

            // Read/Write가 꺼진 모델도 읽을 수 있는 에디터 전용 API.
            using var dataArray = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data = dataArray[0];
            using var vertices = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            data.GetVertices(vertices);
            for (var sub = 0; sub < data.subMeshCount; sub++)
            {
                var descriptor = data.GetSubMesh(sub);
                if (descriptor.topology != MeshTopology.Triangles) continue;
                using var indices = new NativeArray<int>(descriptor.indexCount, Allocator.Temp);
                data.GetIndices(indices, sub);
                for (var i = 0; i + 2 < indices.Length; i += 3)
                    if (RayTriangle(origin, direction, vertices[indices[i]], vertices[indices[i + 1]],
                            vertices[indices[i + 2]], out var t) && t < best) best = t;
            }

            worldHit = matrix.MultiplyPoint3x4(origin + direction * best);
            return best < float.MaxValue;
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
