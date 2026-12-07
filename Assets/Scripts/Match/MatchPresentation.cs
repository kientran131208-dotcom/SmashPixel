using UnityEngine;

namespace SmashPixel
{
    public sealed class MatchPresentation : MonoBehaviour
    {
        [SerializeField] private Sprite deathSprite;
        [SerializeField] private Material deathMaterial;
        [SerializeField] private Texture2D p1Background, p2Background;
        [SerializeField] private Sprite mario, link;
        public bool Ready => deathSprite != null && deathMaterial != null && p1Background != null &&
            p2Background != null && mario != null && link != null;
        public void Configure(Sprite death, Material material, Texture2D first, Texture2D second,
            Sprite marioPose, Sprite linkPose)
        { deathSprite = death; deathMaterial = material; p1Background = first; p2Background = second; mario = marioPose; link = linkPose; }
        public void ShowKO(Vector2 position)
        {
            if (!Ready || Camera.main == null) return;
            var camera = Camera.main;
            Vector3 view = camera.WorldToViewportPoint(position);
            view.x = Mathf.Clamp(view.x, 0.12f, 0.88f);
            view.y = Mathf.Clamp(view.y, 0.18f, 0.88f);
            view.z = -camera.transform.position.z;
            var effect = new GameObject("KO Burst", typeof(SpriteRenderer));
            effect.transform.position = camera.ViewportToWorldPoint(view);
            var renderer = effect.GetComponent<SpriteRenderer>();
            renderer.sprite = deathSprite;
            renderer.sharedMaterial = deathMaterial;
            renderer.sortingOrder = 100;
            effect.AddComponent<KoBurst>();
        }
        public void ClearEffects()
        {
            foreach (var effect in FindObjectsByType<KoBurst>(FindObjectsSortMode.None))
            { effect.gameObject.SetActive(false); Destroy(effect.gameObject); }
        }
        private int Character(int player)
        {
            foreach (var fighter in FindObjectsByType<FighterCombat>(FindObjectsSortMode.None))
                if (fighter.PlayerIndex == player) return fighter.CharacterIndex;
            return player;
        }
        private string CharacterName(int player) => Character(player) == 0 ? "MARIO" : "LINK";
        private void Fighter(Rect area, int player, float elapsed = 0, bool won = false)
        {
            int character = Character(player);
            Sprite sprite = character == 0 ? mario : link;
            Rect crop = character == 0 ? new Rect(85, 24, 24, 38) : new Rect(77, 24, 38, 57);
            if (character == 0)
            {
                var fighter = System.Array.Find(FindObjectsByType<FighterCombat>(FindObjectsSortMode.None), f => f.PlayerIndex == player);
                var animation = fighter?.MarioArt?.Find(won ? "wn" : "win");
                if (animation != null) { sprite = animation.Pose(Mathf.Clamp01(elapsed * .8f)); crop = animation.crop; }
            }
            if (character == 1)
            {
                var fighter = System.Array.Find(FindObjectsByType<FighterCombat>(FindObjectsSortMode.None), f => f.PlayerIndex == player);
                var animation = fighter?.LinkSkills?.Library?.Find(won ? "win" : "lose");
                if (animation != null)
                {
                    sprite = animation.Pose(Mathf.Repeat(elapsed * .8f, 1));
                    crop = animation.crop;
                }
            }
            Rect uv = new Rect((sprite.rect.x + crop.x) / sprite.texture.width,
                (sprite.rect.y + crop.y) / sprite.texture.height,
                crop.width / sprite.texture.width, crop.height / sprite.texture.height);
            float width = area.height * crop.width / crop.height;
            GUI.DrawTextureWithTexCoords(new Rect(area.center.x - width / 2, area.y, width, area.height), sprite.texture, uv);
        }
        public bool DrawResults(int winner, float elapsed)
        {
            if (elapsed < 0.7f)
            {
                GUI.color = new Color(0, 0, 0, 0.35f);
                GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, 260, 1280, 160), "GAME OVER",
                    new GUIStyle(GUI.skin.label) { fontSize = 100, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter });
                return false;
            }
            if (!Ready || winner < 0)
            {
                GUI.color = new Color(0.02f, 0.03f, 0.08f, 0.96f);
                GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, 200, 1280, 100), "DRAW",
                    new GUIStyle(GUI.skin.label) { fontSize = 72, alignment = TextAnchor.MiddleCenter });
                if (Ready) { Fighter(new Rect(290, 330, 200, 220), 0); Fighter(new Rect(790, 330, 200, 220), 1); }
            }
            else
            {
                Texture2D background = winner == 0 ? p1Background : p2Background;
                // Use supplied results artwork, excluding the editor border.
                GUI.DrawTextureWithTexCoords(new Rect(0, 0, 1280, 720), background,
                    new Rect(0.02f, 0.02f, 0.96f, 0.96f));
                Fighter(new Rect(610, 150, 450, 450), winner, elapsed, true);
                Fighter(new Rect(165, 490, 220, 145), 1 - winner, elapsed, false);
                GUI.Label(new Rect(500, 65, 740, 80), CharacterName(winner) + " WINS!",
                    new GUIStyle(GUI.skin.box) { fontSize = 46, fontStyle = FontStyle.Bold });
                GUI.Label(new Rect(140, 645, 320, 35), "2  •  " + CharacterName(1 - winner),
                    new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold });
            }
            return GUI.Button(new Rect(925, 650, 300, 48), "PLAY AGAIN  [R]");
        }
    }
}
