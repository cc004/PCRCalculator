"""在单 worker 和多 worker 的本地 JP 10067000 服务上检查请求之间的强化隔离。

python tests/test_enhancement_isolation.py http://127.0.0.1:8080
"""
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import sys
import unittest
import urllib.request


def guild():
    return {
        "PlayerList": [
            {"unitId": uid, "level": 100, "rarity": 3, "rank": 10,
             "skillLevel": [100] * 4, "equipLevel": [0] * 6}
            for uid in (105801, 104901, 103401, 109801, 100201)
        ],
        "GuildEnemyList": [401812401],
        "IsGuildBattle": True,
        "ToMaxUnitAttr": False,
        "BattleTime": 90,
        "CalcStats": 1919,
        "Settings": {"UseFixedRandomSeed": True, "RandomSeed": 666},
    }


class EnhancementIsolationTests(unittest.TestCase):
    url = None

    def post(self, batch):
        request = urllib.request.Request(self.url + "/simulate", json.dumps(batch).encode(),
                                         {"Content-Type": "application/json"})
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(request, timeout=150) as response:
            rows = json.load(response)
        self.assertEqual(len(rows), len(batch))
        return rows

    def simulate(self, batch):
        rows = self.post(batch)
        for row in rows:
            self.assertTrue(row["Success"], row.get("Message"))
        return rows

    def test_response_describes_this_battle_after_a_failed_request(self):
        if not self.url:
            self.skipTest("需指定本地服务")
        configured = dict(guild(), TalentSkillLevels={1: 7}, TalentSkillNodeLevels={638: 5},
                          MasterSkillNodeLevels={108: 1})
        plain = guild()
        baseline, boosted = self.simulate([plain, configured])
        self.assertEqual((baseline["TalentSkill"], baseline["TeamSkill"]), ("无", "无"))
        self.assertNotEqual(boosted["TalentLevel"], baseline["TalentLevel"])
        self.assertNotEqual(boosted["TalentSkill"], "无")
        self.assertEqual(boosted["TeamSkill"], "第108个")
        self.assertNotEqual(boosted["Stats"]["TotalDamage"], baseline["Stats"]["TotalDamage"])
        failed = dict(configured, PlayerList=[{"unitId": -1}])
        self.assertFalse(self.post([failed])[0]["Success"])
        self.assertEqual(self.simulate([configured, plain]), [boosted, baseline])

    def test_omitted_empty_and_sparse_enhancements_do_not_inherit(self):
        if not self.url:
            self.skipTest("需指定本地服务")
        path = Path(__file__).with_name("fixtures") / "repeatcount-arena.json"
        arena = dict(json.loads(path.read_text(encoding="utf-8"))[0], RepeatCount=1)
        empty = dict(guild(), TalentSkillLevels={}, TalentSkillNodeLevels={}, MasterSkillNodeLevels={})
        sparse = dict(guild(), TalentSkillLevels={2: 5}, TalentSkillNodeLevels={1: 1})
        explicit = dict(sparse, TalentSkillLevels={1: 0, 2: 5, 3: 0, 4: 0, 5: 0}, MasterSkillNodeLevels={})
        base, partial = self.simulate([empty, explicit])
        self.assertTrue(base["Stats"]["HitTraceEvents"])
        keys = ("CurrentSeed", "BattleFrames", "Result", "TalentLevel", "TalentSkill", "TeamSkill", "Stats")

        def compare(pair):
            q, expected = pair
            after = self.simulate([arena, q])[1]
            for field in keys:
                self.assertTrue(after[field] == expected[field], f"previous arena leaked into {field}")

        cases = [(guild(), base), (empty, base), (sparse, partial)]
        for case in cases:
            compare(case)
        with ThreadPoolExecutor(max_workers=4) as pool:
            list(pool.map(compare, cases * 2))


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1].startswith("http"):
        EnhancementIsolationTests.url = sys.argv.pop(1).rstrip("/")
    unittest.main()
