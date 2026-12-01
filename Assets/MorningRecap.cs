using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static OverlayLayout;

public class MorningRecap : MonoBehaviour
{
    private const int DailyScoreIncrease = 250;
    private const int LastScoreIncreaseNight = 4;
    private const float ContinueDelaySeconds = 1f;

    [Serializable]
    private class SearchRoom
    {
        public string roomName;
        public ScoreZone zone;
        public Transform cameraPosition;
    }

    [Serializable]
    private class MessReaction
    {
        [Min(0)] public int aboveScore;
        [Min(0)] public int bonus;
        [TextArea] public string line;
    }

    [Serializable]
    private class ScoreReaction
    {
        [Min(0)] public int minimumScore;
        [TextArea] public string line;
    }

    [SerializeField] private ItemScore keys;
    [SerializeField] private Camera searchCamera;
    [SerializeField] private SearchRoom[] searchOrder = Array.Empty<SearchRoom>();

    [Header("Search dialogue and bonuses")]
    [SerializeField] private string wokeLine = "A sound woke me up.";
    [SerializeField] private string sleptLine = "I slept the whole night through.";
    [SerializeField] private string searchLine = "I searched the {0}.";
    [SerializeField] private string keysOutLine = "Thankfully, they were sitting out.";
    [SerializeField] private string keysInsideLine = "I had to look inside everything to find them.";
    [SerializeField] private string keysInDrawerLine = "Why would I put it in a drawer?";
    [SerializeField] private string keysMissingLine = "I eventually found them in the bushes";
    [SerializeField, Min(0)] private int pointsPerRoomSearched = 50;
    [SerializeField, Min(0)] private int hiddenKeysBonus = 500;
    [SerializeField, Min(0)] private int drawerKeysBonus = 250;
    [SerializeField, Min(0)] private int bushesKeysBonus = 250;

    [SerializeField] private MessReaction[] messReactions =
    {
        new() { aboveScore = 200, bonus = 100, line = "Wow, this is crazy messy." },
        new() { aboveScore = 500, bonus = 200, line = "Something is really off." }
    };

    [Header("Night score dialogue")]
    [SerializeField] private ScoreReaction[] scoreReactions =
    {
        new() { minimumScore = 250, line = "I think I'm getting over her... I'll move out soon." },
        new() { minimumScore = 500, line = "How drunk was I last night? I must've trashed my own place." },
        new() { minimumScore = 1000, line = "...Something's wrong. Someone must be moving my stuff." }
    };

    private ScoreZone startingRoom;
    private int itemScore;
    private int openingScore;
    private int roomsSearched;
    private int searchBonus;
    private int messBonus;
    private int keyBonus;
    private int drawerBonus;
    private int paranoiaChange;
    private int NightScore => itemScore + openingScore + searchBonus + messBonus + keyBonus + drawerBonus;
    private string sleepResult;
    private string searchResult;
    private string keyResult;
    private string finalReaction;

    private GameObject background;
    private TMP_Text sleepText;
    private TMP_Text recapText;
    private TMP_Text scoreText;
    private TMP_Text totalText;
    private TMP_Text paranoiaText;
    private TMP_Text thresholdText;
    private TMP_Text prompt;
    private float continueAt;

    internal bool CanContinue { get; private set; }

    internal void CaptureStart()
    {
        startingRoom = GetKeysRoom(out _);
    }

