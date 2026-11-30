using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class CreditsScreen : MonoBehaviour, IPointerClickHandler
{
    private const float Width = 1920f;
    private const float Height = 1080f;
    private const string Cc = "https://creativecommons.org/";
    private static readonly Color32 Ink = new Color32(255, 249, 235, 255);

    private readonly List<string> urls = new List<string>();
    private RectTransform layout;

    private void Awake()
    {
        layout = OverlayLayout.CreateRegion("Credits Text", transform, Vector2.one * 0.5f, Vector2.one * 0.5f);
        layout.sizeDelta = new Vector2(Width, Height);

        AddLabel("Title", 96, 42, 1000, 104, 78, "<b>Credits</b>");
        AddLabel("Back", 1440, 62, 384, 56, 32, "Back to menu", TextAlignmentOptions.TopRight);

        AddLabel("Team heading", 96, 284, 440, 52, 40, "<b>Team</b>");
        AddLabel("Assets heading", 566, 284, 510, 52, 40, "<b>Sound & assets</b>");
        AddLabel("Music heading", 1110, 284, 714, 52, 40, "<b>Music</b>");

        AddLabel("Team", 96, 354, 440, 640, 29, TeamCredits);
        AddLabel("Sound & assets", 566, 354, 510, 640, 27, AssetCredits(), links: true);
        AddLabel("Music", 1110, 354, 768, 680, 27, MusicCredits(), links: true);
        FitArtwork();
    }

    private void OnRectTransformDimensionsChange()
    {
        FitArtwork();
    }

    private void FitArtwork()
    {
        if (layout == null)
            return;

        Rect bounds = ((RectTransform)transform).rect;
        float scale = Mathf.Min(bounds.width / Width, bounds.height / Height);
        layout.localScale = new Vector3(scale, scale, 1f);
    }

    private void AddLabel(string name, float x, float y, float width, float height, float fontSize,
        string content, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft, bool links = false)
    {
        Vector2 topLeft = Vector2.up;
        TMP_Text label = OverlayLayout.CreateLabel(name, layout, topLeft, topLeft,
            TMP_Settings.defaultFontAsset, Ink, fontSize, alignment);
        label.rectTransform.pivot = topLeft;
        label.rectTransform.anchoredPosition = new Vector2(x, -y);
        label.rectTransform.sizeDelta = new Vector2(width, height);
        label.enableAutoSizing = false;
        label.fontSize = fontSize;
        label.raycastTarget = links;
        label.text = content;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        GameObject hit = eventData.pointerCurrentRaycast.gameObject;
        TMP_Text label = hit != null ? hit.GetComponentInParent<TMP_Text>() : null;
        if (label != null)
        {
            int index = TMP_TextUtilities.FindIntersectingLink(label, eventData.position, eventData.pressEventCamera);
            if (index >= 0 && int.TryParse(label.textInfo.linkInfo[index].GetLinkID(), out int urlIndex))
            {
                Application.OpenURL(urls[urlIndex]);
                return;
            }
        }

        ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.pointerClickHandler);
    }

    private string Link(string text, string url)
    {
        int index = urls.Count;
        urls.Add(url);
        return $"<link=\"{index}\"><color=#FFFFFF><u>{text}</u></color></link>";
    }

    private static string Group(string title) => $"<size=24><b><color=#FFEDC5>{title}</color></b></size>";

    private const string TeamCredits = @"<size=36><b>Cdcox</b></size>
Sound design, programming,
game concept

<size=36><b>Caligo</b></size>
Room art, game director,
game concept, endings, writing

<size=36><b>Grizzely</b></size>
Item art, <b>Room art,
Ghost's character design</b>

<size=36><b>Salsafight</b></size>
Game concept

<size=36><b>Kat</b></size>
GUI, hints, Main Menu Art,
woman's font";

    private string AssetCredits() => $@"{Group("SOUND EFFECTS · FREESOUND")}
{Link("Intestine slap drop.mp3", "https://freesound.org/s/67423/")} by DJ Burnham
{Link("CC BY 4.0", Cc + "licenses/by/4.0/")} · Edited for the game

