using UnityEngine;

namespace MangGameQA.Platformer
{
    internal sealed class M1Hud
    {
        internal enum Action { None, OpenReview, Resume, Submit, Unconfirmed, RestartInspection }

        private const string GameTitle = "슈퍼 머쉬룸 브라더스";
        private static readonly Color Cream = new Color(1f, 0.94f, 0.75f);
        private static readonly Color White = new Color(0.94f, 0.94f, 0.88f);
        private static readonly Color Gold = new Color(0.94f, 0.66f, 0.31f);
        private static readonly Color Navy = new Color(0.07f, 0.105f, 0.15f, 0.96f);

        private readonly Font font;
        private readonly Sprite hurt = Resources.Load<Sprite>("M1Art/mushroom_hurt_32");
        private readonly Texture2D titleSky = Resources.Load<Texture2D>("M1Art/BG_sky_hills_640x360");
        private readonly Texture2D titleMushroom = Resources.Load<Texture2D>("M1Art/mushroom_idle_32");
        private readonly Texture2D titleGate = Resources.Load<Texture2D>("M1Art/OBJ_goal_arch_48x64");
        private GUIStyle titleHeading;
        private GUIStyle titleButton;
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle button;
        private float width;
        private float height;

        public M1Hud(Font font) => this.font = font;

        public bool DrawTitle()
        {
            Matrix4x4 original = Begin(null);
            titleHeading ??= MakeStyle(GUI.skin.label, 40, FontStyle.Bold, Cream);
            titleButton ??= MakeStyle(GUI.skin.button, 23, FontStyle.Bold, Cream);
            titleButton.alignment = TextAnchor.MiddleCenter;

            var screen = new Rect(0, 0, width, height);
            Fill(screen, Navy);
            GUI.DrawTexture(screen, titleSky, ScaleMode.ScaleAndCrop);
            Fill(screen, new Color(0.05f, 0.09f, 0.13f, 0.32f));

            Rect panel = Center(Mathf.Min(width - 54f, 780f), 382f);
            Fill(panel, new Color(0.07f, 0.12f, 0.18f));
            Fill(new Rect(panel.x, panel.y, panel.width, 6f), Gold);
            GUI.Label(new Rect(panel.x + 37f, panel.y + 32f, panel.width - 74f, 60f), GameTitle, titleHeading);
            Fill(new Rect(panel.x + 37f, panel.y + 109f, panel.width - 74f, 1f), new Color(0.39f, 0.47f, 0.52f));
            GUI.Label(new Rect(panel.x + 39f, panel.y + 145f, 312f, 34f), "A/D · 방향키 이동", text);
            GUI.Label(new Rect(panel.x + 39f, panel.y + 181f, 312f, 34f), "Space 점프", text);
            GUI.Label(new Rect(panel.x + 39f, panel.y + 217f, 312f, 34f), "C 촬영  ·  R 재시작", text);
            GUI.DrawTexture(new Rect(panel.xMax - 192f, panel.y + 143f, 143f, 181f), titleGate, ScaleMode.ScaleToFit);
            GUI.DrawTexture(new Rect(panel.xMax - 305f, panel.y + 207f, 127f, 127f), titleMushroom, ScaleMode.ScaleToFit);
            bool pressed = GUI.Button(new Rect(panel.x + 37f, panel.y + 285f, 212f, 56f), "게임 시작", titleButton);
            GUI.matrix = original;
            return pressed;
        }

        public void DrawLifeLost(M1Run run, float progress)
        {
            Matrix4x4 original = Begin(run);
            Rect panel = Center(315f, 102f);
            DrawPanel(panel);
            if (hurt != null)
            {
                Color originalColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 1f - progress * 0.7f);
                GUI.DrawTexture(new Rect(panel.x + 23f, panel.y + 17f + 12f * progress, 58f,
                    Mathf.Lerp(62f, 39f, progress)), hurt.texture, ScaleMode.ScaleToFit);
                GUI.color = originalColor;
            }
            GUI.Label(new Rect(panel.x + 92f, panel.y + 15f, 204f, 33f), "목숨 -1", title);
            GUI.Label(new Rect(panel.x + 93f, panel.y + 49f, 204f, 32f), $"남은 목숨   {run.Lives}", text);
            GUI.matrix = original;
        }

        public Action DrawPlaying(M1Run run, int photos, bool full)
        {
            Matrix4x4 original = Begin(run);
            var action = Action.None;
            string help = full ? "앨범이 가득 찼습니다. 검수 종료에서 사진을 삭제할 수 있습니다."
                : "A/D · 방향키 이동    Space 점프    R 재시작    C 촬영";
            DrawPanel(new Rect(24f, height - 58f, Mathf.Min(width - 48f, full ? 514f : 434f), 36f));
            GUI.Label(new Rect(39f, height - 55f, width - 63f, 32f), help, text);

            var photoButton = new Rect(width - 212f, 24f, 188f, 39f);
            if (GUI.Button(photoButton, $"검수 종료   {photos}/5", button))
                action = Action.OpenReview;

            if (run.Phase == RunPhase.GameOver || run.Phase == RunPhase.Cleared)
            {
                Rect result = Center(360f, 140f);
                DrawPanel(result);
                GUI.Label(new Rect(result.x + 22f, result.y + 13f, 310f, 37f),
                    run.Phase == RunPhase.Cleared ? "성문 도착" : "게임 오버", title);
                GUI.Label(new Rect(result.x + 22f, result.y + 58f, 150f, 34f), "R 재시작", text);
                if (GUI.Button(new Rect(result.xMax - 178f, result.y + 61f, 154f, 42f), "앨범 열기", button))
                    action = Action.OpenReview;
            }

            GUI.matrix = original;
            return action;
        }

