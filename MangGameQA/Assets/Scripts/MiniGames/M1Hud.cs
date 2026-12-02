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
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle button;
        private float width;
        private float height;

        public M1Hud(Font font) => this.font = font;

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
            string help = full ? "앨범이 가득 찼습니다. 검수 앨범에서 사진을 삭제할 수 있습니다."
                : "A/D · 방향키 이동    Space 점프    R 재시작    C 촬영";
            DrawPanel(new Rect(24f, height - 58f, Mathf.Min(width - 48f, full ? 514f : 434f), 36f));
            GUI.Label(new Rect(39f, height - 55f, width - 63f, 32f), help, text);

            var photoButton = new Rect(width - 212f, 24f, 188f, 39f);
            if (GUI.Button(photoButton, "검수 마치기", button))
                action = Action.OpenReview;
            GUI.Label(new Rect(photoButton.x + 46f, photoButton.yMax + 3f, 142f, 30f),
                CaptureFeedback.Counter(photos, M1EvidenceAlbum.Capacity), text);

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
            DrawPanel(new Rect(24f, 22f, 330f, 82f));
            GUI.Label(new Rect(40f, 31f, 299f, 33f), GameTitle, title);
            GUI.Label(new Rect(40f, 66f, 299f, 27f), $"목숨  {run.Lives} / 3       포자 코인  {run.CoinCount}", text);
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
