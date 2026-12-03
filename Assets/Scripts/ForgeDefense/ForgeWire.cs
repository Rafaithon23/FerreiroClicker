using Unity.Netcode;
using UnityEngine;

namespace ForgeDefense
{
    // Small, bounded snapshots fit one UDP packet. No per-frame JSON or reliable backlog.
    public static class ForgeWire
    {
        public static void Write(FastBufferWriter w, ForgeState s)
        {
            w.WriteValueSafe(s.sequence); w.WriteValueSafe(s.matchId ?? "");
            w.WriteValueSafe((byte)s.phase); w.WriteValueSafe((byte)s.wave);
            w.WriteValueSafe((ushort)s.forgeHealth); w.WriteValueSafe((byte)s.completedWaves);
            w.WriteValueSafe((ushort)s.reward); w.WriteValueSafe(s.countdown);
            w.WriteValueSafe((byte)s.players.Count);
            foreach (var p in s.players)
            {
                w.WriteValueSafe(p.id); w.WriteValueSafe(p.position); w.WriteValueSafe(p.facing);
                w.WriteValueSafe((byte)p.health); w.WriteValueSafe((byte)p.tier); w.WriteValueSafe(p.swing);
                w.WriteValueSafe(p.ready); w.WriteValueSafe(p.inputSequence);
                w.WriteValueSafe((byte)p.combo);w.WriteValueSafe(p.attackId);
                w.WriteValueSafe((ushort)Mathf.RoundToInt(p.dashTime*1000));w.WriteValueSafe((ushort)Mathf.RoundToInt(p.dashCooldown*1000));
                w.WriteValueSafe(p.dashDirection);w.WriteValueSafe((byte)Mathf.RoundToInt(p.reviveProgress/ForgeSimulation.ReviveDuration*255));
                w.WriteValueSafe((byte)Mathf.Clamp(Mathf.RoundToInt(p.hurt*1000),0,255));
            }
            w.WriteValueSafe((byte)s.enemies.Count);
            foreach (var e in s.enemies)
            { w.WriteValueSafe(e.id); w.WriteValueSafe(e.position); w.WriteValueSafe((ushort)e.health); w.WriteValueSafe(e.boss);
              w.WriteValueSafe((byte)e.kind);w.WriteValueSafe((ushort)e.maxHealth);w.WriteValueSafe((ushort)Mathf.RoundToInt(e.attackTimer*1000));
              w.WriteValueSafe(e.attackPoint);w.WriteValueSafe((byte)Mathf.Clamp(Mathf.RoundToInt(e.hurt*1000),0,255)); }
        }
        public static ForgeState Read(FastBufferReader r)
        {
            var s = new ForgeState();
            r.ReadValueSafe(out s.sequence); r.ReadValueSafe(out s.matchId);
            r.ReadValueSafe(out byte phase); s.phase = (MatchPhase)phase;
            r.ReadValueSafe(out byte wave); s.wave = wave;
            r.ReadValueSafe(out ushort hp); s.forgeHealth = hp;
            r.ReadValueSafe(out byte completed); s.completedWaves = completed;
            r.ReadValueSafe(out ushort reward); s.reward = reward;
            r.ReadValueSafe(out s.countdown); r.ReadValueSafe(out byte players);
            if (players > 2) throw new System.FormatException("Invalid player count");
            for (int i = 0; i < players; i++)
            {
                var p = new Fighter(); r.ReadValueSafe(out p.id); r.ReadValueSafe(out p.position); r.ReadValueSafe(out p.facing);
                r.ReadValueSafe(out byte health); p.health = health; r.ReadValueSafe(out byte tier); p.tier = tier;
                r.ReadValueSafe(out p.swing); r.ReadValueSafe(out p.ready); r.ReadValueSafe(out p.inputSequence);
                r.ReadValueSafe(out byte combo);p.combo=combo;r.ReadValueSafe(out p.attackId);
                r.ReadValueSafe(out ushort dash);p.dashTime=dash/1000f;r.ReadValueSafe(out ushort cooldown);p.dashCooldown=cooldown/1000f;
                r.ReadValueSafe(out p.dashDirection);r.ReadValueSafe(out byte revive);p.reviveProgress=revive/255f*ForgeSimulation.ReviveDuration;
                r.ReadValueSafe(out byte hurt);p.hurt=hurt/1000f;s.players.Add(p);
            }
            r.ReadValueSafe(out byte enemies);
            if (enemies > 32) throw new System.FormatException("Invalid enemy count");
            for (int i = 0; i < enemies; i++)
            {
                var e = new Invader(); r.ReadValueSafe(out e.id); r.ReadValueSafe(out e.position);
                r.ReadValueSafe(out ushort health); e.health = health; r.ReadValueSafe(out e.boss);
                r.ReadValueSafe(out byte kind);e.kind=kind;r.ReadValueSafe(out ushort maxHealth);e.maxHealth=maxHealth;
                r.ReadValueSafe(out ushort attack);e.attackTimer=attack/1000f;r.ReadValueSafe(out e.attackPoint);r.ReadValueSafe(out byte hurt);e.hurt=hurt/1000f;s.enemies.Add(e);
            }
            return s;
        }
    }
}
