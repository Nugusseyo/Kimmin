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
            if (p == null || p.rules.Length != view.rows.Length) return;
            Undo.RegisterFullObjectHierarchyUndo(view.gameObject, "Preview weapon upgrades");
            view.ShowWeapon(p);
            for (int i = 0; i < view.rows.Length; i++)
                if (view.rows[i]) view.rows[i].Render(p.rules[i], 0, true);
            foreach (var part in view.GetComponentsInChildren<Component>(true))
                if (PrefabUtility.IsPartOfPrefabInstance(part))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
        }
    }
}
