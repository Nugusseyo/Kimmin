using System;
using UnityEngine;

namespace JCJ
{
    /// <summary>실행하는 동안 약점을 열고, 모두 부서지면 저지당하는 패턴의 기반.</summary>
    public abstract class WeakPointPattern : BossPattern
    {
        [Tooltip("이 패턴을 쓰는 동안 열리는 약점. 모두 부수면 패턴이 끊기고 보스가 기절한다")]
        [SerializeField] internal EnemyWeakPoint[] weakPoints = Array.Empty<EnemyWeakPoint>();

        protected void OpenWeakPoints()
        {
            foreach (var weakPoint in weakPoints)
                if (weakPoint) weakPoint.Open();
        }

        protected void CloseWeakPoints()
        {
            foreach (var weakPoint in weakPoints)
                if (weakPoint) weakPoint.SetExposed(false);
        }

        // 에디터에서 지운 약점이 목록에 빈 칸으로 남아도 패턴이 멈추지 않게 건너뛴다.
        protected bool AllBroken()
        {
            var broken = false;
            foreach (var weakPoint in weakPoints)
            {
                if (!weakPoint) continue;
                if (!weakPoint.IsBroken) return false;
                broken = true;
            }
            return broken;
        }
    }
}
