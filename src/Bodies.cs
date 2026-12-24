using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Bodies
{
    private sealed record Body(float st, float en, GameObject go);

    private static readonly List<Body> bds = new();

    internal static void Build(Demo dm)
    {
        Remove();
        var pf = GameManager.Instance.deadBodyPrefab[0];
        foreach (var e in dm.evs)
        {
            if (e.ev != Ev.Kill) continue;
            var pl = dm.pls.Find(p => p.id == e.b);
            if (pl == null || !Playback.Where(e.b, e.t, out var pos)) continue;
            // Bodies are cleared when the next meeting starts, like in a real match.
            var mt = dm.evs.Find(m => m.ev == Ev.MeetingStart && m.t > e.t);
            var db = Object.Instantiate(pf);
            db.enabled = false;
            db.myCollider.enabled = false;
            db.transform.position = new Vector3(pos.x, pos.y, pos.y / 1000f);
            foreach (var sr in db.bodyRenderers) PlayerMaterial.SetColors(pl.col, sr);
            PlayerMaterial.SetColors(pl.col, db.bloodSplatter);
            db.gameObject.SetActive(false);
            bds.Add(new Body(e.t, mt?.t ?? dm.len + 1f, db.gameObject));
        }
    }

    internal static void Refresh(float t)
    {
        foreach (var bd in bds)
        {
            var on = t >= bd.st && t < bd.en;
            if (bd.go.activeSelf != on) bd.go.SetActive(on);
        }
    }

    internal static void Remove()
    {
        foreach (var bd in bds) if (bd.go) Object.Destroy(bd.go);
        bds.Clear();
    }
}
