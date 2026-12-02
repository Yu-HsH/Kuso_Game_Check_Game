using System;
using MangGameQA.Story;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class Task017WindowsProbe
{
    private Texture2D portraitFixture;

    private string PrepareDeveloperBPortrait()
    {
        var workshop = FindFirstObjectByType<FirstCaseView>();
        var binding = typeof(FirstCaseView).GetField("developerBPortrait", PrivateInstance);
        var configured = (Texture2D)binding.GetValue(workshop);
        if (configured != null)
            return "prefab texture";
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-task036-portrait-fixture") < 0)
            return "unassigned";

        // This texture is created only in the validation player and has no character artwork.
        if (portraitFixture == null)
        {
            portraitFixture = new Texture2D(3, 4);
            var pixels = new Color32[12];
            Array.Fill(pixels, new Color32(108, 72, 145, 255));
            portraitFixture.SetPixels32(pixels);
            portraitFixture.Apply();
        }
        binding.SetValue(workshop, portraitFixture);
        return "test texture";
    }

    private static Texture2D CheckCompanyPortrait(string speaker)
    {
        string binding = speaker switch
        {
            "개발자 B" => "developerBPortrait",
            "개발자 A" => "developer",
            "대표" => "chief",
            _ => "inspector"
        };
        var workshop = FindFirstObjectByType<FirstCaseView>();
        var expected = (Texture2D)typeof(FirstCaseView).GetField(binding, PrivateInstance).GetValue(workshop);
        var card = GameObject.Find("Speaker Portrait");
        var portrait = GameObject.Find("Character Art")?.GetComponent<RawImage>();
        if (expected == null)
        {
            Require(speaker == "개발자 B" && card == null && portrait == null,
                "An unassigned B portrait should leave the card hidden.");
            return null;
        }

        Require(card != null && portrait != null && portrait.texture == expected && !portrait.raycastTarget,
            "Wrong portrait or raycast state for " + speaker);
        if (speaker != "개발자 B")
            return expected;

        Vector2 size = portrait.rectTransform.sizeDelta;
        Require(portrait.uvRect == new Rect(0f, 0f, 1f, 1f) &&
            size.x > 0f && size.y > 0f && Mathf.Approximately(size.x / size.y, (float)expected.width / expected.height),
            "The B portrait was cropped or distorted.");

        if (!Application.isBatchMode)
        {
            Canvas.ForceUpdateCanvases();
            Rect frame = ScreenBounds((RectTransform)card.transform);
            Rect image = ScreenBounds(portrait.rectTransform);
            Require(frame.xMin >= 0f && frame.yMin >= 0f && frame.xMax <= Screen.width && frame.yMax <= Screen.height &&
                frame.Contains(image.min) && frame.Contains(image.max), "The B portrait overflowed its card or the screen.");
            foreach (string name in new[] { "Workshop Header", "Speaker Name", "Dialogue Card", "Briefing Note", "Continue Dialogue" })
            {
                var target = GameObject.Find(name)?.GetComponent<RectTransform>();
                Require(target == null || !frame.Overlaps(ScreenBounds(target)), "The B portrait overlaps " + name);
            }
        }
        return expected;
    }

    private static Rect ScreenBounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
        return Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
    }
}