    internal int Record(int day, bool wokeFromSound)
    {
        sleepResult = wokeFromSound ? wokeLine : sleptLine;
        Physics.SyncTransforms();
        HashSet<DragAndDropEvents> storedItems = SceneScore.CollectStoredItems();
        ScoreZone foundRoom = GetKeysRoom(out Component keyContainer);
        bool inDrawer = keyContainer is DrawerContents;
        int startIndex = Mathf.Max(0, GetRoomIndex(startingRoom));
        int foundIndex = GetRoomIndex(foundRoom);

        int[] roomScores = new int[searchOrder.Length];
        itemScore = 0;
        openingScore = SceneScore.GetOpeningScore();
        foreach (ItemScore item in SceneScore.Items)
        {
            if (item == null || !item.isActiveAndEnabled)
                continue;

            int nightItemScore = item.GetNightScore(SceneScore.IsStored(item, storedItems));
            itemScore += nightItemScore;
            int index = GetRoomIndex(item == keys ? foundRoom : item.CurrentRoom);
            if (index >= 0)
                roomScores[index] += nightItemScore;
        }

        var visits = new List<string>();
        messBonus = 0;
        for (int offset = 0; offset < searchOrder.Length; offset++)
        {
            int index = (startIndex + offset) % searchOrder.Length;
            SearchRoom room = searchOrder[index];
            if (room?.zone == null)
                continue;

            MessReaction mess = GetMessReaction(roomScores[index]);
            string line = searchLine.Replace("{0}", room.roomName);
            if (pointsPerRoomSearched > 0)
                line += $" (+{pointsPerRoomSearched})";
            if (mess != null)
            {
                messBonus += mess.bonus;
                line += " " + mess.line;
                if (mess.bonus > 0)
                    line += $" (+{mess.bonus})";
            }
            visits.Add(line);

            if (index == foundIndex)
                break;
        }

        searchResult = string.Join("\n", visits);
        roomsSearched = visits.Count;
        searchBonus = roomsSearched * pointsPerRoomSearched;
        keyResult = keysMissingLine;
        keyBonus = bushesKeysBonus;
        drawerBonus = 0;
        if (foundIndex >= 0)
        {
            Transform viewpoint = searchOrder[foundIndex].cameraPosition;
            if (viewpoint == null)
                viewpoint = foundRoom.VisibilityViewpoint;
            bool inside = SceneScore.IsStored(keys, storedItems) || keys.CheckHidden(searchCamera, viewpoint);
            if (keyContainer != null)
            {
                string question = $"What was it doing in the {GetContainerName(keyContainer)}?";
                keyResult = inDrawer ? $"{keysInDrawerLine} {question}" : question;
            }
            else
            {
                keyResult = inside ? keysInsideLine : keysOutLine;
            }
            keyBonus = inside ? hiddenKeysBonus : 0;
            drawerBonus = inDrawer ? drawerKeysBonus : 0;
        }
        keyResult += $" (+{keyBonus + drawerBonus:N0} pts)";
        int score = NightScore;
        finalReaction = GetScoreReaction(score)?.line;
        var (minimum, maximum) = GetScoreThresholds(day);
        paranoiaChange = score < minimum ? -1 : score > maximum ? 1 : 0;
        return paranoiaChange;
    }

    private static (long minimum, long maximum) GetScoreThresholds(int day)
    {
        long increase = (Math.Min(day, LastScoreIncreaseNight) - 1L) * DailyScoreIncrease;
        return (500 + increase, 1000 + increase);
    }

    internal void Show(TMP_FontAsset uiFont, TMP_FontAsset hisFont, TMP_FontAsset herFont, int day, long paranoia,
        bool hasEnding)
    {
        if (background == null)
        {
            var panel = CreateRegion("Morning recap", transform, Vector2.zero, Vector2.one);
            background = panel.gameObject;
            panel.gameObject.AddComponent<Image>().color = Color.black;
            var red = new Color32(255, 114, 114, 255);
            sleepText = CreateLabel("Sleep result", panel, new(0.06f, 0.82f), new(0.94f, 0.96f),
                hisFont, red, 36f, TextAlignmentOptions.Center);
            recapText = CreateLabel("Search and reaction", panel, new(0.12f, 0.52f), new(0.88f, 0.80f),
                hisFont, red, 26f, TextAlignmentOptions.TopLeft);
            scoreText = CreateLabel("Score breakdown", panel, new(0.06f, 0.30f), new(0.94f, 0.51f),
                uiFont, Color.white, 26f, TextAlignmentOptions.Center);
            var divider = CreateRegion("Score divider", panel, new(0.27f, 0.288f), new(0.73f, 0.290f));
            var dividerImage = divider.gameObject.AddComponent<Image>();
            dividerImage.color = Color.gray;
            dividerImage.raycastTarget = false;
            totalText = CreateLabel("Night score total", panel, new(0.06f, 0.23f), new(0.94f, 0.28f),
                uiFont, Color.white, 28f, TextAlignmentOptions.Center);
            paranoiaText = CreateLabel("Paranoia result", panel, new(0.06f, 0.145f), new(0.94f, 0.22f),
                herFont, Color.white, 26f, TextAlignmentOptions.Center);
            thresholdText = CreateLabel("Tomorrow's thresholds", panel, new(0.06f, 0.08f), new(0.94f, 0.14f),
                uiFont, Color.white, 18f, TextAlignmentOptions.Center);
            prompt = CreateLabel("Next day", panel, new(0.06f, 0.025f), new(0.94f, 0.08f),
                uiFont, new Color32(176, 176, 176, 255), 18f, TextAlignmentOptions.Center);
        }

        background.SetActive(true);
        sleepText.text = $"{sleepResult}\nNow it's time to go to work!\n...Where are my keys?";
        recapText.text = string.IsNullOrEmpty(searchResult) ? keyResult : $"{searchResult}\n{keyResult}";
        if (!string.IsNullOrWhiteSpace(finalReaction))
            recapText.text += $"\n{finalReaction}";

        string roomUnit = roomsSearched == 1 ? "room" : "rooms";
        scoreText.text = $"Number of rooms searched: {roomsSearched} {roomUnit} (+{searchBonus:N0} pts)\n"
            + $"Searched room chaos points: +{messBonus:N0} pts\n"
            + $"Total item chaos: {itemScore:+#,0;-#,0;+0} pts\n"
            + $"Opened objects: +{openingScore:N0} pts\n"
            + $"Hidden key bonus: +{keyBonus:N0} pts";
        if (drawerBonus > 0)
            scoreText.text += $"\nDrawer bonus: +{drawerBonus:N0} pts";
        totalText.text = $"<b>Night score total: {NightScore:+#,0;-#,0;+0} pts</b>";

        string paranoiaMessage = paranoiaChange switch
        {
            -1 => "There was not much mess, and he notices me less.",
            1 => "There was a lot of mess, and he notices me more.",
            _ => "He notices me about as much as before."
        };
        paranoiaText.text = $"{paranoiaMessage} His Paranoia Score is now {paranoia}.";
        int nextDay = day + 1;
        var (minimum, maximum) = GetScoreThresholds(nextDay);
        thresholdText.text = $"Tomorrow's thresholds: Below {minimum:N0} pts = -1 Paranoia"
            + $"   |   {minimum:N0}–{maximum:N0} pts = +0 Paranoia   |   Above {maximum:N0} pts = +1 Paranoia";
        thresholdText.gameObject.SetActive(!hasEnding);
        prompt.text = hasEnding ? "Click to continue" : $"Click to start Day {nextDay}";
        prompt.gameObject.SetActive(false);
        CanContinue = false;
        continueAt = Time.unscaledTime + ContinueDelaySeconds;
    }

