using GuardBridge.Runtime;
using UnityEditor;
using UnityEngine;

public static class GuardBridgeDebugMenu
{
    [MenuItem("GuardBridge/Debug/Start Challenge")]
    public static void StartChallenge()
    {
        FindPresenter().StartChallenge();
    }

    [MenuItem("GuardBridge/Debug/Opening 10 Percent")]
    public static void OpeningFar()
    {
        FindPresenter().DebugAdvanceOpening(0.10d);
    }

    [MenuItem("GuardBridge/Debug/Opening 60 Percent")]
    public static void OpeningMiddle()
    {
        FindPresenter().DebugAdvanceOpening(0.60d);
    }

    [MenuItem("GuardBridge/Debug/Opening 95 Percent")]
    public static void OpeningNear()
    {
        FindPresenter().DebugAdvanceOpening(0.95d);
    }

    [MenuItem("GuardBridge/Debug/Enter Combat")]
    public static void EnterCombat()
    {
        FindPresenter().DebugEnterCombat();
    }

    [MenuItem("GuardBridge/Debug/Show Boss")]
    public static void ShowBoss()
    {
        FindPresenter().DebugShowBoss();
    }

    [MenuItem("GuardBridge/Debug/Combat Two Waves")]
    public static void CombatTwoWaves()
    {
        FindPresenter().DebugShowTwoWaves();
    }

    [MenuItem("GuardBridge/Debug/Combat Interleaved Buff")]
    public static void CombatInterleavedBuff()
    {
        FindPresenter().DebugShowInterleavedBuff();
    }

    private static ShanhaijingGamePresenter FindPresenter()
    {
        if (!EditorApplication.isPlaying)
        {
            throw new System.InvalidOperationException(
                "GuardBridge debug commands require Play mode.");
        }

        var presenter = Object.FindObjectOfType<ShanhaijingGamePresenter>();
        if (presenter == null)
        {
            throw new System.InvalidOperationException(
                "ShanhaijingGamePresenter was not found.");
        }

        return presenter;
    }
}
