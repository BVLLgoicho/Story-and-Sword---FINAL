using UnityEngine;

[CreateAssetMenu(menuName = "Story and Sword/Dialogue")]
public class DialogueData : ScriptableObject
{
    public string speakerName;
    [TextArea(2, 5)] public string[] lines;
    public QuestData questToGive;
    public string loadSceneOnEnd;
}