    internal void Hide()
    {
        CanContinue = false;
        if (background != null)
            background.SetActive(false);
    }

    private void Update()
    {
        if (CanContinue || background == null || !background.activeInHierarchy || Time.unscaledTime < continueAt)
            return;

        CanContinue = true;
        prompt.gameObject.SetActive(true);
    }

    private static string GetContainerName(Component container)
    {
        string name = Regex.Replace(container.name, @"(?:\.\d+|\s*\(\d+\)|\(Clone\))+$", "").Trim();
        if (name == "drawerOpened" || name == "drawerClosed")
            return "drawer";
        return Regex.Replace(name.Replace('_', ' '), @"(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
    }

    private ScoreZone GetKeysRoom(out Component keyContainer)
    {
        keyContainer = null;
        if (keys == null || !keys.gameObject.activeInHierarchy)
            return null;

        Vector3 position = keys.ScoringPosition;
        if (keys.TryGetComponent(out DragAndDropEvents drag))
        {
            foreach (DrawerContents drawer in FindObjectsByType<DrawerContents>())
            {
                if (drawer.isActiveAndEnabled && drawer.gameObject.scene == keys.gameObject.scene
                    && drawer.TryGetInteriorPosition(drag, position, out Vector3 interiorPosition))
                {
                    keyContainer = drawer;
                    return ScoreZone.FindRoom(interiorPosition) ?? keys.CurrentRoom;
                }
            }
            foreach (ContainerContents container in FindObjectsByType<ContainerContents>())
            {
                if (container.isActiveAndEnabled && container.gameObject.scene == keys.gameObject.scene
                    && container.ContainsItem(drag, position))
                {
                    keyContainer = container;
                    break;
                }
            }
        }

        return keys.CurrentRoom;
    }

    private int GetRoomIndex(ScoreZone zone)
    {
        return zone == null ? -1 : Array.FindIndex(searchOrder, room => room?.zone == zone);
    }

    private MessReaction GetMessReaction(int score)
    {
        MessReaction best = null;
        foreach (MessReaction reaction in messReactions)
        {
            if (reaction != null && score > reaction.aboveScore
                && (best == null || reaction.aboveScore > best.aboveScore))
                best = reaction;
        }
        return best;
    }

    private ScoreReaction GetScoreReaction(int score)
    {
        ScoreReaction best = null;
        foreach (ScoreReaction reaction in scoreReactions)
        {
            if (reaction != null && score >= reaction.minimumScore
                && (best == null || reaction.minimumScore > best.minimumScore))
                best = reaction;
        }
        return best;
    }
}
