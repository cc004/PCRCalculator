"""在 JP 10067000 回放配置下验证共享骨骼、塔 777 召唤及多部位普攻。"""
import json
import sys
import unittest
import urllib.request


def make_request(wave, enemies):
    return {
        "IsGuildBattle": True, "BattleTime": 90, "CalcStats": 1919, "IsAutoMode": True,
        "Settings": {"UseFixedRandomSeed": True, "RandomSeed": 666},
        "ToMaxUnitAttr": False, "WaveGroupId": wave, "GuildEnemyList": enemies,
        "TalentSkillLevels": {i: 0 for i in range(1, 6)},
        "TalentSkillNodeLevels": {}, "MasterSkillNodeLevels": {}, "RoleMastery": {},
        "PlayerList": [
            {"unitId": uid, "level": 364, "rank": 39, "rarity": 5, "equipLevel": [5] * 6,
             "skillLevel": [364] * 4} for uid in (135501, 130201, 134701, 129701, 136001)
        ]
    }


class CurrentEnemyTests(unittest.TestCase):
    url = None

    def test_enemy_hp_snapshots(self):
        if not self.url:
            self.skipTest("需要本机模拟服务")
        boss = 401812101
        repeated = make_request(0, [boss, boss])
        repeated.update(BattleTime=12, RepeatCount=2, BossHpByEnemyId={boss: 2_000_000_000},
                        ToMaxUnitAttr=True, IsSkipping=True, CalcStats=0)
        tower = make_request(715707771, [710077703, 710077701, 710077704, 710077702, 710077705])
        tower.update(BattleTime=2, CalcStats=0, BossHpByEnemyId={710077703: 345678, 710077701: 0})
        post = urllib.request.Request(self.url + "/simulate", json.dumps([repeated, tower]).encode(),
                                      {"Content-Type": "application/json"})
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(post, timeout=180) as req:
            group, single = json.load(req)
        self.assertTrue(group["Success"], group.get("Message"))
        self.assertTrue(single["Success"], single.get("Message"))
        self.assertEqual(len(group["ValidationList"]), 2)
        self.assertEqual(group["Validation"], group["ValidationList"][0])
        for info in group["ValidationList"]:
            self.assertTrue(info["Checked"] and info["Ok"] and info["RequestFixedSeed"])
            self.assertEqual(info["CurrentSeed"], info["RequestSeed"])
            left, right = info["EnemyHpSnapshots"]
            self.assertEqual([left["Slot"], right["Slot"]], [0, 1])
            self.assertEqual([left["EnemyId"], right["EnemyId"]], [boss, boss])
            self.assertNotEqual(left["FinalHp"], right["FinalHp"])
        info = single["Validation"]
        self.assertEqual(info["MainInitialCurrentHp"], 345678)
        self.assertEqual(len(info["EnemyHpSnapshots"]), 5)
        dead = next(hp for hp in info["EnemyHpSnapshots"] if hp["EnemyId"] == 710077701)
        self.assertTrue(dead["IsDead"])
        self.assertEqual((dead["InitialCurrentHp"], dead["FinalHp"]), (0, 0))
        self.assertGreater(dead["InitialMaxHp"], 0)

    def test_summon_spine_and_body(self):
        if not self.url:
            self.skipTest("需要本机模拟服务")
        requests = [
            make_request(715707771, [710077703, 710077701, 710077704, 710077702, 710077705]),
            make_request(750000041, [750000401]),
            make_request(74007403, [550107341]),
        ]
        post = urllib.request.Request(self.url + "/simulate", json.dumps(requests).encode(),
                                      {"Content-Type": "application/json"})
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(post, timeout=180) as req:
            results = json.load(req)
        self.assertEqual(len(results), len(requests))
        for row, (actor, skill) in zip(results, [(201600, 2016001), (308409, None), (321400, 1)]):
            with self.subTest(actor=actor):
                self.assertTrue(row["Success"], row.get("Message"))
                self.assertEqual(row["CurrentSeed"], 666)
                self.assertTrue(any(e["UnitId"] == actor and (skill is None or e["SkillId"] == skill)
                                    for e in row["Stats"]["SkillExecEvents"]))


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1].startswith("http"):
        CurrentEnemyTests.url = sys.argv.pop(1).rstrip("/")
    unittest.main()
