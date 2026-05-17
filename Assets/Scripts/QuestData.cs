using UnityEngine;

[System.Serializable]
public class KillObjective
{
    public string label;
    public string[] targetEntityIds;
    public int requiredKills;
}

[CreateAssetMenu(menuName = "Story and Sword/Quest")]
public class QuestData : ScriptableObject
{
    public string questName;
    [TextArea(2, 4)] public string description;
    public KillObjective[] objectives;
}
