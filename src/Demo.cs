using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace AmongPlus;

internal sealed class Demo
{
    internal record Player(byte id, string nm, byte col, string hat, string skn, string vsr);
    internal record struct State(Vector2 pos, bool ded);
    internal record Frame(float t, Dictionary<byte, State> pls);
    internal record Event(float t, Ev ev, byte a, byte b, string txt);

    internal byte map;
    internal float len;
    internal readonly List<Player> pls = new();
    internal readonly List<Frame> frs = new();
    internal readonly List<Event> evs = new();

    internal static Demo Load(string pth)
    {
        using var br = new BinaryReader(new GZipStream(File.OpenRead(pth), CompressionMode.Decompress));
        if (br.ReadString() != Recorder.mgc || br.ReadInt32() != Recorder.ver)
            throw new InvalidDataException("Not a demo from this mod version");
        var dm = new Demo { map = br.ReadByte() };
        for (int i = 0, n = br.ReadByte(); i < n; i++)
            dm.pls.Add(new Player(br.ReadByte(), br.ReadString(), br.ReadByte(), br.ReadString(), br.ReadString(), br.ReadString()));
        while (true)
        {
            var ev = (Ev)br.ReadByte();
            var t = br.ReadSingle();
            dm.len = t;
            switch (ev)
            {
                case Ev.End:
                    if (dm.frs.Count == 0) throw new InvalidDataException("Demo is empty");
                    return dm;
                case Ev.Frame:
                    var sts = new Dictionary<byte, State>();
                    for (int i = 0, n = br.ReadByte(); i < n; i++)
                    {
                        var id = br.ReadByte();
                        sts[id] = new State(new Vector2(br.ReadInt16(), br.ReadInt16()) / Recorder.scl, br.ReadBoolean());
                    }
                    dm.frs.Add(new Frame(t, sts));
                    break;
                case Ev.MeetingStart or Ev.MeetingEnd: dm.evs.Add(new Event(t, ev, 0, 0, null)); break;
                case Ev.Chat: dm.evs.Add(new Event(t, ev, br.ReadByte(), 0, br.ReadString())); break;
                case Ev.Task or Ev.Sabotage: dm.evs.Add(new Event(t, ev, br.ReadByte(), 0, null)); break;
                case Ev.Kill or Ev.Vent or Ev.Vote or Ev.SabotageBy: dm.evs.Add(new Event(t, ev, br.ReadByte(), br.ReadByte(), null)); break;
                default: throw new InvalidDataException($"Unknown event {ev}");
            }
        }
    }
}
