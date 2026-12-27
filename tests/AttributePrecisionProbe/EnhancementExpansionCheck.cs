using System;
using System.Collections.Generic;
using System.Linq;
using Elements;
using PCRCaculator;

public static class EnhancementExpansionCheck
{
    private static readonly Dictionary<int, int[]> Levels = new Dictionary<int, int[]>
    {
        [70] = new[] { 6, 0, 7 }, [10] = new[] { 1 }, [40] = new[] { 3, -1, 5 }
    };

    private static TalentSkillNode Node(int id, int page, params int[] parents) =>
        new TalentSkillNode(id, page, 0, 0, new List<int>(parents), Levels, 0, 0, "");

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        var nodes = new Dictionary<int, TalentSkillNode>
        {
            [1] = Node(1, 1), [2] = Node(2, 2), [3] = Node(3, 2, 2),
            [4] = Node(4, 2, 2, 3, 3), [5] = Node(5, 3)
        };
        var request = new Dictionary<int, int> { [4] = 2, [2] = 1, [999] = 1, [5] = 0 };
        var result = TeamEnhanceParameter.ExpandTalentSkillLevels(request, nodes);
        Check(result[1] == 3 && result[2] == 3 && result[3] == 3 && result[4] == 2 && result[5] == 0,
            "page boundaries, shared prerequisites and repeated links");
        result[2] = -1;
        Check(TeamEnhanceParameter.ExpandTalentSkillLevels(request, nodes)[2] == 3 &&
              request[2] == 1 && TeamEnhanceParameter.ExpandTalentSkillLevels(null, nodes).Count == 0,
            "selections are independent");

        // The first same-page edit reaches a later page through a parent link.
        // The second edit must restore the later page to zero.
        nodes[2] = Node(2, 2, 5);
        nodes[3] = Node(3, 2);
        result = TeamEnhanceParameter.ExpandTalentSkillLevels(
            new Dictionary<int, int> { [2] = 1, [3] = 1 }, nodes);
        Check(result[5] == 0 && result[2] == 1 && result[3] == 1, "cross-page dependencies");

        var team = new Dictionary<int, TeamSkillNode>
        {
            [1] = new TeamSkillNode(1, 0, 0, 0, Levels, 0, 0, 0, ""),
            [2] = new TeamSkillNode(2, 0, 0, 1, Levels, 0, 0, 0, ""),
            [3] = new TeamSkillNode(3, 0, 0, 2, Levels, 0, 0, 0, "")
        };
        var selected = TeamEnhanceParameter.ExpandTeamSkillLevels(new Dictionary<int, int> { [2] = 2 }, team);
        Check(selected[1] == 3 && selected[2] == 2 && selected[3] == 0, "team ancestors and descendants");
        team[1].pre_node_id = 2;
        selected = TeamEnhanceParameter.ExpandTeamSkillLevels(new Dictionary<int, int> { [1] = 2 }, team);
        Check(selected.Count == 3 && selected.Values.All(x => x == 0), "cycle terminates with original overwrite order");

        var data = new TeamEnhanceParameter();
        var levels = new Dictionary<int, int> { [1] = 3, [2] = 1, [3] = 2, [4] = 4, [5] = 0 };
        var expected = new[] { 6, 7, 1, 3, 5 };
        Check(data.GetActivatedEnhanceIds(levels, nodes).SequenceEqual(expected) &&
              data.GetActivatedEnhanceIds(levels, team).SequenceEqual(expected),
            "level is ordinal among sparse IDs, preserve effect order and ignore invalid levels");
    }
}
