using UnityEditor;
using UnityEngine;

namespace JJM.Shop
{
    [CustomEditor(typeof(ShopView))]
    public sealed class ShopViewEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            if (!DrawDefaultInspector()) return;
            var view = (ShopView)target;
            if (Application.isPlaying)
            {
                view.SetWeapon(view.Weapon);
                return;
            }
            if (!view.TryGetComponent<ShopInstaller>(out var installer)) return;
            var p = installer.Profile(view.Weapon);
            if (p == null || p.rules.Length != view.rows.Length || !view.notice) return;
            Undo.RegisterFullObjectHierarchyUndo(view.gameObject, "Preview weapon upgrades");
            if (view.weaponName) view.weaponName.text = p.displayName;
            view.notice.text = p.displayName + " 강화 항목을 선택하세요.";
            for (int i = 0; i < view.rows.Length; i++)
                if (view.rows[i]) view.rows[i].Render(p.rules[i], 0, true);
            foreach (var t in view.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                if (PrefabUtility.IsPartOfPrefabInstance(t))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
    }
}
