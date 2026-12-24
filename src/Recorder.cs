using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using BepInEx;
using HarmonyLib;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace AmongPlus;

internal enum Ev : byte { End, Frame, Kill, Vent, MeetingStart, MeetingEnd, Vote, Chat, Task, Sabotage, SabotageBy }

[HarmonyPatch]
internal static class Recorder
{
    internal const string mgc = "AUDEMO";
    internal const int ver = 1;
    internal const float scl = 200f;
    private const float itv = 0.1f;

    internal static readonly string dir = Path.Combine(Paths.BepInExRootPath, "demos");

    private static BinaryWriter bw;
    private static string tmp;
    private static float st, nx;
    private static bool mt, skp;
    private static readonly Dictionary<byte, bool> vnt = new();

    private static float now => Time.realtimeSinceStartup - st;

    internal static void Tick()
    {
        var cl = AmongUsClient.Instance;
        var lv = cl && cl.GameState == InnerNetClient.GameStates.Started
                 && cl.NetworkMode != NetworkModes.FreePlay && ShipStatus.Instance;
        if (!lv) { Finish(); skp = false; return; }
        if (bw == null)
        {
            if (skp || !PlayerControl.LocalPlayer) return;
            if (!Allowed(cl)) { skp = true; return; }
            Begin();
        }

        bool mh = MeetingHud.Instance;
        if (mh != mt) { mt = mh; Head(mh ? Ev.MeetingStart : Ev.MeetingEnd); }
        if (now < nx) return;
        nx = now + itv;
        Frame();
    }

    private static bool Allowed(AmongUsClient cl)
    {
        if (!Settings.rec.Value) return false;
        if (cl.NetworkMode != NetworkModes.OnlineGame || Settings.off.Value) return true;
        return ServerManager.Instance.CurrentRegion.Name is not ("North America" or "Europe" or "Asia");
    }

    private static List<PlayerControl> Players() =>
        PlayerControl.AllPlayerControls.ToArray().Where(pc => pc && pc.Data).ToList();

    private static void Begin()
    {
        Directory.CreateDirectory(dir);
        // Stays .part until the match is over, so a live match can never be opened.
        tmp = Path.Combine(dir, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.part");
        bw = new BinaryWriter(new GZipStream(File.Create(tmp), CompressionLevel.Optimal));
        st = Time.realtimeSinceStartup;
        nx = 0;
        mt = false;
        vnt.Clear();

        var pls = Players();
        bw.Write(mgc);
        bw.Write(ver);
        bw.Write(GameOptionsManager.Instance.CurrentGameOptions.MapId);
        bw.Write((byte)pls.Count);
        foreach (var pc in pls)
        {
            var of = pc.Data.DefaultOutfit;
            bw.Write(pc.PlayerId);
            bw.Write(Settings.rnm.Value ? pc.Data.PlayerName ?? "" : $"Player {pc.PlayerId + 1}");
            bw.Write((byte)of.ColorId);
            bw.Write(of.HatId ?? "");
            bw.Write(of.SkinId ?? "");
            bw.Write(of.VisorId ?? "");
        }
        Plugin.lg.LogInfo("Demo recording started");
    }

    private static void Head(Ev ev) { bw.Write((byte)ev); bw.Write(now); }

    private static void Frame()
    {
        var pls = Players();
        foreach (var pc in pls)
        {
            vnt.TryGetValue(pc.PlayerId, out var was);
            if (was == pc.inVent) continue;
            vnt[pc.PlayerId] = pc.inVent;
            Head(Ev.Vent); bw.Write(pc.PlayerId); bw.Write(pc.inVent);
        }
        Head(Ev.Frame);
        bw.Write((byte)pls.Count);
        foreach (var pc in pls)
        {
            var pos = pc.transform.position;
            bw.Write(pc.PlayerId);
            bw.Write((short)Mathf.Clamp(pos.x * scl, short.MinValue, short.MaxValue));
            bw.Write((short)Mathf.Clamp(pos.y * scl, short.MinValue, short.MaxValue));
            bw.Write(pc.Data.IsDead);
        }
    }

    internal static void Finish()
    {
        if (bw == null) return;
        Head(Ev.End);
        bw.Dispose();
        bw = null;
        File.Move(tmp, Path.ChangeExtension(tmp, ".audemo"), true);
        Plugin.lg.LogInfo("Demo saved");
    }

    internal static void Abort()
    {
        skp = true;
        try { bw?.Dispose(); } catch (Exception ex) { Plugin.lg.LogWarning(ex.Message); }
        bw = null;
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer)), HarmonyPostfix]
    private static void Kill(PlayerControl __instance, PlayerControl __0, MurderResultFlags __1)
    {
        if (bw == null || !__0 || (__1 & MurderResultFlags.Succeeded) == 0) return;
        Head(Ev.Kill); bw.Write(__instance.PlayerId); bw.Write(__0.PlayerId);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CompleteTask)), HarmonyPostfix]
    private static void Task(PlayerControl __instance)
    {
        if (bw == null) return;
        Head(Ev.Task); bw.Write(__instance.PlayerId);
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat)), HarmonyPostfix]
    private static void ChatLine(PlayerControl __0, string __1)
    {
        if (bw == null || !__0 || !Settings.rch.Value) return;
        Head(Ev.Chat); bw.Write(__0.PlayerId); bw.Write(__1 ?? "");
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.VotingComplete)), HarmonyPostfix]
    private static void Votes(Il2CppStructArray<MeetingHud.VoterState> __0)
    {
        if (bw == null) return;
        foreach (var vs in __0) { Head(Ev.Vote); bw.Write((byte)vs.VoterId); bw.Write((byte)vs.VotedForId); }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.AddSystemTask)), HarmonyPostfix]
    private static void Sabotage(PlayerControl __instance, SystemTypes __0)
    {
        if (bw == null || !__instance.AmOwner) return;
        Head(Ev.Sabotage); bw.Write((byte)__0);
    }

    // Only the host is told who triggered a sabotage. There is one overload for the host's own and one for everyone else's.
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.UpdateSystem), typeof(SystemTypes), typeof(PlayerControl), typeof(byte)), HarmonyPrefix]
    private static void SabByte(SystemTypes __0, PlayerControl __1, byte __2) => By(__0, __1, __2);

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.UpdateSystem), typeof(SystemTypes), typeof(PlayerControl), typeof(MessageReader)), HarmonyPrefix]
    private static void SabRead(SystemTypes __0, PlayerControl __1, MessageReader __2)
    {
        if (bw == null || __0 != SystemTypes.Sabotage || __2 == null || __2.BytesRemaining < 1) return;
        // Peek only: the game still has to read this byte itself.
        var ps = __2.Position;
        var sy = __2.ReadByte();
        __2.Position = ps;
        By(__0, __1, sy);
    }

    private static void By(SystemTypes st, PlayerControl pc, byte sy)
    {
        if (bw == null || st != SystemTypes.Sabotage || !pc || !AmongUsClient.Instance.AmHost) return;
        Head(Ev.SabotageBy); bw.Write(pc.PlayerId); bw.Write(sy);
    }
}
