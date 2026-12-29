using UnityEngine;
using UnityEngine.Rendering;

namespace JYG.Weapons
{
    /// <summary>가시 여러 개를 한꺼번에 그린다. 바닥에서 솟는 가시와 몸에 돋는 가시가 함께 쓴다.</summary>
    public static class SpikeDrawer
    {
        /// <summary>한 번에 그릴 수 있는 수.</summary>
        public const int MaxCount = 511;

        /// <param name="materials">메시의 부분마다 입히는 재질. GPU Instancing을 켜야 한다</param>
        public static void Draw(Mesh mesh, Material[] materials, Matrix4x4[] matrices, int count, int layer)
        {
            if (count == 0) return;

            for (int i = 0; i < materials.Length; i++)
                Graphics.RenderMeshInstanced(new RenderParams(materials[i])
                {
                    layer = layer,
                    shadowCastingMode = ShadowCastingMode.On,
                    receiveShadows = true
                }, mesh, i, matrices, count);
        }
    }
}
