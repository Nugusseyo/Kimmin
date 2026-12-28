using System.Collections.Generic;
using JYG.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JCJ.Integration.Tests
{
    /// <summary>팀원 프리팹이 바뀌어 연결이 끊기면 통합 씬에서 무엇을 다시 이어야 하는지 알려준다. 플레이하지 않는다.</summary>
    public sealed class SceneLinkTests
    {
        // 비워 두어도 되는 칸.
        private static readonly HashSet<string> Optional = new HashSet<string> { "birdPrefab" };

        private readonly List<string> broken = new List<string>();
        private Scene scene;

        [SetUp]
        public void OpenScene()
        {
            broken.Clear();
            scene = EditorSceneManager.OpenPreviewScene(GameSession.ScenePath);
        }

        [TearDown]
        public void CloseScene() => EditorSceneManager.ClosePreviewScene(scene);

        [Test]
        public void EveryLink_IsConnected()
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (PrefabUtility.IsPrefabAssetMissing(root)) broken.Add($"{root.name}: 프리팹 파일이 없다");
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                    foreach (var component in part.GetComponents<MonoBehaviour>())
                    {
                        if (!component) broken.Add($"{part.name}: 스크립트가 사라진 컴포넌트가 있다");
                        else if (component.GetType().Namespace == "JCJ.Integration") CheckFields(component);
                        else if (component is EnemySpawner) CheckFields(component, "targetPoint", "cover");
                    }
            }
            Assert.IsEmpty(broken, "Game 씬에서 다시 이어야 할 곳:\n" + string.Join("\n", broken));
        }

        // 예전 씬으로 덮어쓰면 통째로 사라지던 것들. 칸 검사만으로는 드러나지 않는다.
        [Test]
        public void PlayerModel_AndScreens_AreInScene()
        {
            Assert.IsNotNull(Find<CharacterWeaponIK>(), "Player 아래에 캐릭터 모델(Gunplay)이 없다");
            Assert.IsNotNull(Find<Kimmin.UI.GameOverScreen>(), "GameOverScreen이 없다");
            Assert.IsNotNull(Find<UnityEngine.Rendering.Volume>(), "PP가 없다");
            Assert.IsNotNull(Find<ScopeMarks>(), "GameLinks에 ScopeMarks가 없다");
        }

        private T Find<T>() where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<T>(true) is T found && found) return found;
            return null;
        }

        [Test]
        public void WeaponDatas_HavePrefabs()
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var weapons in root.GetComponentsInChildren<WeaponController>(true))
                {
                    var datas = new SerializedObject(weapons).FindProperty("weaponDatas");
                    for (var i = 0; i < datas.arraySize; i++)
                    {
                        var data = datas.GetArrayElementAtIndex(i).objectReferenceValue as WeaponDataSO;
                        Assert.IsNotNull(data, $"Player 무기 목록 {i}번이 비었다");
                        Assert.IsNotNull(data.WeaponPrefab, $"{data.name}의 Weapon Prefab이 비었다");
                    }
                }
            }
        }

        [Test]
        public void TeamInputs_StayOff_SoOneClickFiresOnce()
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var input in root.GetComponentsInChildren<WeaponInput>(true))
                    Assert.IsFalse(input.enabled, "Player의 WeaponInput을 끈다. 발사는 PlayerControls가 맡는다");
                foreach (var cheat in root.GetComponentsInChildren<SkillGaugeTestInput>(true))
                    Assert.IsFalse(cheat.enabled, "Player의 SkillGaugeTestInput을 끈다. K로 스킬이 채워진다");
            }
        }

        private void CheckFields(MonoBehaviour component, params string[] only)
        {
            var property = new SerializedObject(component).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue) continue;
                if (Optional.Contains(property.name)) continue;
                if (only.Length > 0 && System.Array.IndexOf(only, property.name) < 0) continue;
                broken.Add($"{component.name}의 {component.GetType().Name}: {property.propertyPath} 칸이 비었다");
            }
        }
    }
}
