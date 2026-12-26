using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Alerts
{
    private const int wht = 7;
    private const float dur = 4f, h = 0.44f;

    private sealed class Row
    {
        internal GameObject go, bn, db;
        internal SpriteRenderer bg;
        internal TextMeshPro tb;
        internal int id = -1;
    }

    private sealed record Msg(float t, string txt, bool kl);

    private static readonly List<Msg> mgs = new();
    private static readonly List<Row> rws = new();
    private static GameObject rt;

    internal static void Build(Demo dm)
    {
        Remove();
        foreach (var e in dm.evs)
        {
            if (e.ev == Ev.Kill)
                mgs.Add(new Msg(e.t, $"{Name(dm, e.a)} killed {Name(dm, e.b)}{Place(e)}", true));
            else if (e.ev == Ev.Sabotage)
            {
                var by = dm.evs.FindLast(s => s.ev == Ev.SabotageBy && s.b == e.a && Mathf.Abs(s.t - e.t) < 3f);
                var sn = System((SystemTypes)e.a);
                mgs.Add(new Msg(e.t, by != null ? $"{Name(dm, by.a)} sabotaged {sn}" : $"{sn} sabotaged", false));
            }
        }

        rt = new GameObject("AmongPlus_Alerts");
        rt.transform.SetParent(HudManager.Instance.transform, false);
        rt.transform.localPosition = new Vector3(0, Camera.main.orthographicSize - 0.4f, -38f);
        for (var i = 0; i < 4; i++)
        {
            var rw = new Row { go = Menu.Box("Alert", Vector3.zero, new Vector2(3f, h), Menu.drk, Menu.gry, 200f) };
            rw.go.transform.SetParent(rt.transform, false);
            rw.go.transform.localPosition = new Vector3(0, -i * (h + 0.06f), 0);
            rw.bg = rw.go.GetComponent<SpriteRenderer>();
            rw.tb = Menu.Label("", rw.go.transform, Vector2.zero, new Vector2(3f, 0.3f));
            rw.tb.enableAutoSizing = false;
            rw.tb.fontSize = 1.9f;
            rw.tb.color = Color.white;
            var pp = Bean.Icon(rw.go.transform, Vector2.zero, 0.32f);
            pp.SetBodyColor(wht);
            rw.bn = pp.gameObject;
            rw.db = Corpse(rw.go.transform);
            rws.Add(rw);
        }
        foreach (var tr in rt.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = LayerMask.NameToLayer("UI");
        foreach (var rw in rws) rw.go.SetActive(false);
    }

    private static GameObject Corpse(Transform par)
    {
        var db = Object.Instantiate(GameManager.Instance.deadBodyPrefab[0]);
        db.enabled = false;
        db.myCollider.enabled = false;
        db.bloodSplatter.gameObject.SetActive(false);
        db.transform.position = Vector3.zero;
        foreach (var sr in db.bodyRenderers) PlayerMaterial.SetColors(wht, sr);
        // The sprite isn't centred on its object, so wrap it in a holder that is.
        var hld = new GameObject("Body");
        var bd = db.bodyRenderers[0].bounds;
        db.transform.SetParent(hld.transform, false);
        db.transform.localPosition = new Vector3(-bd.center.x, -bd.center.y, 0);
        var sz = Mathf.Max(bd.size.x, bd.size.y);
        if (sz > 0.01f) hld.transform.localScale = Vector3.one * (0.36f / sz);
        hld.transform.SetParent(par, false);
        return hld;
    }

    internal static void Remove()
    {
        if (rt) Object.Destroy(rt);
        rt = null;
        mgs.Clear();
        rws.Clear();
    }

    internal static void Show(bool on)
    {
        if (rt) rt.SetActive(on);
    }

    internal static void Refresh(float t)
    {
        if (!rt) return;
        var k = 0;
        // Scaled by speed so an alert stays readable for the same real time.
        for (var i = mgs.Count - 1; i >= 0 && k < rws.Count; i--)
        {
            if (t < mgs[i].t || t >= mgs[i].t + dur * Playback.spd) continue;
            Show(rws[k++], i);
        }
        for (; k < rws.Count; k++)
        {
            if (rws[k].id < 0) continue;
            rws[k].id = -1;
            rws[k].go.SetActive(false);
        }
    }

    private static void Show(Row rw, int i)
    {
        if (rw.id == i) return;
        rw.id = i;
        rw.go.SetActive(true);
        rw.tb.text = mgs[i].txt;
        var tw = rw.tb.GetPreferredValues(mgs[i].txt).x;
        var w = tw + 0.8f;
        rw.bg.size = new Vector2(w, h);
        rw.tb.rectTransform.sizeDelta = new Vector2(tw, 0.3f);
        rw.tb.rectTransform.localPosition = new Vector3(0.22f, 0, -0.1f);
        var ip = new Vector3(-w / 2f + 0.3f, 0, -0.5f);
        rw.bn.transform.localPosition = ip;
        rw.db.transform.localPosition = ip;
        rw.bn.SetActive(!mgs[i].kl);
        rw.db.SetActive(mgs[i].kl);
    }

    private static string Name(Demo dm, byte id) => dm.pls.Find(p => p.id == id)?.nm ?? "Unknown";

    private static string Place(Demo.Event e)
    {
        if (!Playback.Where(e.b, e.t, out var pos)) return "";
        PlainShipRoom res = null;
        var bd = float.MaxValue;
        foreach (var rm in ShipStatus.Instance.AllRooms)
        {
            if (!rm || !rm.roomArea || rm.RoomId == SystemTypes.Hallway) continue;
            if (rm.roomArea.OverlapPoint(pos)) return $" in {Room(rm.RoomId)}";
            var d = Vector2.Distance(rm.roomArea.ClosestPoint(pos), pos);
            if (d < bd) { bd = d; res = rm; }
        }
        return res ? $" near {Room(res.RoomId)}" : "";
    }

    private static string Room(SystemTypes st) => TranslationController.Instance.GetString(st);

    private static string System(SystemTypes st) => st switch
    {
        SystemTypes.Electrical => "Lights",
        SystemTypes.LifeSupp => "Oxygen",
        SystemTypes.Comms => "Communications",
        SystemTypes.Reactor or SystemTypes.Laboratory or SystemTypes.HeliSabotage => "Reactor",
        SystemTypes.MushroomMixupSabotage => "Mushroom Mixup",
        _ => Room(st)
    };
}
