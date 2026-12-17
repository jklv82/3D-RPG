using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 플랫폼 전환과 빌드를 한 번에 하지 않게 막는다. Android로 맞춰진 상태에서 Windows 빌드를 바로 시작했더니,
    /// 빌드는 성공하고 오류도 없는데 조명을 받는 물체(바닥·캐릭터)가 화면에서 전부 사라졌다 (2026-12-18).
    /// 같은 코드를 전환이 끝난 뒤 다시 빌드하면 정상이었다.
    /// </summary>
    public static class BuildTargetGuard
    {
        /// <returns>이미 맞는 플랫폼이면 true. 아니면 전환만 하고 false (메뉴를 한 번 더 실행해야 한다).</returns>
        public static bool IsReady(NamedBuildTarget group, BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return true;

            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            if (switched) Debug.LogWarning($"[빌드] 플랫폼을 {target}(으)로 바꿨다. 전환이 끝나면 같은 메뉴를 한 번 더 실행한다.");
            else Debug.LogError($"[빌드] 플랫폼을 {target}(으)로 바꾸지 못했다.");
            return false;
        }
    }
}