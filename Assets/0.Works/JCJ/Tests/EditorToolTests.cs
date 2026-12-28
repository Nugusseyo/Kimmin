using JCJ.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>인스펙터에서 약점을 배치하는 도구.</summary>
    public sealed class EditorToolTests : EnemyTestBase
    {
        [Test]
        public void Placer_FindsSurface_AndUndoRemovesWeakPoint()
        {
            var enemy = CreateEnemy();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(enemy.transform, false);
            cube.transform.localScale = new Vector3(2f, 2f, 2f);

            var ray = new Ray(new Vector3(0.3f, 0.2f, 5f), Vector3.back);
            Assert.IsTrue(WeakPointPlacer.TryPickSurface(enemy, ray, out var point, out _));
            Assert.AreEqual(1f, point.z, 0.001f);
            Assert.IsFalse(WeakPointPlacer.TryPickSurface(enemy, new Ray(Vector3.one * 9f, Vector3.up), out _, out _));

            Undo.IncrementCurrentGroup();
            WeakPointPlacer.Create(enemy, point);
            Assert.AreEqual(1, enemy.GetComponentsInChildren<EnemyWeakPoint>().Length);
            Undo.PerformUndo();
            Assert.AreEqual(0, enemy.GetComponentsInChildren<EnemyWeakPoint>().Length);
        }

        [Test]
        public void Placer_DeleteAlsoRemovesFromChargeList()
        {
            var enemy = CreateEnemy();
            var charge = enemy.gameObject.AddComponent<ChargePattern>();
            var first = WeakPointPlacer.Create(enemy, Vector3.up);
            var second = WeakPointPlacer.Create(enemy, Vector3.up * 2f);
            charge.weakPoints = new[] { first, second };

            WeakPointPlacer.Delete(enemy, first);
            CollectionAssert.AreEqual(new[] { second }, charge.weakPoints);
        }

        [Test]
        public void Placer_WarnsOnlyWhenBodyHidesWeakPoint()
        {
            var enemy = CreateEnemy();
            var weakPoint = WeakPointPlacer.Create(enemy, new Vector3(0f, 1f, 0.3f));
            Assert.IsFalse(WeakPointPlacer.IsBuried(enemy, weakPoint));
            weakPoint.transform.position = new Vector3(0f, 1f, -0.3f);
            Assert.IsTrue(WeakPointPlacer.IsBuried(enemy, weakPoint), "몸통 뒤에 있으면 앞에서 쏴도 맞지 않는다");
        }
    }
}
