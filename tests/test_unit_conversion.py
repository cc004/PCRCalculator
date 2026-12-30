"""角色 10067700、Boss 10067000、国服 202612111840，useJP=true。"""
import json
import sys
import unittest
import urllib.request


def member(uid, rarity=5, rank=39):
    return dict(unitId=uid, level=364, rarity=rarity, rank=rank, skillLevel=[364] * 4,
                equipLevel=[-1] * 6, uniqueEqLv=1 if uid == 105701 else -1,
                uniqueEq2Lv=-1, love=0)


class UnitConversionTests(unittest.TestCase):
    url = None

    def simulate(self, players, maximum=False):
        if not self.url:
            self.skipTest("需要本机模拟服务")
        requests = [
            dict(IsGuildBattle=False, IsAutoMode=False, ToMaxUnitAttr=maximum, BattleTime=90,
                 CalcStats=1919, RepeatCount=1, Settings=dict(UseFixedRandomSeed=True, RandomSeed=666),
                 PlayerList=[unit], EnemyList=[member(100101)])
            for unit in players
        ]
        post = urllib.request.Request(self.url + "/simulate", json.dumps(requests).encode(),
                                      {"Content-Type": "application/json"})
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(post, timeout=180) as response:
            results = json.load(response)
        self.assertEqual(len(results), len(players))
        for row in results:
            self.assertTrue(row["Success"], row.get("Message"))
        return results

    def test_djeeta_rarity(self):
        stars = [5, 6, 3, 6, 5]
        results = self.simulate([member(105701, star) for star in stars])
        for star, row in zip(stars, results):
            with self.subTest(rarity=star):
                skills = [e["SkillId"] for e in row["Stats"]["SkillExecEvents"] if e["UnitId"] == 105701]
                self.assertEqual(skills[:1], [1703012] if star == 6 else [1057012])

    def test_kanna_bonds(self):
        players = [dict(member(uid), playLoveDic={"170101": 4, "170201": 5})
                   for uid in (170101, 170201)]
        for maximum in [True, False]:
            for row in self.simulate(players, maximum):
                unit = row["PlayerList"][0]
                with self.subTest(unit=unit["unitId"], maximum=maximum):
                    levels = unit["playLoveDic"]
                    self.assertEqual([levels["170101"], levels["170201"]], [8, 8] if maximum else [4, 5])

    def test_kanna_pattern_and_promotion(self):
        for uid, opening in [(170101, [1701003, 1701002]), (170201, [1702003, 1702002])]:
            results = self.simulate([member(uid, rank=rank) for rank in [37, 38, 39]])
            gains = []
            for rank, row in enumerate(results, 37):
                with self.subTest(unit=uid, rank=rank):
                    skills = [e["SkillId"] for e in row["Stats"]["SkillExecEvents"] if e["UnitId"] == uid]
                    self.assertEqual(skills[:2], opening)
                tp = next(e for e in row["Stats"]["TpChangeEvents"]
                          if e["TargetUnitId"] == uid and e["SetEnergyTypeName"] == "BY_ATK")
                gains.append(tp["EnergyAfter"] - tp["EnergyBefore"])
            # Both Rank 38 and 39 rows grant +10 TP boost on a 90 TP action.
            for rank, value in enumerate(gains[1:], 38):
                with self.subTest(unit=uid, rank=rank):
                    self.assertAlmostEqual(value - gains[0], 9, places=3)


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1].startswith("http"):
        UnitConversionTests.url = sys.argv.pop(1).rstrip("/")
    unittest.main()
