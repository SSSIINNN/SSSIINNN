using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Monster))]
[CanEditMultipleObjects]
internal sealed class MonsterInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            GUIContent label = property.propertyPath switch
            {
                "attackDamage" => new GUIContent("공격력"),
                "damagePerSecond" => new GUIContent("도트 공격력", "초당 적용되는 피해량"),
                "attackSpeed" => new GUIContent("공격 속도", "일반 공격의 초당 횟수 또는 자폭 카운트다운 배율"),
                "attackRange" => new GUIContent("공격 범위", "일반 공격과 도트 피해의 반경"),
                "moveSpeed" => new GUIContent("이동 속도"),
                "maxHealth" => new GUIContent("체력"),
                "selfDestruct" => new GUIContent("자폭 사용"),
                "playerDetectionRange" => new GUIContent("플레이어 감지 범위", "자폭 카운트다운을 시작하는 반경"),
                "explosionDelay" => new GUIContent("폭발 대기 시간 (초)", "공격 속도 1 기준. 실제 대기 시간은 이 값을 공격 속도로 나눈 값"),
                "explosionRange" => new GUIContent("폭발 범위", "폭발 순간 피해를 받는 노란색 반경"),
                _ => null
            };

            using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
                EditorGUILayout.PropertyField(property, label, true);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
