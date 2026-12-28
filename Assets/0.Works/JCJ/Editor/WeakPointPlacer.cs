using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>모델 표면 찾기와 약점 생성. 인스펙터와 프로토타입 생성기가 함께 쓴다.</summary>
    internal static class WeakPointPlacer
    {
        internal const string RootName = "WeakPoints";
        internal const float DefaultRadius = 0.25f;

        internal static EnemyWeakPoint Create(Enemy enemy, Vector3 worldPosition, float radius = DefaultRadius)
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
            weakPoint.ApplyRadius();
            Undo.RegisterCreatedObjectUndo(item, "약점 추가");
            return weakPoint;
        }

        /// <summary>콜라이더 없이 보이는 메시와 직접 교차 검사한다. 스킨 메시도 현재 자세로 검사한다.</summary>
        internal static bool TryPickSurface(Enemy enemy, Ray ray, out Vector3 point)
        {
            var best = float.MaxValue;
            point = default;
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
                    }
                }
                if (baked) Object.DestroyImmediate(baked);
            }
            return best < float.MaxValue;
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
