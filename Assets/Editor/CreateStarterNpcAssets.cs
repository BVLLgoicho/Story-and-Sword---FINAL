using UnityEngine;
using UnityEditor;

public static class CreateStarterNpcAssets
{
    public static void Create()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Data/Quests");
        EnsureFolder("Assets/Data/Dialogues");

        // ── Quests ────────────────────────────────────────────────────────────

        var q1 = MakeQuest(
            "Assets/Data/Quests/CleansingTheWilderness.asset",
            "Cleansing the Wilderness",
            "Clear the dangerous creatures that have overrun the wilderness.",
            new KillObjective { label = "Bears",   targetEntityIds = new[] { "Bear"   }, requiredKills = 5  },
            new KillObjective { label = "Spiders",  targetEntityIds = new[] { "Spider" }, requiredKills = 10 },
            new KillObjective { label = "Snakes",   targetEntityIds = new[] { "Snake"  }, requiredKills = 10 }
        );

        var q2 = MakeQuest(
            "Assets/Data/Quests/CleansingTheCave.asset",
            "Cleansing the Cave",
            "Drive the goblin warband out of the cave to the north.",
            new KillObjective { label = "Torch Goblins",   targetEntityIds = new[] { "TorchGoblin" }, requiredKills = 10 },
            new KillObjective { label = "Caster Goblins",  targetEntityIds = new[] { "Shaman"      }, requiredKills = 10 },
            new KillObjective { label = "Goblin Spearmen", targetEntityIds = new[] { "SpearGoblin" }, requiredKills = 10 }
        );

        var q3 = MakeQuest(
            "Assets/Data/Quests/KillTheTroll.asset",
            "Kill the Troll",
            "Slay the ancient troll that has terrorized these lands.",
            new KillObjective { label = "The Troll", targetEntityIds = new[] { "TrollBoss" }, requiredKills = 1 }
        );

        // ── Dialogues: Quest 1 ────────────────────────────────────────────────

        MakeDialogue("Assets/Data/Dialogues/Q1_Give.asset", "Village Elder", q1,
            "Traveler, our lands are in danger.",
            "Bears have mauled our farmers, spiders have taken the trails, and snakes lurk everywhere. Our people can barely leave the village.",
            "I need someone strong enough to thin their numbers.",
            "Kill five bears, ten spiders, and ten snakes. Give our people back their freedom.",
            "Return to me when it is done."
        );

        MakeDialogue("Assets/Data/Dialogues/Q1_Active.asset", "Village Elder", null,
            "You haven't finished yet?",
            "Five bears, ten spiders, ten snakes. The wilds won't cleanse themselves.",
            "Come back when the deed is done."
        );

        // ── Dialogues: Quest 2 ────────────────────────────────────────────────

        MakeDialogue("Assets/Data/Dialogues/Q2_Give.asset", "Village Elder", q2,
            "You've done well, traveler. But our troubles are not over.",
            "The cave to the north has become a goblin stronghold. Torch-wielders, cursed casters, and armoured spearmen.",
            "They grow bolder every day. Soon they will march on us.",
            "Drive them out. Ten of each — the torch-wielders, the casters, the spearmen.",
            "I am counting on you."
        );

        MakeDialogue("Assets/Data/Dialogues/Q2_Active.asset", "Village Elder", null,
            "The cave is still overrun?",
            "Ten torch goblins, ten casters, ten spearmen. Nearly done, I hope.",
            "Return to me when it is clear."
        );

        // ── Dialogues: Quest 3 ────────────────────────────────────────────────

        MakeDialogue("Assets/Data/Dialogues/Q3_Give.asset", "Village Elder", q3,
            "You have done what I thought impossible. But there is one last shadow over our land.",
            "A troll. Ancient and monstrous. It has killed every warrior we have sent against it.",
            "I will not lie to you — this is the most dangerous thing I have asked of you.",
            "If you are willing... find it, and slay it.",
            "End this nightmare for good."
        );

        MakeDialogue("Assets/Data/Dialogues/Q3_Active.asset", "Village Elder", null,
            "The troll still lives?",
            "You are still standing, which is more than most who faced it.",
            "Finish it. We will celebrate when you return."
        );

        // ── Dialogue: All Done ────────────────────────────────────────────────

        MakeDialogue("Assets/Data/Dialogues/AllDone.asset", "Village Elder", null,
            "It is dead. You actually did it.",
            "Our village is safe. The wilderness, the cave, the troll — all of it gone because of you.",
            "Words cannot repay what you have done for us.",
            "You will always have a home here, hero. Always."
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "[Story and Sword] Created all quest and dialogue assets.\n" +
            "NpcController chain setup (drag assets into Inspector):\n" +
            "  Entry 0: unlockedAfter=none,  dialogue=Q1_Give,  inProgress=Q1_Active\n" +
            "  Entry 1: unlockedAfter=Q1,    dialogue=Q2_Give,  inProgress=Q2_Active\n" +
            "  Entry 2: unlockedAfter=Q2,    dialogue=Q3_Give,  inProgress=Q3_Active\n" +
            "  Entry 3: unlockedAfter=Q3,    dialogue=AllDone,  inProgress=(none)"
        );

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = q1;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static QuestData MakeQuest(string path, string questName, string description, params KillObjective[] objectives)
    {
        var existing = AssetDatabase.LoadAssetAtPath<QuestData>(path);
        if (existing != null) return existing;
        var q = ScriptableObject.CreateInstance<QuestData>();
        q.questName   = questName;
        q.description = description;
        q.objectives  = objectives;
        AssetDatabase.CreateAsset(q, path);
        return q;
    }

    static void MakeDialogue(string path, string speaker, QuestData quest, params string[] lines)
    {
        if (AssetDatabase.LoadAssetAtPath<DialogueData>(path) != null) return;
        var d = ScriptableObject.CreateInstance<DialogueData>();
        d.speakerName = speaker;
        d.lines       = lines;
        d.questToGive = quest;
        AssetDatabase.CreateAsset(d, path);
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
