"""共享敌方骨骼的 /simulate 回归。需要包含下列敌人的本地数据库和资源。

python tests/test_shared_enemy_spine.py http://127.0.0.1:8080
"""

from concurrent.futures import ThreadPoolExecutor
import json
import sys
import unittest
import urllib.request


# enemy_id, battle unit, Spine prefab, player level, rank
CASES = [
    (610123201, 316302, 316300, 100, 10),
    (610123301, 316303, 316300, 150, 15),
    (610156201, 322101, 322100, 150, 15),
    (610096201, 316302, 316300, 100, 10),
    (610096301, 316303, 316300, 150, 15),
]


def battle(case):
    enemy_id, _, _, level, rank = case
    return {
        "PlayerList": [
            {"unitId": uid, "level": level, "rarity": 3, "rank": rank,
             "skillLevel": [level] * 4, "equipLevel": [0] * 6}
            for uid in (105801, 104901, 103401, 109801, 100201)
        ],
        "GuildEnemyList": [enemy_id],
        "IsGuildBattle": True,
        "ToMaxUnitAttr": False,
        "BattleTime": 90,
        "CalcStats": 1919,
        "Settings": {"UseFixedRandomSeed": True, "RandomSeed": 666},
    }


class SharedEnemySpineTests(unittest.TestCase):
    url = None

    def simulate(self, cases):
        request = urllib.request.Request(
            self.url + "/simulate", json.dumps([battle(case) for case in cases]).encode(),
            {"Content-Type": "application/json"},
        )
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(request, timeout=180) as response:
            rows = json.load(response)
        self.assertEqual(len(cases), len(rows))
        for (enemy_id, unit_id, prefab_id, _, _), row in zip(cases, rows):
            self.assertTrue(row["Success"], (enemy_id, row.get("Message")))
            self.assertEqual(row["CurrentSeed"], 666)
            enemy = row["EnemyList"][0]
            self.assertEqual((enemy["enemyid"], enemy["unitId"], enemy["PrefabId"]),
                             (enemy_id, unit_id, prefab_id))
            self.assertGreater(row["Stats"]["TotalDamage"], 0)
            self.assertTrue(any(event["UnitId"] == unit_id for event in row["Stats"]["SkillExecEvents"]),
                            f"{unit_id} did not execute a skill")
        return [(row["Result"], row["BattleFrames"], row["Stats"]) for row in rows]

    def test_variants_keep_their_identity_when_sharing_animations(self):
        if not self.url:
            self.skipTest("需指定本地服务")
        expected = self.simulate(CASES)
        orders = [CASES[::-1], CASES[2:] + CASES[:2], CASES]
        with ThreadPoolExecutor(max_workers=3) as pool:
            for cases, results in zip(orders, pool.map(self.simulate, orders)):
                for case, result in zip(cases, results):
                    self.assertTrue(result == expected[CASES.index(case)], f"order changed {case[0]}")


if __name__ == "__main__":
    SharedEnemySpineTests.url = sys.argv.pop(1).rstrip("/") if len(sys.argv) > 1 else "http://127.0.0.1:8080"
    unittest.main()
