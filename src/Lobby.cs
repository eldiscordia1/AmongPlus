using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace AmongPlus;

[HarmonyPatch]
internal static class Lobby
{
    internal static int gid;

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined)), HarmonyPostfix]
    private static void Joined(AmongUsClient __instance)
    {
        if (__instance.NetworkMode == NetworkModes.OnlineGame) gid = __instance.GameId;
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update)), HarmonyPostfix]
    private static void CopyKey()
    {
        var cl = AmongUsClient.Instance;
        if (cl.NetworkMode != NetworkModes.OnlineGame || !Input.GetKeyDown(Settings.ck.Value)) return;
        GUIUtility.systemCopyBuffer = GameCode.IntToGameName(cl.GameId);
        HudManager.Instance.Notifier.AddDisconnectMessage("Lobby code copied");
    }

    internal static void Rejoin()
    {
        if (gid == 0) return;
        var cl = AmongUsClient.Instance;
        cl.StartCoroutine(cl.CoJoinOnlineGameFromCode(gid, false));
    }
}
