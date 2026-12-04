using System;
using System.Collections.Generic;
using ForgeDefense;
using UnityEngine;

public static class QAExtended
{
    static int checks;
    static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception("QA_EXTENDED " + message);
        checks++;
    }

    public static void Run()
    {
        QAUpgradeTests.Run();
        for (int seed = 0; seed < 24; seed++)
        {
            var rng = new System.Random(seed);
            var sim = new ForgeSimulation();
            sim.AddPlayer(0, 1 + seed % 3);
            sim.StartLocal();
            for (int tick = 0; tick < 5400 && sim.State.phase < MatchPhase.Victory; tick++)
            {
                if (tick == 120)
                    Check(sim.JoinLocal(1, 1 + seed % 3), "late join " + seed);
                foreach (var p in sim.State.players)
                {
                    var m = new Vector2((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1);
                    sim.Input(p.id, m, rng.Next(2) == 0, m, rng.Next(10) == 0, rng.Next(5) == 0);
                }

                sim.Tick(1f / 30);
                Check(sim.State.players.Count <= 2, "two player cap");
                Check(sim.State.forgeHealth >= 0 && sim.State.forgeHealth <= 250, "forge health bounded");
                var ids = new HashSet<int>();
                foreach (var enemy in sim.State.enemies)
                    Check(ids.Add(enemy.id), "enemy IDs unique");
                foreach (var p in sim.State.players)
                {
                    Check(!float.IsNaN(p.position.x) && !float.IsInfinity(p.position.y), "finite movement");
                    Check(p.health >= 0 && p.health <= 100, "fighter health bounded");
                    Check(p.dashCooldown >= 0, "dash cooldown bounded");
                }
            }

            Check(sim.State.phase >= MatchPhase.Victory, "session resolves within three minutes " + seed);
        }

        Debug.Log("QA_EXTENDED_PASSED runs=24 invariant_checks=" + checks);
        ReviewRegressionTests.Run();
        ForgeGameplayTests.Run();
        LocalHordeTests.Run();
    }
}
