"""国服 202612301934，角色和日服 Boss 10067500。
用 useJP=false 检查有连结 Rank 表但缺少奖励时的自动满练度，useJP=true 对照无连结表的主库。
日服角色与 Boss 同为 10071920 且 useJP=true 时，在服务地址后加 --jp-10071920 检查实际解锁边界。
环奈原用例使用国服 202612111840、角色 10067700、Boss 10067000。
"""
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
    jp_10071920 = False

    def simulate(self, players, maximum=False, ally=None, enemy=None):
        if not self.url:
            self.skipTest("需要本机模拟服务")
        requests = [
            dict(IsGuildBattle=False, IsAutoMode=False, ToMaxUnitAttr=maximum, BattleTime=90,
                 CalcStats=1919, RepeatCount=1, Settings=dict(UseFixedRandomSeed=True, RandomSeed=666),
                 PlayerList=[unit] if ally is None else [unit, ally],
                 EnemyList=[enemy if enemy is not None else member(100101)])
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
        players = [member(105701, star) for star in [5, 6, 3, 6, 5]]
        players.extend(dict(member(105701, star), uniqueEqPlus=True) for star in [3, 5])
        for unit, row in zip(players, self.simulate(players)):
            with self.subTest(rarity=unit["rarity"], specialized=unit.get("uniqueEqPlus", False)):
                skills = [e["SkillId"] for e in row["Stats"]["SkillExecEvents"] if e["UnitId"] == 105701]
                expected = 1703012 if unit["rarity"] == 6 else 1057022 if unit.get("uniqueEqPlus") else 1057012
                self.assertEqual(skills[:1], [expected])

    def test_djeeta_opening_and_tp(self):
        # Leave enough HP on the enemy for both TP actions and the next skill.
        # The unarmed six-star is a simulator input. Conversion still selects the evolved slot.
        players = [dict(member(105701, 6, 32), level=300, skillLevel=[300] * 4,
                        uniqueEqLv=level, uniqueEqPlus=plus)
                   for level, plus in [(-1, False), (1, False), (1, True)]]
        ally = dict(member(100101, 5, 28), level=260, skillLevel=[260] * 4)
        for first, row in zip([1703012, 1703012, 1703022], self.simulate(players, ally=ally)):
            weapon = next(u["uniqueEqLv"] for u in row["PlayerList"] if u["unitId"] == 105701)
            with self.subTest(first=first, weapon=weapon):
                stats = row["Stats"]
                skills = [e for e in stats["SkillExecEvents"] if e["UnitId"] == 105701]
                self.assertEqual([e["SkillId"] for e in skills[:2]], [first, 1703003])
                start = skills[0]["StartFrame"]
                hits = [e["Frame"] - start for e in stats["HitTraceEvents"] if e["SkillId"] == first]
                self.assertEqual(hits[:4], [18, 66, 95, 115])
                tp = [(e["Frame"] - start, e["TargetUnitId"]) for e in stats["TpChangeEvents"]
                      if e["SkillId"] == first and e["SetEnergyTypeName"] == "BY_CHANGE_ENERGY"]
                targets = [105701, 100101] if first == 1703012 else [100101, 105701]
                self.assertEqual(tp[:2], [(119, targets[0]), (120, targets[1])])

    def test_djeeta_charge_before_conversion(self):
        for star, row in zip((3, 5), self.simulate([member(105701, star) for star in (3, 5)])):
            with self.subTest(star=star):
                stats = row["Stats"]
                first = next(e for e in stats["SkillExecEvents"] if e["UnitId"] == 105701)
                self.assertEqual(first["SkillId"], 1057012)
                tp = [e["Frame"] - first["StartFrame"] for e in stats["TpChangeEvents"]
                      if e["SkillId"] == 1057012 and e["TargetUnitId"] == 105701 and
                      e["SetEnergyTypeName"] == "BY_CHANGE_ENERGY"]
                self.assertEqual(tp[:2], [62, 63])

    def test_max_training_uses_released_bonuses(self):
        # Choose the expected fixture explicitly. In CN 202612301934 and JP 10067500
        # a rank number alone grants neither the extra five levels nor specialization.
        ranks = (5, 6, 8, 9, 15)
        actors = (105701, 100101, 100301) if self.jp_10071920 else (105701,)
        for uid in actors:
            players = [dict(member(uid), connectRankLimit=rank) for rank in ranks]
            for rank, row in zip(ranks, self.simulate(players, maximum=True)):
                with self.subTest(unit=uid, rank=rank):
                    unit = row["PlayerList"][0]
                    self.assertEqual(unit["connectRank"], rank)
                    specialized = self.jp_10071920 and uid != 100301 and rank >= 6
                    self.assertEqual(unit["uniqueEqPlus"], specialized)
                    if self.jp_10071920:
                        self.assertEqual(unit["level"], 415 if rank >= 9 else 410)
                    else:
                        self.assertIn(unit["level"], (374, 377))
                    self.assertEqual(unit["skillLevel"], [unit["level"]] * 4)
                    if uid == 105701:
                        first = next(e for e in row["Stats"]["SkillExecEvents"] if e["UnitId"] == uid)
                        self.assertEqual(first["SkillId"], 1703022 if specialized else 1703012)

    def test_kanna_battle_prefab_and_motion(self):
        # JP 170101 is six-star Djeeta. A CN skill ID alone does not fix the animation or hit count.
        enemy = dict(member(100101, rank=35), level=300, skillLevel=[300] * 4)
        row, = self.simulate([member(170101)], enemy=enemy)
        stats = row["Stats"]
        skills = [e for e in stats["SkillExecEvents"] if e["UnitId"] == 170101]
        self.assertEqual([e["SkillId"] for e in skills[:3]], [1701003, 1701002, 1])
        start = skills[1]["StartFrame"]
        hits = [e["Frame"] - start for e in stats["HitTraceEvents"]
                if e["SourceUnitId"] == 170101 and e["ActionId"] == 170100202
                and start <= e["Frame"] < skills[2]["StartFrame"]]
        opening = skills[0]["StartFrame"]
        buffs = [(e["ActionId"], e["StartFrame"] - opening) for e in stats["BuffDebuffEvents"]
                 if e["SourceUnitId"] == 170101 and e["SkillId"] == 1701003 and e["StartFrame"] < start]
        with self.subTest(skill=1701003):
            self.assertCountEqual(buffs, [(170100301, 1), (170100302, 56), (170100303, 56)])
        with self.subTest(skill=1701002):
            self.assertEqual(hits, [55])
        self.assertEqual(start - opening, 228)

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
    if "--jp-10071920" in sys.argv:
        UnitConversionTests.jp_10071920 = True
        sys.argv.remove("--jp-10071920")
    unittest.main()
