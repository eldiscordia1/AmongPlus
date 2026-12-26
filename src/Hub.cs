using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

// The mod's panel: tabs on the left, one page at a time in the window on the right.
internal static class Hub
{
    private const float ww = 5.7f;
    private const int per = 5;
    private static readonly string[] pgs = { "MATCHES", "OUTFITS", "LOOK", "CHAT", "RECORDING", "KEYBINDS" };
    private static readonly string[] mps = { "The Skeld", "MIRA HQ", "Polus", "dlekS ehT", "The Airship", "The Fungle" };
    private static readonly Dictionary<string, (string top, string sub)> inf = new();

    private static GameObject pnl, win;
    private static string cur = pgs[0], err;
    private static int pg;

    internal static bool open => pnl;

    internal static void Toggle()
    {
        if (open) Close();
        else if (Menu.vis) Open(cur);
    }

    internal static void Open(string nm)
    {
        Close();
        var sz = new Vector2(8.5f, 4.9f);
        pnl = Menu.Box("AmongPlus_Hub", Menu.At(0.5f, 0.5f, 2f), sz, Color.Lerp(Menu.drk, Menu.tl, 0.4f), Menu.gry, 100f);
        // An empty click handler stops clicks from reaching the menu behind the panel.
        Menu.Clickable(pnl, sz, () => { });
        var fm = Menu.Box("Window", Vector3.zero, new Vector2(6.1f, 4.5f), Color.Lerp(Menu.drk, Color.black, 0.5f), Menu.gry, 110f);
        fm.transform.SetParent(pnl.transform, false);
        fm.transform.localPosition = new Vector3(1f, 0f, -0.05f);
        Fill(nm);
    }

    internal static void Close()
    {
        Keys.wt = null;
        if (pnl) Object.Destroy(pnl);
        pnl = win = null;
    }

    internal static void Fill(string nm)
    {
        if (!pnl) return;
        if (cur != nm) pg = 0;
        cur = nm;
        if (win) Object.Destroy(win);
        win = new GameObject("Page");
        win.transform.SetParent(pnl.transform, false);
        win.transform.localPosition = new Vector3(0, 0, -0.1f);

        var y = 1.95f;
        foreach (var p in pgs) { Tab(p, y); y -= 0.55f; }
        Menu.Tile("CLOSE", win.transform, new Vector2(-3.15f, -1.95f), new Vector2(1.8f, 0.44f), Close);

        switch (nm)
        {
            case "MATCHES": Matches(); break;
            case "OUTFITS":
                var fit = new GameObject("Outfits");
                fit.transform.SetParent(win.transform, false);
                fit.transform.localPosition = new Vector3(1f, 0.33f, 0f);
                fit.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
                Outfits.Fill(Menu.mm, fit.transform);
                break;
            case "LOOK":
                Pick(0, "Theme", Theme.tnm, () => { Theme.NextTheme(); Menu.Retheme(); });
                Pick(1, "Accent color", Theme.anm, () => { Theme.NextAccent(); Menu.Retheme(); });
                Pick(2, "Menu style", Classic.snm, () => { Classic.Next(); Menu.Retheme(); });
                Switch(3, "HTML menu", Settings.htm, () => HtmlMenu.Refresh(Menu.mm));
                break;
            case "CHAT":
                Switch(0, "Dark chat", Settings.dc);
                Switch(1, "Timestamps", Settings.ts);
                Switch(2, "Message history", Settings.hs);
                break;
            case "RECORDING":
                Switch(0, "Record matches", Settings.rec);
                Switch(1, "Record on official servers", Settings.off);
                Switch(2, "Save chat in demos", Settings.rch);
                Switch(3, "Save player names in demos", Settings.rnm);
                break;
            case "KEYBINDS": Binds(); break;
        }
    }

    private static void Tab(string nm, float y)
    {
        var pos = new Vector2(-3.15f, y);
        var sz = new Vector2(1.8f, 0.46f);
        if (nm != cur) { Menu.Tile(nm, win.transform, pos, sz, () => Fill(nm)); return; }
        var go = Back(pos, sz, Theme.cta);
        Menu.Label(nm, go.transform, Vector2.zero, sz * 0.85f).color = Color.black;
    }

    private static GameObject Back(Vector2 pos, Vector2 sz, Color col)
    {
        var go = Menu.Box("Row", Vector3.zero, sz, Color.white, Color.white, 200f);
        go.transform.SetParent(win.transform, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, -0.1f);
        go.GetComponent<SpriteRenderer>().color = col;
        return go;
    }

    private static Color Cell() => Color.Lerp(Menu.drk, Menu.gry, 0.22f);

    private static TextMeshPro Left(string txt, Transform par, float x, float y, float w, float fs, Color col)
    {
        var tb = Menu.Label(txt, par, new Vector2(x + w / 2f, y), new Vector2(w, fs * 0.13f));
        tb.fontSizeMax = fs;
        tb.alignment = TextAlignmentOptions.Left;
        tb.color = col;
        return tb;
    }

    private static GameObject Line(int i, string txt)
    {
        var go = Back(new Vector2(1f, 1.85f - i * 0.58f), new Vector2(ww, 0.5f), Cell());
        Left(txt, go.transform, -ww / 2f + 0.2f, 0f, 3.4f, 2.4f, Color.white);
        return go;
    }

    private static void Pick(int i, string txt, string val, Action clk) =>
        Menu.Tile(val, Line(i, txt).transform, new Vector2(ww / 2f - 0.95f, 0f), new Vector2(1.6f, 0.38f), clk);

