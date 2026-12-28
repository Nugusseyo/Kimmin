using System.Linq;
using JCJ.Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>스포너, 디렉터, 조준 UI, 효과, 소리가 연결된 프리팹을 열린 씬에 넣고 플레이어의 자리와 카메라에 맞춘다.</summary>
    internal static class EnemySystemInstaller
    {
        internal const string PrefabPath = "Assets/0.Works/JCJ/Prefabs/EnemySystem.prefab";
        private const string MenuPath = "JCJ/현재 씬에 적 시스템 추가";
        private const string AimPointName = "AimPoint";
        private const string UndoName = "적 시스템 추가";

        [MenuItem(MenuPath, true)]
        private static bool CanInstall() => !Application.isPlaying;

        [MenuItem(MenuPath)]
        internal static void Install()
        {
            var existing = Object.FindAnyObjectByType<EnemySpawner>(FindObjectsInactive.Include);
            if (existing)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.LogWarning("이 씬에는 이미 EnemySpawner가 있습니다.", existing);
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var system = (GameObject)PrefabUtility.InstantiatePrefab(prefab, EditorSceneManager.GetActiveScene());
            Undo.RegisterCreatedObjectUndo(system, UndoName);

            var spawner = system.GetComponentInChildren<EnemySpawner>();
            // 적과 약점도 IDamageable이므로 제외한다.
            ConnectPlayer(system.transform, spawner, Object.FindObjectsByType<MonoBehaviour>()
                .Where(item => item is IDamageable && !item.GetComponentInParent<Enemy>())
                .Select(item => item.transform).Distinct().ToArray());
            PrefabUtility.RecordPrefabInstancePropertyModifications(spawner);
            ConnectCamera();

            Undo.SetCurrentGroupName(UndoName);
            Selection.activeGameObject = spawner.gameObject;
            EditorSceneManager.MarkSceneDirty(system.scene);
        }

        /// <param name="targets">씬에서 피해를 받을 수 있는 것들. 적은 빼고 넘긴다</param>
        internal static void ConnectPlayer(Transform system, EnemySpawner spawner, Transform[] targets)
        {
            // 바리케이드처럼 맞을 수 있는 다른 것이 있어도, 조준점이 있는 쪽이 플레이어다.
            var players = targets.Where(item => item.Find(AimPointName)).ToArray();
            if (players.Length == 0) players = targets;

            if (players.Length == 0)
            {
                spawner.targetPoint = CreateTestPlayer();
                Debug.LogWarning("JCJ.IDamageable을 구현한 플레이어가 없어 임시 플레이어(TestPlayer)를 넣었습니다. " +
                    "실제 플레이어가 생기면 EnemySpawner의 Target Point를 바꾸고 지워 주세요.", spawner);
                return;
            }
            if (players.Length > 1)
            {
                Debug.LogWarning("JCJ.IDamageable이 여러 개라 플레이어를 고르지 못했습니다. " +
                    "EnemySpawner의 Target Point에 플레이어를, Cover에 바리케이드를 넣어 주세요.", spawner);
                return;
            }

            var player = players[0];
            system.SetPositionAndRotation(player.position, Quaternion.Euler(0f, player.eulerAngles.y, 0f));
            Debug.Log($"'{player.name}'을 플레이어로 연결했습니다. 다른 오브젝트라면 EnemySpawner의 Target Point를 바꿔 주세요. " +
                "적은 EnemySystem의 파란 축(+Z)에서 오고, 바리케이드는 Cover에 넣습니다.", spawner);
            spawner.targetPoint = player.Find(AimPointName);
            if (spawner.targetPoint) return;
            spawner.targetPoint = player;
            Debug.LogWarning($"'{player.name}'에 {AimPointName} 자식이 없어 발밑을 노립니다. " +
                "가슴 높이에 빈 자식을 만들어 EnemySpawner의 Target Point에 넣어 주세요.", spawner);
        }

        private static Transform CreateTestPlayer()
        {
            var player = new GameObject("TestPlayer", typeof(TestPlayer));
            var aimPoint = new GameObject(AimPointName).transform;
            aimPoint.SetParent(player.transform);
            aimPoint.localPosition = new Vector3(0f, 1.2f, 0f);
            Undo.RegisterCreatedObjectUndo(player, UndoName);
            return aimPoint;
        }

        private static void ConnectCamera()
        {
            var camera = Camera.main;
            if (!camera)
                Debug.LogWarning("MainCamera 태그가 붙은 카메라가 없습니다. 조준 UI와 화면 흔들림에 필요합니다.");
            else if (!camera.GetComponent<CameraShake>())
                Undo.AddComponent<CameraShake>(camera.gameObject);
        }
    }
}
