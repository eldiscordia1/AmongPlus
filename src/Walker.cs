using System;
using PowerTools;
using UnityEngine;

namespace AmongPlus;

internal enum Pz { None, Idle, Run, Ghost }

internal sealed class Walker
{
    private readonly PoolablePlayer pp;
    private readonly PlayerAnimationGroup gr;
    private readonly SpriteAnim ba;
    private readonly SpriteAnimNodes nd;
    private readonly Transform ht, vt;
    private readonly float hy, vy;
    private readonly int nid = -1;
    private Pz cur;
    private float ry;
    private bool lf, sld, rok, bad;

    internal Walker(PoolablePlayer pp, PlayerControl lp)
    {
        this.pp = pp;
        gr = lp.MyPhysics.Animations.group;
        var go = pp.cosmetics.currentBodySprite.BodySprite.gameObject;
        nd = go.GetComponent<SpriteAnimNodes>();
        if (!nd) nd = go.AddComponent<SpriteAnimNodes>();
        ba = Anim(go);
        ht = pp.cosmetics.hat.transform;
        vt = pp.cosmetics.visor.transform;
        hy = ht.localPosition.y;
        vy = vt.localPosition.y;
        var sn = lp.cosmetics.hat.SpriteSyncNode;
        if (sn) nid = sn.NodeId;
    }

    private static SpriteAnim Anim(GameObject go)
    {
        var sa = go.GetComponent<SpriteAnim>();
        if (sa) return sa;
        if (!go.GetComponent<Animator>()) go.AddComponent<Animator>();
        return go.AddComponent<SpriteAnim>();
    }

    // Unity resets animators on disabled objects, so a reappearing player must start over.
    internal void Reset() => cur = Pz.None;

    internal void Step(Pz nx, bool left, float spd)
    {
        if (left != lf) pp.SetFlipX(left);
        if (bad) { lf = left; return; }
        try
        {
            var sl = pp.cosmetics.skin;
            var ok = sl && sl.IsLoaded && sl.skin;
            var chg = nx != cur;
            if (chg) ba.Play(nx == Pz.Run ? gr.RunAnim : nx == Pz.Ghost ? gr.GhostIdleAnim : gr.IdleAnim, 1f);
            if (ok && (chg || left != lf || !sld)) Skin(sl, nx, left);
            cur = nx;
            lf = left;
            sld = ok;
            ba.SetSpeed(spd);
            if (ok && sl.animator && nx != Pz.Ghost) sl.animator.SetSpeed(spd);
            Bounce();
        }
        catch (Exception ex)
        {
            bad = true;
            Plugin.lg.LogWarning($"Animation off for {pp.name}: {ex}");
        }
    }

    private void Skin(SkinLayer sl, Pz nx, bool left)
    {
        if (!sl.animator) sl.animator = Anim(sl.layer.gameObject);
        sl.Visible = nx != Pz.Ghost;
        if (nx == Pz.Ghost) return;
        if (nx == Pz.Run) sl.SetRun(left); else sl.SetIdle(left);
        if (sl.animator.Playing) sl.animator.SetTime(ba.GetTime());
    }

    // The clips move a "head" node. Hats and visors follow how far it is from its idle height.
    private void Bounce()
    {
        if (nid < 0) return;
        var y = nd.GetLocalPosition(nid, false).y;
        if (cur == Pz.Idle) { ry = y; rok = true; }
        if (!rok) return;
        var dy = cur == Pz.Run ? (y - ry) * nd.transform.lossyScale.y : 0f;
        Lift(ht, hy, dy);
        Lift(vt, vy, dy);
    }

    private static void Lift(Transform tr, float by, float dy)
    {
        var pos = tr.localPosition;
        pos.y = by + dy / tr.parent.lossyScale.y;
        tr.localPosition = pos;
    }
}