    private static void Switch(int i, string txt, ConfigEntry<bool> ce, Action aft = null)
    {
        var go = Line(i, txt);
        var tk = Menu.Box("Track", Vector3.zero, new Vector2(0.6f, 0.28f), Color.white, Color.white, 110f);
        tk.transform.SetParent(go.transform, false);
        tk.transform.localPosition = new Vector3(ww / 2f - 0.5f, 0f, -0.1f);
        var kb = new GameObject("Knob").AddComponent<SpriteRenderer>();
        kb.sprite = Classic.Disc(32, Color.white, Color.white);
        kb.transform.SetParent(tk.transform, false);
        kb.transform.localScale = Vector3.one * (0.2f / kb.sprite.bounds.size.x);
        var tr = tk.GetComponent<SpriteRenderer>();
        void Draw()
        {
            tr.color = ce.Value ? Theme.cta : Menu.gry;
            kb.transform.localPosition = new Vector3(ce.Value ? 0.15f : -0.15f, 0f, -0.05f);
        }
        Draw();
        Menu.Clickable(go, new Vector2(ww, 0.5f), () => { ce.Value = !ce.Value; Draw(); aft?.Invoke(); });
    }

    private static void Binds()
    {
        for (var i = 0; i < Keys.all.Count; i++)
        {
            var (nm, ce) = Keys.all[i];
            var go = Back(new Vector2(1f + (i < 6 ? -1.45f : 1.45f), 1.85f - i % 6 * 0.58f), new Vector2(2.8f, 0.5f), Cell());
            Left(nm, go.transform, -1.3f, 0f, 1.5f, 1.9f, Color.white);
            var on = Keys.wt == ce;
            var tb = Menu.Tile(on ? "PRESS..." : ce.Value == KeyCode.None ? "-" : ce.Value.ToString(), go.transform,
                new Vector2(0.82f, 0f), new Vector2(1f, 0.36f), () => { Keys.wt = on ? null : ce; Fill("KEYBINDS"); });
            if (on) tb.color = Color.white;
        }
        Left("Click a key to change it. Backspace clears it, Esc cancels.", win.transform, -1.85f, -1.85f, ww, 1.7f, Menu.mnt);
    }

    private static void Matches()
    {
        var fls = Directory.Exists(Recorder.dir)
            ? new DirectoryInfo(Recorder.dir).GetFiles("*.audemo").OrderByDescending(f => f.Name).ToArray()
            : Array.Empty<FileInfo>();
        var mx = Math.Max(0, (fls.Length - 1) / per);
        pg = Math.Clamp(pg, 0, mx);
        var i = 0;
        foreach (var fi in fls.Skip(pg * per).Take(per))
        {
            var (top, sub) = Info(fi);
            var go = Back(new Vector2(1f, 1.78f - i++ * 0.72f), new Vector2(ww, 0.64f), Cell());
            Left(top, go.transform, -ww / 2f + 0.2f, 0.13f, 3.9f, 2.3f, Color.white);
            Left(sub, go.transform, -ww / 2f + 0.2f, -0.15f, 3.9f, 1.6f, Menu.mnt);
            Menu.Tile("WATCH", go.transform, new Vector2(ww / 2f - 0.7f, 0f), new Vector2(1.1f, 0.42f), () => Play(fi.FullName));
        }
        if (fls.Length == 0) Menu.Label("No matches recorded yet", win.transform, new Vector2(1f, 0.3f), new Vector2(4f, 0.4f));
        if (err != null)
        {
            Left(err, win.transform, -1.85f, -1.6f, ww, 1.6f, new Color(1f, 0.4f, 0.4f));
            err = null;
        }
        if (Lobby.gid != 0)
            Menu.Tile("REJOIN LAST MATCH", win.transform, new Vector2(-0.75f, -1.95f), new Vector2(2.2f, 0.4f), () => { Close(); Lobby.Rejoin(); });
        if (mx == 0) return;
        Menu.Tile("<", win.transform, new Vector2(2.05f, -1.95f), new Vector2(0.45f, 0.4f), () => { pg--; Fill(cur); });
        Menu.Label($"{pg + 1} / {mx + 1}", win.transform, new Vector2(2.8f, -1.95f), new Vector2(0.9f, 0.3f));
        Menu.Tile(">", win.transform, new Vector2(3.55f, -1.95f), new Vector2(0.45f, 0.4f), () => { pg++; Fill(cur); });
    }

    // Reading a demo takes a moment, so each file is only summarised once.
    private static (string, string) Info(FileInfo fi)
    {
        if (inf.TryGetValue(fi.FullName, out var res)) return res;
        var dt = Path.GetFileNameWithoutExtension(fi.Name).Replace('_', ' ');
        if (DateTime.TryParseExact(dt, "yyyy-MM-dd HH-mm-ss", null, System.Globalization.DateTimeStyles.None, out var d)) dt = d.ToString("MMM d, HH:mm");
        try
        {
            var dm = Demo.Load(fi.FullName);
            var mp = dm.map < mps.Length ? mps[dm.map] : "Unknown map";
            res = ($"{mp}   {PlayBar.Clock(dm.len)}", $"{dt}   {dm.pls.Count} players, {dm.evs.Count(e => e.ev == Ev.Kill)} kills");
        }
        catch (Exception ex)
        {
            Plugin.lg.LogWarning($"Could not read {fi.Name}: {ex.Message}");
            res = ("Damaged demo", dt);
        }
        return inf[fi.FullName] = res;
    }

    private static void Play(string pth)
    {
        try { Playback.Start(pth); Close(); }
        catch (Exception ex)
        {
            Plugin.lg.LogError(ex);
            err = "This demo could not be opened.";
            Fill("MATCHES");
        }
    }
}
