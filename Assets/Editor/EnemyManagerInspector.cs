using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Reflection;

namespace CatchAndDecorate.EditorTools
{
    [CustomEditor(typeof(EnemyManager))]
    public sealed class EnemyManagerInspector : Editor
    {
        static readonly string[] Paths = { EnemyManager.GermA, EnemyManager.GermB, EnemyManager.GermC, EnemyManager.Spinner };
        static readonly string[] Tabs = { "1 緑 A", "2 紫 B", "3 水色 C", "4 ゴリラ" };
        static readonly string[] Names = {
            "緑のばい菌Ａ（標準型）", "紫のばい菌Ｂ（パワー型）",
            "水色のばい菌Ｃ（スピード型）", "小型ゴリラ（ラリアット）"
        };
        static readonly Dictionary<FieldInfo, GUIContent> Labels = new();
        int index;
        bool movement = true, coating = true;
        GameObject prefab;
        SerializedObject action, cream;
        GorillaPlaytest arena;

        void OnEnable() => Undo.undoRedoPerformed += Sync;
        void OnDisable()
        {
            Undo.undoRedoPerformed -= Sync;
            Release();
        }

        void Release()
        {
            action?.Dispose();
            cream?.Dispose();
            action = cream = null;
            prefab = null;
        }

        void Bind()
        {
            Release();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Paths[index]);
            if (!prefab) return;
            Component controller = prefab.GetComponent<ForkGermController>();
            if (!controller) controller = prefab.GetComponent<SporeSpinnerController>();
            if (controller) action = new SerializedObject(controller);
            if (prefab.TryGetComponent(out CreamTarget targetCream)) cream = new SerializedObject(targetCream);
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("同じ種類の敵すべてに反映されます。再生中の変更も停止後に残ります。", MessageType.Info);
            int next = GUILayout.Toolbar(index, Tabs);
            if (next != index || !prefab || action?.targetObject == null || cream?.targetObject == null)
            {
                index = next;
                Bind();
            }
            if (action == null || cream == null)
            {
                EditorGUILayout.HelpBox("敵のプレハブまたは設定が見つかりません。", MessageType.Error);
                return;
            }
            EditorGUILayout.LabelField("調整中　" + Names[index], EditorStyles.boldLabel);
            movement = EditorGUILayout.BeginFoldoutHeaderGroup(movement, "行動・攻撃");
            bool changed = movement && DrawValues(action);
            EditorGUILayout.EndFoldoutHeaderGroup();
            coating = EditorGUILayout.BeginFoldoutHeaderGroup(coating, "クリーム・ケーキ・回復");
            changed |= coating && DrawValues(cream);
            EditorGUILayout.EndFoldoutHeaderGroup();
            if (changed) Sync();
            if (GUILayout.Button("この敵の設定を保存"))
                PrefabUtility.SavePrefabAsset(prefab);
        }

        static bool DrawValues(SerializedObject source)
        {
            source.Update();
            var field = source.GetIterator();
            bool enter = true;
            var type = source.targetObject.GetType();
            float width = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(EditorGUIUtility.currentViewWidth - 126, 120, 215);
            try
            {
                while (field.NextVisible(enter))
                {
                    enter = false;
                    if (!IsNumber(field)) continue;
                    var info = type.GetField(field.name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (info == null) { EditorGUILayout.PropertyField(field); continue; }
                    if (!Labels.TryGetValue(info, out var label))
                    {
                        var title = info.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? field.displayName;
                        var hint = info.GetCustomAttribute<TooltipAttribute>()?.tooltip;
                        label = new GUIContent(title, string.IsNullOrEmpty(hint) ? title : title + "\n" + hint);
                        Labels.Add(info, label);
                    }
                    EditorGUILayout.PropertyField(field, label);
                }
            }
            finally { EditorGUIUtility.labelWidth = width; }
            return source.ApplyModifiedProperties();
        }

        static bool IsNumber(SerializedProperty field) =>
            field.propertyType == SerializedPropertyType.Float || field.propertyType == SerializedPropertyType.Integer;

        void Sync()
        {
            Repaint();
            if (!Application.isPlaying || !prefab) return;
            if (!arena) arena = FindAnyObjectByType<GorillaPlaytest>();
            if (!arena) return;
            var live = arena.CurrentEnemy(Paths[index]);
            if (!live) return;
            CopyValues(action, live);
            CopyValues(cream, live);
        }

        static void CopyValues(SerializedObject source, GameObject live)
        {
            source.Update();
            using var dest = new SerializedObject(live.GetComponent(source.targetObject.GetType()));
            var field = source.GetIterator();
            bool enter = true;
            while (field.NextVisible(enter))
            {
                enter = false;
                if (IsNumber(field)) dest.CopyFromSerializedProperty(field);
            }
            dest.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
