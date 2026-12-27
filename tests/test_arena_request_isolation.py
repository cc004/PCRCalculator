"""在新启动的本地服务上执行 python tests/test_arena_request_isolation.py http://127.0.0.1:8080。

先在单 worker 下复现前序请求的影响，再用多 worker 验证并发。两次均核对启动日志中的“使用线程数”。
/simulate 使用 ApiController 的 ThreadController。回退到 Environment.ProcessorCount 的平台
可在启动前设置 DOTNET_PROCESSOR_COUNT=1。Windows 原生处理器计数成功时不受此变量限制。
需要含 760101001（后排 Boss）及下列角色的数据库和资源。
"""

from concurrent.futures import ThreadPoolExecutor
import json
import sys
import unittest
import urllib.request


def battle(players, *, boss=False):
    request = {
        "IsGuildBattle": boss,
        "IsAutoMode": True,
        "ToMaxUnitAttr": True,
        "BattleTime": 45,
        "CalcStats": 1919,
        "Settings": {"UseFixedRandomSeed": True, "RandomSeed": 8128},
        "PlayerList": [{"unitId": uid} for uid in players],
    }
    if boss:
        request["GuildEnemyList"] = [760101001]
    else:
        request["EnemyList"] = [
            {"unitId": uid} for uid in (105801, 100201, 100701, 101501, 101801)
        ]
    return request


class ArenaIsolationTests(unittest.TestCase):
    url = None

    def simulate(self, *requests):
        req = urllib.request.Request(
            self.url + "/simulate", json.dumps(requests).encode(),
            {"Content-Type": "application/json"},
        )
        with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(req, timeout=180) as response:
            results = json.load(response)
        self.assertEqual(len(results), len(requests))
        for result in results:
            self.assertTrue(result["Success"], result.get("Message"))
            self.assertEqual(result["CurrentSeed"], 8128)
        return results

    def test_rear_boss_does_not_reserve_next_arena_slot(self):
        if not self.url:
            self.skipTest("需指定运行中的本地服务")
        arenas = [battle([uid, 105801, 100201, 100701, 101801])
                  for uid in (100401, 100801, 101001, 105501, 118601)]
        boss = battle([135501, 130201, 134701, 129701, 136001], boss=True)
        baseline = self.simulate(*arenas)
        self.assertTrue(all(r["Stats"]["SkillExecEvents"] for r in baseline))
        boss_result, = self.simulate(boss)
        self.assertEqual(boss_result["EnemyList"][0]["unitId"], 309805)

        def compare(index):
            # Reuse the worker in a single-worker run. Multi-worker runs interleave
            # requests in both orders and also check the response array order.
            pair = (boss, arenas[index]) if index % 2 == 0 else (arenas[index], boss)
            responses = self.simulate(*pair)
            result = responses[1 if index % 2 == 0 else 0]
            expected = baseline[index]
            for field in ("Result", "BattleFrames", "Stats"):
                self.assertTrue(result[field] == expected[field],
                                f"arena {index} differs in {field} after a rear boss")

        for index in reversed(range(len(arenas))):
            compare(index)
        with ThreadPoolExecutor(max_workers=4) as pool:
            list(pool.map(compare, range(len(arenas))))


if __name__ == "__main__":
    ArenaIsolationTests.url = sys.argv.pop(1).rstrip("/") if len(sys.argv) > 1 else "http://127.0.0.1:8080"
    unittest.main()
