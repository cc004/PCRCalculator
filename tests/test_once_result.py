"""单场摘要不应改变战斗。回归用 JP 10067000 的第 1095 期 Boss 和竞技场队伍。

python tests/test_once_result.py http://127.0.0.1:8080
"""
import json
import sys
import unittest
import urllib.request


TEAM = (135501, 130201, 134701, 129701, 136001)


def request(players, opponents, *, guild=False, seconds=40):
    return {
        "IsGuildBattle": guild, "NeedOnceResult": True, "RepeatCount": 1,
        "IsAutoMode": True, "ToMaxUnitAttr": True, "BattleTime": seconds,
        "CalcStats": 1919, "Settings": {"UseFixedRandomSeed": True, "RandomSeed": 137},
        "PlayerList": [{"unitId": uid} for uid in players],
        "EnemyList": [] if guild else [{"unitId": uid} for uid in opponents],
        "GuildEnemyList": list(opponents) if guild else None,
    }


class OnceResultTests(unittest.TestCase):
    url = None

    def simulate(self, *payload):
        if not self.url:
            self.skipTest("需指定本地服务")
        req = urllib.request.Request(self.url + "/simulate", json.dumps(payload).encode(),
                                     {"Content-Type": "application/json"})
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(req, timeout=150) as response:
            rows = json.load(response)
        self.assertEqual(len(rows), len(payload))
        for q, row in zip(payload, rows):
            self.assertTrue(row["Success"], row.get("Message"))
            if q["NeedOnceResult"]:
                once = row["OnceResult"]
                self.assertEqual(once["BattleResult"], row["Result"])
                self.assertEqual(once["randomSeed"], row["CurrentSeed"])
                self.assertEqual(once["currentDamage"], row["Stats"]["TotalDamage"])
        return rows

    def test_arena_summary_uses_arena_clock(self):
        # Both requests carry a guild time limit. Arena battles still start at 90s.
        for players, enemies, expected in [(TEAM, (100101,), 0), ((100101,), TEAM, 1)]:
            q = request(players, enemies)
            on, off, repeat = self.simulate(q, dict(q, NeedOnceResult=False), dict(q, RepeatCount=2))
            self.assertEqual(on["Result"], expected)
            self.assertIsNone(off.get("OnceResult"))
            for field in ("Result", "CurrentSeed", "BattleFrames", "Stats"):
                self.assertTrue(on[field] == off[field] == repeat[field], field)
            once = on["OnceResult"]
            self.assertEqual(once, repeat["OnceResult"])
            self.assertEqual(once["backTimeText"], f"剩{once['backTime']}s")
            self.assertAlmostEqual(once["backTime"], 90 - on["BattleFrames"] / 60, delta=1)

    def test_return_bonus_only_for_clan_boss_and_no_time_on_timeout(self):
        win, timeout, dungeon = self.simulate(
            request(TEAM, (401812101,), guild=True, seconds=90),
            request(TEAM, (401812405,), guild=True, seconds=1),
            request(TEAM, (502015111,), guild=True, seconds=90),
        )
        self.assertEqual(timeout["Result"], 2)
        self.assertEqual(timeout["OnceResult"]["backTime"], 0)
        self.assertEqual(timeout["OnceResult"]["backTimeText"], "剩0s")
        for row, prefix, bonus in [(win, "返", 20), (dungeon, "剩", 0)]:
            self.assertEqual(row["Result"], 0)
            once = row["OnceResult"]
            self.assertEqual(once["backTimeText"], f"{prefix}{once['backTime']}s")
            self.assertAlmostEqual(once["backTime"], 90 - row["BattleFrames"] / 60 + bonus, delta=1)


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1].startswith("http"):
        OnceResultTests.url = sys.argv.pop(1).rstrip("/")
    unittest.main()
