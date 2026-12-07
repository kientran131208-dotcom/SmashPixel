using UnityEditor;

namespace SmashPixel.Editor
{
    public static class PlayPreview
    {
        [MenuItem("SmashPixel/Prototype/Play Expanded Stage")]
        public static void Open()
        {
            BattleMenuBuilder.Open();
            EditorApplication.delayCall += () =>
            {
                EditorApplication.isPlaying = true;
                EditorApplication.ExecuteMenuItem("Window/General/Game");
            };
        }
    }
}