{Group(Link("CC0", Cc + "publicdomain/zero/1.0/"))}
{Link("bottle tink2.wav", "https://freesound.org/s/178660/")} by Hanbaal
{Link("Liquid wobble", "https://freesound.org/s/540787/")} by tomwilkinson
{Link("CLICK_143.wav", "https://freesound.org/s/421475/")} by Jaszunio15
{Link("Clicks.wav", "https://freesound.org/s/217482/")} by abstraktgeneriert
{Link("drawer.wav", "https://freesound.org/s/260218/")} by laura222
{Link("Dropping keys on the floor", "https://freesound.org/people/davidkyoku/sounds/152898/")} by davidkyoku

{Group("FONTS")}
{Link("Open Sans", "https://fonts.google.com/specimen/Open+Sans")} · {Link("Michroma", "https://fonts.google.com/specimen/Michroma")}

{Group("3D ASSETS")}
{Link("Furniture Kit", "https://kenney.nl/assets/furniture-kit")} by Kenney · {Link("CC0", Cc + "publicdomain/zero/1.0/")}";

    private string MusicCredits() => $@"{Group(Link("CC BY 3.0", Cc + "licenses/by/3.0/"))}
{MusicTrack("in my head", "Rexlambo", "https://soundcloud.com/rexlambo/rexlambo-in-my-head", "f0w")}
{MusicTrack("Sorrow", "Neutrin05", "https://soundcloud.com/neutrin05/neutrin05-sorrow", "pOo")}
{MusicTrack("And So It Begins", "Artificial.Music", "https://soundcloud.com/artificial-music", "mpo")}
{MusicTrack("Breath of the Lost", "BlauDisS", "https://soundcloud.com/blaudiss", "npG")}

{Group(Link("CC BY-SA 3.0 Unported", Cc + "licenses/by-sa/3.0/"))}
{MusicTrack("Up In My Jam (All Of A Sudden)", "Kubbi", "https://soundcloud.com/kubbi", "gAy")}

{Group(Link("CC BY 4.0", Cc + "licenses/by/4.0/"))}
{MusicTrack("Time", "KV", "https://youtube.com/c/KVmusicprod", "l8z")}
<size=24>Music above promoted by {Link("Audio Library", "https://links.al/youtube")}</size>

{Group("OTHER CREATIVE COMMONS LICENSES")}
{Link("F2 (Even more beautiful)", "https://freemusicarchive.org/music/Sandro_Kait/F_-_Journey/02_-_F2_Even_more_beautiful/")} by Sandro Kait
<size=24>CC BY-NC-SA</size>
{Link("I love imperfection", "https://freemusicarchive.org/music/Menion/Out_of_soundOut_of_silence/05_LBN002_05_-_Menion_-_I_love_imperfectionmp3/")} by Menion
<size=24>{Link("CC BY-NC-SA 2.5 Italy", Cc + "licenses/by-nc-sa/2.5/it/")}</size>
{Link("TV Is Destroying Your Brain", "https://archive.org/details/TFR771-Pollux-Extinction/")} by Pollux · Extinction
<size=24>{Link("CC BY-NC-ND 3.0", Cc + "licenses/by-nc-nd/3.0/")}</size>
{Link("Terraforming Mars", "https://freemusicarchive.org/music/Alex_Mauer/Magnetic_Sumo/02_Alex_Mauer_-_Terraforming_Mars/")} by {Link("Alex Mauer", "https://freemusicarchive.org/music/Alex_Mauer/contact")}
<size=24>{Link("CC BY-NC-SA 3.0 United States", Cc + "licenses/by-nc-sa/3.0/us/")}</size>";

    private string MusicTrack(string title, string artist, string source, string stream) =>
        $"{Link(title, source)} by {artist} · {Link("Download / stream", "https://links.al/" + stream)}";
}
