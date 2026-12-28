using System;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JCJ.Editor
{
    /// <summary>
    /// 화면에 보이는 그대로의 메시. 스킨 메시는 지금 자세로 굽는다.
    /// Read/Write가 꺼진 모델도 읽는다. 그릴 메시가 없으면 비어 있다.
    /// </summary>
    internal readonly struct RendererSurface : IDisposable
    {
        internal readonly NativeArray<Vector3> Vertices;
        internal readonly NativeArray<int> Triangles;
        internal readonly Matrix4x4 ToWorld;

        internal RendererSurface(Renderer renderer)
        {
            ToWorld = renderer.transform.localToWorldMatrix;
            Mesh baked = null;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh)
            {
                mesh = baked = new Mesh();
                skinned.BakeMesh(baked, true);
            }
            else if (renderer.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;

            if (!mesh)
            {
                Vertices = new NativeArray<Vector3>(0, Allocator.Temp);
                Triangles = new NativeArray<int>(0, Allocator.Temp);
                return;
            }

            using (var data = MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                Vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
                data[0].GetVertices(Vertices);
                Triangles = ReadTriangles(data[0]);
            }
            if (baked) Object.DestroyImmediate(baked);
        }

        public void Dispose()
        {
            Vertices.Dispose();
            Triangles.Dispose();
        }

        private static NativeArray<int> ReadTriangles(Mesh.MeshData data)
        {
            var count = 0;
            for (var i = 0; i < data.subMeshCount; i++)
                if (data.GetSubMesh(i).topology == MeshTopology.Triangles) count += data.GetSubMesh(i).indexCount;

            var triangles = new NativeArray<int>(count, Allocator.Temp);
            var start = 0;
            for (var i = 0; i < data.subMeshCount; i++)
            {
                var part = data.GetSubMesh(i);
                if (part.topology != MeshTopology.Triangles) continue;
                data.GetIndices(triangles.GetSubArray(start, part.indexCount), i);
                start += part.indexCount;
            }
            return triangles;
        }
    }
}