        public Action DrawAlbum(M1Run run, M1EvidenceAlbum album)
        {
            Matrix4x4 original = Begin(run);
            Rect panel = Center(Mathf.Min(890f, width - 36f), Mathf.Min(350f, height - 42f));
            DrawPanel(panel);
            GUI.Label(new Rect(panel.x + 23f, panel.y + 14f, panel.width - 46f, 35f), "검수 앨범", title);
            GUI.Label(new Rect(panel.x + 23f, panel.y + 55f, panel.width - 46f, 28f),
                $"사진 {album.Photos.Count}/5   ·   제출할 사진 1~2장을 고르세요.", text);

            const float spacing = 10f;
            float cardWidth = (panel.width - 46f - spacing * 4f) / M1EvidenceAlbum.Capacity;
            float photoHeight = Mathf.Min(110f, cardWidth * 0.66f);
            int deletion = -1;
            for (int i = 0; i < M1EvidenceAlbum.Capacity; i++)
            {
                float x = panel.x + 23f + i * (cardWidth + spacing);
                var photoRect = new Rect(x, panel.y + 93f, cardWidth, photoHeight);
                Fill(photoRect, new Color(0.17f, 0.22f, 0.27f));
                if (i >= album.Photos.Count)
                    continue;

                var photo = album.Photos[i];
                if (photo.Selected)
                    Fill(photoRect, Gold);
                GUI.DrawTexture(new Rect(x + 3f, photoRect.y + 3f, cardWidth - 6f, photoHeight - 6f),
                    photo.Image, ScaleMode.ScaleToFit);
                if (GUI.Button(photoRect, GUIContent.none, GUIStyle.none))
                    album.ToggleSelection(i);
                if (GUI.Button(new Rect(x, photoRect.yMax + 4f, cardWidth, 29f),
                    photo.Selected ? $"선택됨 {i + 1}" : $"사진 {i + 1}", button))
                    album.ToggleSelection(i);
                if (GUI.Button(new Rect(x, photoRect.yMax + 37f, cardWidth, 27f), "삭제", button))
                    deletion = i;
            }

            if (deletion >= 0)
                album.Delete(deletion);

            float footerY = panel.yMax - 53f;
            var action = Action.None;
            if (GUI.Button(new Rect(panel.x + 23f, footerY, 110f, 36f), "추가 검수", button))
                action = Action.Resume;
            if (GUI.Button(new Rect(panel.x + 143f, footerY, 98f, 36f), "미확인", button))
                action = Action.Unconfirmed;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && album.SelectedCount > 0;
            if (GUI.Button(new Rect(panel.xMax - 145f, footerY, 122f, 36f), $"{album.SelectedCount}장 제출", button))
                action = Action.Submit;
            GUI.enabled = enabled;
            GUI.matrix = original;
            return action;
        }

        public Action DrawConclusion(M1Run run, string message)
        {
            Matrix4x4 original = Begin(run);
            Rect result = Center(380f, 137f);
            DrawPanel(result);
            GUI.Label(new Rect(result.x + 25f, result.y + 18f, 330f, 40f), message, title);
            bool restart = GUI.Button(new Rect(result.x + 25f, result.y + 74f, 147f, 38f), "새 검수   R", button);
            GUI.matrix = original;
            return restart ? Action.RestartInspection : Action.None;
        }

        private Matrix4x4 Begin(M1Run run)
        {
            title ??= MakeStyle(GUI.skin.label, 25, FontStyle.Bold, Cream);
            text ??= MakeStyle(GUI.skin.label, 17, FontStyle.Normal, White);
            button ??= MakeStyle(GUI.skin.button, 16, FontStyle.Bold, White);
            button.alignment = TextAnchor.MiddleCenter;

            Matrix4x4 original = GUI.matrix;
            float scale = Mathf.Clamp(Mathf.Min(Screen.height / 720f, Screen.width / 650f), 0.25f, 1.6f);
            width = Screen.width / scale;
            height = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (run != null)
            {
                DrawPanel(new Rect(24f, 22f, 330f, 82f));
                GUI.Label(new Rect(40f, 31f, 299f, 33f), GameTitle, title);
                GUI.Label(new Rect(40f, 66f, 299f, 27f), $"목숨  {run.Lives} / 3       포자 코인  {run.CoinCount}", text);
            }
            return original;
        }

        private Rect Center(float w, float h) => new Rect((width - w) / 2f, (height - h) / 2f, w, h);

        private GUIStyle MakeStyle(GUIStyle basis, int size, FontStyle weight, Color color)
        {
            var style = new GUIStyle(basis)
            {
                font = font,
                fontSize = size,
                fontStyle = weight,
                alignment = TextAnchor.MiddleLeft
            };
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            return style;
        }

        private static void DrawPanel(Rect rect)
        {
            Fill(rect, Navy);
            Fill(new Rect(rect.x, rect.y, 4f, rect.height), Gold);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
