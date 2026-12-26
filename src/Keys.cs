using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Keys
{
    internal static readonly List<(string nm, ConfigEntry<KeyCode> ce)> all = new();
    internal static ConfigEntry<KeyCode> mnu, cpy, rej, dis, cht, mut, pau, nxt, prv, fst, slw, hid;
    internal static ConfigEntry<KeyCode> wt;

    private static float dt, vol = 1f;
    private static int fr;

    internal static void Bind(ConfigFile cf)
    {
        ConfigEntry<KeyCode> Add(string nm, string id, KeyCode kc, string ds)
        {
            var ce = cf.Bind("Keybinds", id, kc, ds);
            all.Add((nm, ce));
            return ce;
        }
        mnu = Add("Open AmongPlus", "OpenMenu", KeyCode.F1, "Opens or closes the AmongPlus panel in the main menu");
        cpy = Add("Copy Lobby Code", "CopyCode", KeyCode.F6, "Copies the lobby code");
        rej = Add("Rejoin Last Match", "Rejoin", KeyCode.F7, "Rejoins the last online lobby from the main menu");
        dis = Add("Quick Disconnect", "Disconnect", KeyCode.F8, "Press twice to leave the current game");
        cht = Add("Open Chat", "Chat", KeyCode.None, "Opens or closes the chat when it is available");
        mut = Add("Mute Game", "Mute", KeyCode.F10, "Mutes or unmutes all game sound");
        pau = Add("Demo: Pause", "DemoPause", KeyCode.Space, "Pauses the demo");
        nxt = Add("Demo: Next Player", "DemoNext", KeyCode.RightArrow, "Follows the next player");
        prv = Add("Demo: Prev Player", "DemoPrevious", KeyCode.LeftArrow, "Follows the previous player");
        fst = Add("Demo: Faster", "DemoFaster", KeyCode.UpArrow, "Speeds the demo up");
        slw = Add("Demo: Slower", "DemoSlower", KeyCode.DownArrow, "Slows the demo down");
        hid = Add("Demo: Hide UI", "DemoHide", KeyCode.H, "Hides everything but the match, for recording clips");
    }

    private static bool Typing() =>
        Classic.typ || Object.FindObjectsOfType<TextBoxTMP>().Any(tb => tb.hasFocus);

    // The frame check stops a key that was just assigned from also triggering its action.
    internal static bool Hit(ConfigEntry<KeyCode> ce) =>
        wt == null && Time.frameCount != fr && ce.Value != KeyCode.None && Input.GetKeyDown(ce.Value) && !Typing();

    internal static void Tick()
    {
        if (wt != null) { Listen(); return; }
        if (Hit(mut))
        {
            var on = AudioListener.volume > 0f;
            if (on) vol = AudioListener.volume;
            AudioListener.volume = on ? 0f : vol;
        }
        if (Hit(mnu)) Hub.Toggle();
        if (Hit(rej) && Menu.vis && Lobby.gid != 0) { Hub.Close(); Lobby.Rejoin(); }
        if (Playback.act)
        {
            if (Hit(dis)) Playback.Exit();
            return;
        }

        if (Hit(cht) && HudManager.InstanceExists)
        {
            var cc = HudManager.Instance.Chat;
            if (cc && cc.gameObject.activeInHierarchy && cc.chatButton.gameObject.activeInHierarchy) cc.Toggle();
        }
        if (Hit(dis)) Leave();
    }

    private static void Leave()
    {
        var cl = AmongUsClient.Instance;
        if (!cl || cl.GameState is not (InnerNetClient.GameStates.Joined or InnerNetClient.GameStates.Started)) return;
        var now = Time.realtimeSinceStartup;
        if (now > dt)
        {
            dt = now + 2f;
            if (HudManager.InstanceExists) HudManager.Instance.Notifier.AddDisconnectMessage($"Press {dis.Value} again to leave");
            return;
        }
        dt = 0f;
        cl.ExitGame(DisconnectReasons.ExitGame);
    }

    private static void Listen()
    {
        if (!Hub.open) { wt = null; return; }
        if (!Input.anyKeyDown) return;
        foreach (var kc in Enum.GetValues<KeyCode>())
        {
            if (kc == KeyCode.None || kc >= KeyCode.Mouse0 || !Input.GetKeyDown(kc)) continue;
            if (kc is KeyCode.Backspace or KeyCode.Delete) wt.Value = KeyCode.None;
            else if (kc != KeyCode.Escape)
            {
                foreach (var (_, ce) in all) if (ce != wt && ce.Value == kc) ce.Value = KeyCode.None;
                wt.Value = kc;
            }
            wt = null;
            fr = Time.frameCount;
            Hub.Fill("KEYBINDS");
            return;
        }
    }
}
