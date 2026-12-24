using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Meeting
{
    private const float ph = 4.6f, top = 1.72f, btm = -2.15f, fs = 1.5f;
    private static readonly Color cel = new(0.20f, 0.22f, 0.25f), red = new(1f, 0.4f, 0.4f);

    private sealed class Mtg { internal float st, en; internal List<Demo.Event> cht, vts; }

    private sealed class Row
    {
        internal GameObject go;
        internal SpriteRenderer bg;
        internal PoolablePlayer pp;
        internal TextMeshPro nt, tt;
        internal int id = -1;
    }

    private static readonly List<Mtg> mts = new();
    private static readonly List<Row> rws = new();
    private static readonly List<GameObject> dts = new();
    private static readonly Dictionary<byte, (Vector2 pos, TextMeshPro nt)> cls = new();
    private static GameObject rt;
    private static TextMeshPro ttl, emp;
    private static Vector2 skp;
    private static float hw, cw;
    private static int cur, scr, lc, ls;
    private static bool vsh;

    internal static void Build(Demo dm)
    {
        Remove();
        foreach (var e in dm.evs)
        {
            if (e.ev == Ev.MeetingStart) mts.Add(new Mtg { st = e.t, en = dm.len + 1f });
            else if (e.ev == Ev.MeetingEnd && mts.Count > 0) mts[^1].en = e.t;
        }
        foreach (var m in mts)
        {
            m.cht = dm.evs.Where(e => e.ev == Ev.Chat && e.t >= m.st && e.t < m.en).ToList();
            m.vts = dm.evs.Where(e => e.ev == Ev.Vote && e.t >= m.st && e.t < m.en).ToList();
        }
        if (mts.Count == 0) return;

        var cam = Camera.main;
        var w = Mathf.Min(9.6f, cam.orthographicSize * cam.aspect * 2f - 0.6f);
        hw = w / 2f;
        cw = hw - 0.35f;
        rt = Menu.Box("AmongPlus_Meeting", Vector3.zero, new Vector2(w, ph), Menu.drk, Menu.gry, 100f);
        rt.transform.SetParent(HudManager.Instance.transform, false);
        Menu.Clickable(rt, new Vector2(w, ph), () => { });
        ttl = Menu.Label("", rt.transform, new Vector2(-hw / 2f, 1.98f), new Vector2(cw, 0.34f));
        Menu.Label("CHAT", rt.transform, new Vector2(hw / 2f, 1.98f), new Vector2(cw, 0.34f));
        emp = Menu.Label("NO CHAT RECORDED", rt.transform, new Vector2(hw / 2f, 0f), new Vector2(cw, 0.34f));

        var n = 0;
        var gw = cw / 2f;
        Vector2 Cell(string txt, out TextMeshPro nt)
        {
            var pos = new Vector2(-hw + 0.2f + gw * (n % 2 + 0.5f), top - 0.25f - n / 2 * 0.485f);
            var go = Menu.Box("Cell", Vector3.zero, new Vector2(gw - 0.08f, 0.44f), cel, cel, 200f);
            go.transform.SetParent(rt.transform, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, -0.1f);
            nt = Text(txt, go.transform, new Vector2(0.2f, 0.07f), new Vector2(gw - 0.62f, 0.2f), 1.5f, false);
            n++;
            return pos;
        }
        foreach (var pl in dm.pls)
        {
            var pos = Cell(pl.nm, out var nt);
            cls[pl.id] = (pos, nt);
            Bean.Dress(Bean.Icon(rt.transform, new Vector2(pos.x - gw / 2f + 0.25f, pos.y - 0.02f), 0.3f), pl);
        }
        skp = Cell("SKIPPED", out _);

        for (var i = 0; i < 14; i++)
        {
            var bc = Settings.dc.Value ? cel : Color.white;
            var rw = new Row { go = Menu.Box("Row", Vector3.zero, new Vector2(cw, 0.4f), Color.white, Color.white, 200f) };
            rw.go.transform.SetParent(rt.transform, false);
            rw.bg = rw.go.GetComponent<SpriteRenderer>();
            rw.bg.color = bc;
            rw.pp = Bean.Icon(rw.go.transform, new Vector2(-cw / 2f + 0.25f, 0f), 0.28f);
            rw.nt = Text("", rw.go.transform, Vector2.zero, new Vector2(cw - 0.65f, 0.2f), 1.3f, false);
            rw.tt = Text("", rw.go.transform, Vector2.zero, new Vector2(cw - 0.65f, 0.2f), fs, true);
            rw.tt.color = Settings.dc.Value ? Color.white : Color.black;
            rws.Add(rw);
        }
        foreach (var tr in rt.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = LayerMask.NameToLayer("UI");
        Hide();
    }

    private static TextMeshPro Text(string txt, Transform par, Vector2 pos, Vector2 sz, float fz, bool wrp)
    {
        var tb = Menu.Label(txt, par, pos, sz);
        tb.enableAutoSizing = !wrp;
        tb.fontSizeMax = fz;
        tb.fontSize = fz;
        tb.enableWordWrapping = wrp;
        tb.alignment = wrp ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left;
        return tb;
    }

    // Moved off screen instead of disabled, because disabling cancels cosmetics that are still loading.
    private static void Hide()
    {
        cur = -1;
        rt.transform.localPosition = new Vector3(0, 100f, -40f);
    }

    internal static void Remove()
    {
        if (rt) Object.Destroy(rt);
        rt = null;
        mts.Clear();
        rws.Clear();
        dts.Clear();
        cls.Clear();
    }

    internal static void Refresh(Demo dm, Demo.Frame fr)
    {
        if (!rt) return;
        var t = Playback.t;
        var i = mts.FindIndex(m => t >= m.st && t < m.en);
        if (i < 0) { if (cur >= 0) Hide(); return; }
        var mt = mts[i];
        var nw = i != cur;
        if (nw)
        {
            cur = i;
            scr = 0;
            rt.transform.localPosition = new Vector3(0, 0.55f, -40f);
            ttl.text = $"MEETING {i + 1} OF {mts.Count}";
        }

        foreach (var (id, cl) in cls)
            cl.nt.color = !fr.pls.TryGetValue(id, out var sa) || sa.ded ? red : Color.white;

        var vs = mt.vts.Count > 0 && t >= mt.vts[0].t;
        if (nw || vs != vsh) { vsh = vs; Votes(dm, vs ? mt.vts : new List<Demo.Event>()); }

        var n = mt.cht.Count(e => e.t <= t);
        scr = Mathf.Clamp(scr + Math.Sign(Input.mouseScrollDelta.y), 0, Mathf.Max(n - 1, 0));
        if (nw || n != lc || scr != ls) { lc = n; ls = scr; Rows(dm, mt.cht, n - scr, fr); }
        emp.gameObject.SetActive(mt.cht.Count == 0);
    }

    private static void Votes(Demo dm, List<Demo.Event> vts)
    {
        foreach (var go in dts) Object.Destroy(go);
        dts.Clear();
        var cnt = new Dictionary<byte, int>();
        foreach (var e in vts)
        {
            Vector2 pos;
            if (e.b == PlayerVoteArea.SkippedVote) pos = skp;
            else if (cls.TryGetValue(e.b, out var cl)) pos = cl.pos;
            else continue;
            var pl = dm.pls.Find(p => p.id == e.a);
            if (pl == null) continue;
            cnt.TryGetValue(e.b, out var k);
            cnt[e.b] = k + 1;
            var go = Menu.Box("Vote", Vector3.zero, new Vector2(0.11f, 0.11f), Color.white, Color.white, 500f);
            go.transform.SetParent(rt.transform, false);
            go.transform.localPosition = new Vector3(pos.x - cw / 4f + 0.55f + k * 0.125f, pos.y - 0.13f, -0.6f);
            go.GetComponent<SpriteRenderer>().color = Palette.PlayerColors[pl.col];
            go.layer = rt.layer;
            dts.Add(go);
        }
    }

    // Fills from the newest message at the bottom upwards until the panel is full.
    private static void Rows(Demo dm, List<Demo.Event> cht, int n, Demo.Frame fr)
    {
        var y = btm;
        var k = 0;
        for (var i = n - 1; i >= 0 && k < rws.Count; i--)
        {
            var e = cht[i];
            var pl = dm.pls.Find(p => p.id == e.a);
            if (pl == null) continue;
            var rw = rws[k];
            var tw = cw - 0.65f;
            var th = rw.tt.GetPreferredValues(e.txt, tw, 0f).y;
            var h = Mathf.Max(th + 0.32f, 0.42f);
            if (y + h > top) break;
            rw.go.transform.localPosition = new Vector3(hw / 2f, y + h / 2f, -0.1f);
            rw.bg.size = new Vector2(cw, h);
            if (rw.id != pl.id) { Bean.Dress(rw.pp, pl); rw.id = pl.id; }
            rw.nt.text = pl.nm;
            rw.nt.color = fr.pls.TryGetValue(pl.id, out var sa) && sa.ded ? red : Settings.dc.Value ? Menu.mnt : Menu.tl;
            rw.nt.rectTransform.localPosition = new Vector3(0.23f, h / 2f - 0.13f, -0.1f);
            rw.tt.rectTransform.sizeDelta = new Vector2(tw, th);
            rw.tt.rectTransform.localPosition = new Vector3(0.23f, h / 2f - 0.24f - th / 2f, -0.1f);
            rw.tt.text = e.txt;
            y += h + 0.06f;
            k++;
        }
        for (; k < rws.Count; k++) rws[k].go.transform.localPosition = new Vector3(0, 100f, 0);
    }
}
