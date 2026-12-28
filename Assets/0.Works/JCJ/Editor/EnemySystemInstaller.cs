using System.Linq;
using JCJ.Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>스포너, 디렉터, 조준 UI, 효과, 소리가 연결된 프리팹을 열린 씬에 넣고 플레이어와 카메라에 잇는다.</summary>
    internal static class EnemySystemInstaller
    {
        internal const string PrefabPath = "Assets/0.Works/JCJ/Prefabs/EnemySystem.prefab";
        private const string MenuPath = "JCJ/현재 씬에 적 시스템 추가";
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
            ConnectPlayer(spawner);
            PrefabUtility.RecordPrefabInstancePropertyModifications(spawner);
            ConnectCamera();

            Undo.SetCurrentGroupName(UndoName);
            Selection.activeGameObject = spawner.gameObject;
            EditorSceneManager.MarkSceneDirty(system.scene);
        }

        private static void ConnectPlayer(EnemySpawner spawner)
        {
            // 적과 약점도 IDamageable이므로 제외한다.
            var targets = Object.FindObjectsByType<MonoBehaviour>()
                .Where(item => item is IDamageable && !item.GetComponentInParent<Enemy>()).ToArray();
            if (targets.Length == 1)
            {
                spawner.targetPoint = targets[0].transform;
            }
            else if (targets.Length == 0)
            {
                spawner.targetPoint = CreateTestPlayer();
                Debug.LogWarning("JCJ.IDamageable을 구현한 플레이어가 없어 임시 플레이어(TestPlayer)를 넣었습니다. " +
                    "실제 플레이어가 생기면 EnemySpawner의 Target Point를 바꾸고 지워 주세요.", spawner);
            }
            else
            {
                Debug.LogWarning("JCJ.IDamageable이 여러 개라 플레이어를 고르지 못했습니다. " +
                    "EnemySpawner의 Target Point에 플레이어를, Cover에 바리케이드를 넣어 주세요.", spawner);
            }
        }

        private static Transform CreateTestPlayer()
        {
            var player = new GameObject("TestPlayer", typeof(TestPlayer));
            var aimPoint = new GameObject("AimPoint").transform;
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
