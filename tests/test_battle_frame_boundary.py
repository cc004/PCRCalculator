"""公开服务端帧边界回归，使用 JP 10067000 的第 1095 期资源。

python3 tests/test_battle_frame_boundary.py http://127.0.0.1:8080
"""

import json
import sys
import unittest
import urllib.request


TEAM = (135501, 130201, 134701, 129701, 136001)
BOSS = 401812101


def request(seconds, *, guild=True):
    return {
        "BattleTime": seconds,
        "IsGuildBattle": guild,
        "IsAutoMode": False,
        "IsSetMode": False,
        "IsSemanMode": False,
        "ToMaxUnitAttr": True,
        "IsSkipping": True,
        "CalcStats": 3,
        "Settings": {"UseFixedRandomSeed": True, "RandomSeed": 137},
        "PlayerList": [{"unitId": unit_id} for unit_id in TEAM],
        "GuildEnemyList": [BOSS] if guild else [],
        "EnemyList": [] if guild else [{"unitId": unit_id} for unit_id in TEAM],
        "BossHpByEnemyId": {BOSS: 2_000_000_000} if guild else None,
    }


class BattleFrameBoundaryTests(unittest.TestCase):
    url = None

    def simulate(self, *cases):
        if not self.url:
            self.skipTest("需指定本地服务")
        payload = urllib.request.Request(self.url + "/simulate", json.dumps(cases).encode(),
                                         {"Content-Type": "application/json"})
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        with opener.open(payload, timeout=90) as response:
            rows = json.load(response)
        self.assertEqual(len(rows), len(cases))
        for row in rows:
            self.assertTrue(row["Success"], row.get("Message"))
        return rows

    def test_fractional_ub_order_on_the_last_executable_frame(self):
        cases = []
        for seconds, last in ((51, 3060), (90, 5399)):
            case = request(seconds)
            case["UBExecTimeList"] = [[last], [last + 0.001], [last + 1], [], [], []]
            case["ActionProgressFrames"] = [last - 1, last, last + 1]
            cases.append(case)

        for last, row in zip((3060, 5399), self.simulate(*cases)):
            with self.subTest(last=last):
                self.assertEqual(row["Result"], 2)
                self.assertEqual(row["BattleFrames"], last)
                self.assertEqual(row["Stats"]["UBTime"], [[last], [last + 0.001], [], [], []])
                self.assertEqual(row["Stats"]["ActionProgress"]["Frames"], [last - 1, last])

    def test_arena_sampling_uses_its_own_clock(self):
        case = request(1, guild=False)
        case.update(CalcStats=0, ActionProgressFrames=[59, 60, 61])
        row, = self.simulate(case)
        self.assertGreater(row["BattleFrames"], 61)
        self.assertEqual(row["Stats"]["ActionProgress"]["Frames"], [59, 60, 61])


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1].startswith("http"):
        BattleFrameBoundaryTests.url = sys.argv.pop(1).rstrip("/")
    unittest.main()
