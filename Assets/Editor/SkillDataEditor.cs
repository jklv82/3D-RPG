using System;
using System.Reflection;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using UnityEditor;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>
    /// SkillData 인스펙터. [SerializeReference] 효과 목록은 기본 인스펙터로 추가할 수 없어서,
    /// <see cref="IEffect"/> 구현 클래스를 자동으로 찾아 "효과 추가" 메뉴로 보여준다.
    /// 새 효과 클래스를 만들면 이 파일을 고치지 않아도 메뉴에 나타난다.
    /// </summary>
    [CustomEditor(typeof(SkillData))]
    public sealed class SkillDataEditor : UnityEditor.Editor
    {
        private const string EffectsField = "effects";
        private SerializedProperty effects;

        private void OnEnable()
        {
            effects = serializedObject.FindProperty(EffectsField);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, EffectsField);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("효과 (맞은 대상마다 위에서부터 적용)", EditorStyles.boldLabel);

            for (int i = 0; i < effects.arraySize; i++)
            {
                if (!DrawEffect(i)) break;
            }

            if (GUILayout.Button("효과 추가")) ShowAddMenu();

            serializedObject.ApplyModifiedProperties();
        }

        /// <returns>목록이 바뀌어서 이번 프레임 그리기를 멈춰야 하면 false</returns>
        private bool DrawEffect(int index)
        {
            SerializedProperty element = effects.GetArrayElementAtIndex(index);
            object value = element.managedReferenceValue;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string label = value == null ? "(비어 있음)" : LabelOf(value.GetType());
                    EditorGUILayout.LabelField($"{index + 1}. {label}", EditorStyles.boldLabel);

                    using (new EditorGUI.DisabledScope(index == 0))
                    {
                        if (GUILayout.Button("▲", GUILayout.Width(24)))
                        {
                            effects.MoveArrayElement(index, index - 1);
                            return false;
                        }
                    }
                    using (new EditorGUI.DisabledScope(index == effects.arraySize - 1))
                    {
                        if (GUILayout.Button("▼", GUILayout.Width(24)))
                        {
                            effects.MoveArrayElement(index, index + 1);
                            return false;
                        }
                    }
                    if (GUILayout.Button("X", GUILayout.Width(24)))
                    {
                        effects.DeleteArrayElementAtIndex(index);
                        return false;
                    }
                }

                DrawChildren(element);
            }

            return true;
        }

        private static void DrawChildren(SerializedProperty element)
        {
            SerializedProperty iterator = element.Copy();
            SerializedProperty end = element.GetEndProperty();
            bool enterChildren = true;

            EditorGUI.indentLevel++;
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
            {
                EditorGUILayout.PropertyField(iterator, true);
                enterChildren = false;
            }
            EditorGUI.indentLevel--;
        }

        private void ShowAddMenu()
        {
            var menu = new GenericMenu();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<IEffect>())
            {
                if (type.IsAbstract || type.IsGenericType || type.GetConstructor(Type.EmptyTypes) == null) continue;

                Type captured = type;
                menu.AddItem(new GUIContent(LabelOf(type)), false, () => AddEffect(captured));
            }
            menu.ShowAsContext();
        }

        private void AddEffect(Type type)
        {
            serializedObject.Update();
            int index = effects.arraySize;
            effects.arraySize++;
            // 배열 크기를 늘리면 마지막 원소의 참조가 복사되므로, 반드시 새 인스턴스로 덮어쓴다.
            effects.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(type);
            serializedObject.ApplyModifiedProperties();
        }

        private static string LabelOf(Type type)
        {
            var attribute = type.GetCustomAttribute<EffectLabelAttribute>();
            return attribute != null ? attribute.Label : ObjectNames.NicifyVariableName(type.Name);
        }
    }
}
