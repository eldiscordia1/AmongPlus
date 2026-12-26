using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class PlayBar
{
    private static readonly float[] sps = { 0.25f, 0.5f, 1f, 2f, 4f, 8f };
    private static readonly Color trk = new(0.07f, 0.08f, 0.09f);

    private static GameObject rt, bar, kn;
    private static SpriteRenderer fil;
    private static TextMeshPro ptx, stx, ttx, ntx;
    private static float bw;
    private static bool drg;

    internal static void Build(Demo dm)
    {
        Remove();
        var cam = Camera.main;
        var w = Mathf.Min(8.8f, cam.orthographicSize * cam.aspect * 2f - 0.6f);
        bw = w - 0.6f;

        rt = Menu.Box("AmongPlus_PlayBar", Vector3.zero, new Vector2(w, 1.05f), Menu.drk, Menu.gry, 100f);
        rt.transform.SetParent(HudManager.Instance.transform, false);
        rt.transform.localPosition = new Vector3(0, -cam.orthographicSize + 0.65f, -50f);
        Menu.Clickable(rt, new Vector2(w, 1.05f), () => { });

        bar = Part("Track", new Vector2(0, 0.24f), new Vector2(bw, 0.14f), -0.1f, trk);
        fil = Part("Fill", new Vector2(0, 0.24f), new Vector2(0.1f, 0.14f), -0.2f, Theme.cta).GetComponent<SpriteRenderer>();
        foreach (var e in dm.evs)
        {
            if (e.ev is not (Ev.Kill or Ev.MeetingStart)) continue;
            var col = e.ev == Ev.Kill ? new Color(0.95f, 0.2f, 0.2f) : new Color(1f, 0.85f, 0.2f);
            Part("Mark", new Vector2((e.t / dm.len - 0.5f) * bw, 0.24f), new Vector2(0.06f, 0.26f), -0.3f, col);
        }
        kn = Part("Knob", new Vector2(0, 0.24f), new Vector2(0.12f, 0.28f), -0.4f, Color.white);

        var lf = -bw / 2f;
        ptx = Menu.Tile("PAUSE", rt.transform, new Vector2(lf + 0.5f, -0.2f), new Vector2(1f, 0.38f), () => Playback.psd = !Playback.psd);
        stx = Menu.Tile("1x", rt.transform, new Vector2(lf + 1.5f, -0.2f), new Vector2(0.8f, 0.38f), NextSpeed);
        ttx = Menu.Label("", rt.transform, new Vector2(lf + 2.7f, -0.2f), new Vector2(1.4f, 0.34f));
        Menu.Tile("<", rt.transform, new Vector2(lf + 3.75f, -0.2f), new Vector2(0.4f, 0.38f), () => Playback.Follow(-1));
        ntx = Menu.Label("", rt.transform, new Vector2(lf + 5.05f, -0.2f), new Vector2(2f, 0.34f));
        Menu.Tile(">", rt.transform, new Vector2(lf + 6.35f, -0.2f), new Vector2(0.4f, 0.38f), () => Playback.Follow(1));
        Menu.Tile("EXIT", rt.transform, new Vector2(-lf - 0.5f, -0.2f), new Vector2(1f, 0.38f), Playback.Exit);

        var ly = LayerMask.NameToLayer("UI");
        foreach (var tr in rt.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = ly;
    }

    internal static void Remove()
    {
        if (rt) Object.Destroy(rt);
        rt = null;
        drg = false;
    }

    internal static void Refresh(Demo dm)
    {
        if (!rt || !rt.activeSelf) return;
        Seek(dm);
        var k = Playback.t / dm.len;
        var fw = Mathf.Max(k * bw, 0.02f);
        fil.size = new Vector2(fw, 0.14f);
        fil.transform.localPosition = new Vector3((fw - bw) / 2f, 0.24f, -0.2f);
        kn.transform.localPosition = new Vector3((k - 0.5f) * bw, 0.24f, -0.4f);
        Put(ptx, Playback.psd ? "PLAY" : "PAUSE");
        Put(stx, $"{Playback.spd}x");
        Put(ttx, $"{Clock(Playback.t)} / {Clock(dm.len)}");
        Put(ntx, Playback.fl < 0 ? "FREE CAMERA" : dm.pls[Playback.fl].nm);
    }

    private static void Seek(Demo dm)
    {
        if (!Input.GetMouseButton(0)) { drg = false; return; }
        var pt = bar.transform.InverseTransformPoint(Camera.main.ScreenToWorldPoint(Input.mousePosition));
        if (Input.GetMouseButtonDown(0))
        {
            drg = Mathf.Abs(pt.x) <= bw / 2f + 0.1f && Mathf.Abs(pt.y) <= 0.18f;
            var kl = drg ? Near(dm, pt.x) : null;
            if (kl != null) { drg = false; Playback.Jump(kl); }
        }
        if (drg) Playback.t = Mathf.Clamp01(pt.x / bw + 0.5f) * dm.len;
    }

    private static Demo.Event Near(Demo dm, float x)
    {
        Demo.Event res = null;
        var bd = 0.08f;
        foreach (var e in dm.evs)
        {
            if (e.ev != Ev.Kill) continue;
            var d = Mathf.Abs((e.t / dm.len - 0.5f) * bw - x);
            if (d <= bd) { bd = d; res = e; }
        }
        return res;
    }

    internal static void Step(int dir)
    {
        var i = System.Array.IndexOf(sps, Playback.spd) + dir;
        Playback.spd = sps[Mathf.Clamp(i, 0, sps.Length - 1)];
    }

    internal static void Show(bool on)
    {
        drg = false;
        if (rt) rt.SetActive(on);
    }

    private static void NextSpeed()
    {
        var i = System.Array.IndexOf(sps, Playback.spd);
        Playback.spd = sps[(i + 1) % sps.Length];
    }

    private static void Put(TextMeshPro tb, string txt)
    {
        if (tb.text != txt) tb.text = txt;
    }

    internal static string Clock(float tm) => $"{(int)tm / 60}:{(int)tm % 60:00}";

    private static GameObject Part(string nm, Vector2 pos, Vector2 sz, float z, Color col)
    {
        var go = Menu.Box(nm, Vector3.zero, sz, Color.white, Color.white, 600f);
        go.transform.SetParent(rt.transform, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, z);
        go.GetComponent<SpriteRenderer>().color = col;
        return go;
    }
}
