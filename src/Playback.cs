using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Playback
{
    private static readonly Dictionary<byte, PoolablePlayer> pps = new();
    private static readonly Dictionary<byte, Walker> wks = new();
    private static readonly Dictionary<byte, bool> lft = new();
    private static Demo dm;
    private static float dl;
    internal static bool act;

    internal static float t;
    internal static int fl;
    internal static float spd;
    internal static bool psd, hdn;

    internal static void Start(string pth)
    {
        var d = Demo.Load(pth);
        var pop = Object.FindObjectOfType<FreeplayPopover>(true);
        if (!pop) throw new InvalidOperationException("Freeplay menu not found");
        dm = d;
        t = 0;
        spd = 1f;
        fl = -1;
        psd = false;
        dl = Time.realtimeSinceStartup + 60f;
        // Its parent menu is closed, and Unity won't run coroutines on inactive objects, so detach it first.
        pop.transform.SetParent(null, true);
        pop.content.SetActive(false);
        pop.background.SetActive(false);
        pop.gameObject.SetActive(true);
        pop.PlayMap((MapNames)d.map);
        Plugin.lg.LogInfo($"Demo loading: map {d.map}, {d.pls.Count} players, {d.len:0}s");
    }

    internal static void Stop()
    {
        dm = null;
        act = false;
        PlayBar.Remove();
        Meeting.Remove();
        Bodies.Remove();
        Alerts.Remove();
        foreach (var pp in pps.Values) if (pp) Object.Destroy(pp.gameObject);
        pps.Clear();
        wks.Clear();
        lft.Clear();
        if (!HudManager.InstanceExists) { hdn = false; return; }
        Hide(false);
        HudManager.Instance.PlayerCam.enabled = true;
        var lp = PlayerControl.LocalPlayer;
        if (lp) { lp.Visible = true; lp.moveable = true; }
    }

    // The whole interface is drawn by its own camera, so turning that off leaves only the match.
    private static void Hide(bool on)
    {
        hdn = on;
        var uc = HudManager.Instance.UICamera;
        if (uc) uc.enabled = !on;
        PlayBar.Show(!on);
        Alerts.Show(!on);
    }

    internal static void Exit()
    {
        Stop();
        AmongUsClient.Instance.ExitGame(DisconnectReasons.ExitGame);
    }

    private static bool Ready()
    {
        var cl = AmongUsClient.Instance;
        if (!cl || cl.NetworkMode != NetworkModes.FreePlay || !ShipStatus.Instance || !HudManager.InstanceExists) return false;
        var lp = PlayerControl.LocalPlayer;
        if (!lp || !lp.Data || !lp.Data.Role) return false;
        var bs = lp.cosmetics.currentBodySprite;
        return bs != null && bs.BodySprite && bs.BodySprite.sprite;
    }

    internal static void Tick()
    {
        if (dm == null) return;
        if (!Ready())
        {
            if (!act && Time.realtimeSinceStartup <= dl) return;
            if (!act) Plugin.lg.LogWarning("Demo map did not load in time");
            Stop();
            return;
        }
        if (!act)
        {
            Setup();
            PlayBar.Build(dm);
            Meeting.Build(dm);
            Bodies.Build(dm);
            Alerts.Build(dm);
            act = true;
            Plugin.lg.LogInfo("Demo playing");
        }

        var hud = HudManager.Instance;
        hud.SetHudActive(false);
        hud.ShadowQuad.gameObject.SetActive(false);
        foreach (var pc in PlayerControl.AllPlayerControls.ToArray()) { pc.Visible = false; pc.moveable = false; }

        if (Keys.Hit(Keys.pau)) psd = !psd;
        if (Keys.Hit(Keys.nxt)) Follow(1);
        if (Keys.Hit(Keys.prv)) Follow(-1);
        if (Keys.Hit(Keys.fst)) PlayBar.Step(1);
        if (Keys.Hit(Keys.slw)) PlayBar.Step(-1);
        if (Keys.Hit(Keys.hid)) Hide(!hdn);
        if (!psd) t = Mathf.Min(t + Time.unscaledDeltaTime * spd, dm.len);
        Pose();
        Bodies.Refresh(t);
        Alerts.Refresh(t);
        MoveCamera(hud.PlayerCam);
        PlayBar.Refresh(dm);
        Meeting.Refresh(dm, dm.frs[FrameAt(t)]);
    }

    // -1 is the free camera, so there is one more slot than there are players.
    internal static void Follow(int dir)
    {
        var n = dm.pls.Count + 1;
        fl = (fl + 1 + dir + n) % n - 1;
    }

    internal static bool Where(byte id, float tm, out Vector2 pos)
    {
        var ok = dm.frs[FrameAt(tm)].pls.TryGetValue(id, out var sa);
        pos = sa.pos;
        return ok;
    }

    internal static void Jump(Demo.Event e)
    {
        t = e.t;
        fl = -1;
        if (!Where(e.b, e.t, out var pos)) return;
        var tr = HudManager.Instance.PlayerCam.transform;
        tr.position = new Vector3(pos.x, pos.y, tr.position.z);
    }

    private static void Setup()
    {
        var lp = PlayerControl.LocalPlayer;
        var ht = lp.cosmetics.currentBodySprite.BodySprite.bounds.size.y;
        var ln = lp.cosmetics.nameText;
        HudManager.Instance.PlayerCam.enabled = false;
        foreach (var pl in dm.pls)
        {
            var pp = Bean.Make($"Demo_{pl.id}");
            pps[pl.id] = pp;
            Bean.Dress(pp, pl);
            // The intro prefab has its own size, so scale it to match a real in-game player.
            Bean.Resize(pp, ht);
            var bs = pp.cosmetics.currentBodySprite.BodySprite;

            pp.SetName(pl.nm);
            pp.ToggleName(true);
            var nt = pp.cosmetics.nameText;
            nt.fontSize = ln.fontSize;
            var ns = nt.transform.lossyScale.x;
            if (ns > 0.001f) nt.transform.localScale *= ln.transform.lossyScale.x / ns;
            nt.transform.position = new Vector3(0, bs.bounds.max.y + 0.2f, -0.5f);
            foreach (var tr in pp.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = lp.gameObject.layer;
            wks[pl.id] = new Walker(pp, lp);
        }
    }

    // Binary search for the last frame at or before tm.
    private static int FrameAt(float tm)
    {
        int lo = 0, hi = dm.frs.Count - 1;
        while (lo < hi)
        {
            var md = (lo + hi + 1) / 2;
            if (dm.frs[md].t <= tm) lo = md; else hi = md - 1;
        }
        return lo;
    }

    // Looks a few frames around i so network jitter doesn't make the run animation flicker.
    private static bool Moving(int i, byte id)
    {
        var fa = dm.frs[Math.Max(i - 1, 0)];
        var fb = dm.frs[Math.Min(i + 2, dm.frs.Count - 1)];
        if (!fa.pls.TryGetValue(id, out var sa) || !fb.pls.TryGetValue(id, out var sb)) return false;
        return Vector2.Distance(sa.pos, sb.pos) is > 0.08f and < 3f;
    }

    private static void Pose()
    {
        var i = FrameAt(t);
        var fa = dm.frs[i];
        var fb = dm.frs[Math.Min(i + 1, dm.frs.Count - 1)];
        var k = fb.t > fa.t ? Mathf.Clamp01((t - fa.t) / (fb.t - fa.t)) : 0f;
        var vnt = new HashSet<byte>();
        foreach (var e in dm.evs)
        {
            if (e.t > t) break;
            if (e.ev != Ev.Vent) continue;
            if (e.b != 0) vnt.Add(e.a); else vnt.Remove(e.a);
        }

        foreach (var (id, pp) in pps)
        {
            var vis = fa.pls.TryGetValue(id, out var sa) && !vnt.Contains(id);
            var wk = wks[id];
            if (pp.gameObject.activeSelf != vis) { pp.gameObject.SetActive(vis); wk.Reset(); }
            if (!vis) continue;
            var pos = sa.pos;
            lft.TryGetValue(id, out var lf);
            // Long jumps are teleports, so they are not smoothed.
            if (fb.pls.TryGetValue(id, out var sb) && Vector2.Distance(pos, sb.pos) < 1.5f)
            {
                if (Mathf.Abs(sb.pos.x - pos.x) > 0.01f) lft[id] = lf = sb.pos.x < pos.x;
                pos = Vector2.Lerp(pos, sb.pos, k);
            }
            pp.transform.position = new Vector3(pos.x, pos.y, pos.y / 1000f);
            wk.Step(sa.ded ? Pz.Ghost : Moving(i, id) ? Pz.Run : Pz.Idle, lf, psd ? 0f : Mathf.Min(spd, 4f));
            pp.SetNameColor(sa.ded ? new Color(1f, 0.35f, 0.35f, 0.7f) : Color.white);
        }
    }

    private static void MoveCamera(FollowerCamera cam)
    {
        var pos = cam.transform.position;
        if (fl >= 0 && pps.TryGetValue(dm.pls[fl].id, out var tg))
        {
            pos.x = tg.transform.position.x;
            pos.y = tg.transform.position.y;
        }
        else
        {
            var stp = 8f * Time.unscaledDeltaTime;
            if (Input.GetKey(KeyCode.W)) pos.y += stp;
            if (Input.GetKey(KeyCode.S)) pos.y -= stp;
            if (Input.GetKey(KeyCode.A)) pos.x -= stp;
            if (Input.GetKey(KeyCode.D)) pos.x += stp;
        }
        cam.transform.position = pos;
    }
}
