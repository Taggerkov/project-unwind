using System;
using System.Collections.Generic;
using Kerygma;

namespace Unwind.Telemetry
{
    /// <summary>Reads one channel's value out of a snapshot.</summary>
    delegate T SnapshotRead<T>(in MatchSnapshot snapshot);

    /// <summary>Reads one per-fighter channel's value out of a fighter's snapshot.</summary>
    delegate T FighterRead<T>(in FighterSnapshot fighter);

    /// <summary>
    /// The match's state channels: each declared once with its key, encoding, description and reader,
    /// then published from a <see cref="MatchSnapshot"/>. Values are read from the snapshot and handed
    /// to the host, which emits only what changed; no reader builds a string.
    /// </summary>
    sealed class StateChannelTable
    {
        abstract class Row
        {
            public KerygmaChannel Channel;
            /// <summary>Published on every this many scheduled publishes.</summary>
            public int Every;
            public abstract void Publish(KerygmaHost host, in MatchSnapshot snapshot);
        }

        sealed class NumberRow : Row
        {
            public SnapshotRead<float> Read;
            public override void Publish(KerygmaHost host, in MatchSnapshot snapshot) => host.Publish(Channel, Read(snapshot));
        }

        sealed class IntegerRow : Row
        {
            public SnapshotRead<long> Read;
            public override void Publish(KerygmaHost host, in MatchSnapshot snapshot) => host.Publish(Channel, Read(snapshot));
        }

        sealed class BoolRow : Row
        {
            public SnapshotRead<bool> Read;
            public override void Publish(KerygmaHost host, in MatchSnapshot snapshot) => host.Publish(Channel, Read(snapshot));
        }

        sealed class TextRow : Row
        {
            public SnapshotRead<string> Read;
            public override void Publish(KerygmaHost host, in MatchSnapshot snapshot) => host.Publish(Channel, Read(snapshot));
        }

        readonly KerygmaHost _host;
        readonly List<Row> _rows = new();

        /// <summary>A table that declares its channels on <paramref name="host"/>.</summary>
        public StateChannelTable(KerygmaHost host) => _host = host;

        /// <summary>Declares a <see cref="KerygmaFormat.Float32"/> match channel.</summary>
        public StateChannelTable Number(string key, string description, SnapshotRead<float> read, int every = 1) =>
            Add(new NumberRow { Read = read }, key, KerygmaFormat.Float32, description, every);

        /// <summary>Declares an integer match channel in <paramref name="format"/> (u32 or i32).</summary>
        public StateChannelTable Integer(string key, string format, string description, SnapshotRead<long> read) =>
            Add(new IntegerRow { Read = read }, key, format, description, 1);

        public StateChannelTable Flag(string key, string description, SnapshotRead<bool> read) =>
            Add(new BoolRow { Read = read }, key, KerygmaFormat.Bool, description, 1);

        public StateChannelTable FighterFlag(string key, string description, FighterRead<bool> read) =>
            PerFighter(key, (prefixed, slot) => Flag(prefixed, description, (in MatchSnapshot s) => read(s.Fighter(slot))));

        /// <summary>Declares a <see cref="KerygmaFormat.Utf8"/> match channel.</summary>
        public StateChannelTable Text(string key, string description, SnapshotRead<string> read) =>
            Add(new TextRow { Read = read }, key, KerygmaFormat.Utf8, description, 1);

        /// <summary>Declares the <c>p1.</c> and <c>p2.</c> <see cref="KerygmaFormat.Float32"/> channels.</summary>
        public StateChannelTable FighterNumber(string key, string description, FighterRead<float> read) =>
            PerFighter(key, (prefixed, slot) => Number(prefixed, description, (in MatchSnapshot s) => read(s.Fighter(slot))));

        /// <summary>Declares the <c>p1.</c> and <c>p2.</c> integer channels in <paramref name="format"/>.</summary>
        public StateChannelTable FighterInteger(string key, string format, string description, FighterRead<long> read) =>
            PerFighter(key, (prefixed, slot) => Integer(prefixed, format, description, (in MatchSnapshot s) => read(s.Fighter(slot))));

        /// <summary>Declares the <c>p1.</c> and <c>p2.</c> <see cref="KerygmaFormat.Utf8"/> channels.</summary>
        public StateChannelTable FighterText(string key, string description, FighterRead<string> read) =>
            PerFighter(key, (prefixed, slot) => Text(prefixed, description, (in MatchSnapshot s) => read(s.Fighter(slot))));

        /// <summary>Publishes the rows due on the <paramref name="count"/>th scheduled publish, or every row when <paramref name="all"/>.</summary>
        public void Publish(in MatchSnapshot snapshot, int count, bool all)
        {
            foreach (var row in _rows)
                if (all || count % row.Every == 0) row.Publish(_host, snapshot);
        }

        /// <summary>Withdraws every value, so a request is declined until the next match publishes again.</summary>
        public void Clear()
        {
            foreach (var row in _rows) _host.Clear(row.Channel);
        }

        StateChannelTable Add(Row row, string key, string format, string description, int every)
        {
            row.Channel = _host.DeclareState(key, format, description);
            row.Every = every;
            _rows.Add(row);
            return this;
        }

        StateChannelTable PerFighter(string key, Action<string, int> declare)
        {
            declare("p1." + key, 0);
            declare("p2." + key, 1);
            return this;
        }
    }
}
