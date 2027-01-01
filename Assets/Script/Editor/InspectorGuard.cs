using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// 씬의 Volume 을 골라 둔 채 플레이하다가 씬이 바뀌면 콘솔에 뜨던 오류를 막는다.
/// ("MissingReferenceException: The object of type 'UnityEngine.Rendering.Volume' has been destroyed ...", VolumeEditor.cs)
/// 인스펙터에는 사라진 Volume 의 칸이 한 프레임 더 남아 있는데, URP 의 그 칸은 Volume 이 아직 있는지 확인하지 않고 읽는다.
/// 그래서 씬이 사라지는 그 자리에서 주인을 잃은 칸을 감추고 인스펙터를 다시 만들게 한다. 에디터에서만 쓰이고 게임에는 영향이 없다.
/// </summary>
[InitializeOnLoad]
public static class InspectorGuard
{
    static InspectorGuard()
    {
        SceneManager.sceneUnloaded += scene => DropOrphans();
    }

    private static void DropOrphans()
    {
        bool orphan = false;
        Editor[] editors = Resources.FindObjectsOfTypeAll<Editor>();
        for (int i = 0; i < editors.Length && !orphan; i++)
        {
            Object target = editors[i].target;
            orphan = !ReferenceEquals(target, null) && target == null;
        }
        if (!orphan) return;

        ActiveEditorTracker.sharedTracker.ForceRebuild();
    }
}
