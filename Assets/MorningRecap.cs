using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static OverlayLayout;

public class MorningRecap : MonoBehaviour
{
    private const int DailyScoreIncrease = 250;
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
    [SerializeField] private string wokeLine = "I was awoken by a sound.";
    [SerializeField] private string sleptLine = "I slept the whole night through.";
    [SerializeField] private string searchLine = "I searched in the {0}.";
    [SerializeField] private string keysOutLine = "They were sitting out.";
    [SerializeField] private string keysInsideLine = "I had to look inside everything to find them.";
    [SerializeField] private string keysInDrawerLine = "It was in a drawer that's really weird";
    [SerializeField] private string keysMissingLine = "I couldn't find my keys.";
    [SerializeField, Min(0)] private int pointsPerRoomSearched = 50;
    [SerializeField, Min(0)] private int hiddenKeysBonus = 100;
    [SerializeField, Min(0)] private int drawerKeysBonus = 100;

    [SerializeField] private MessReaction[] messReactions =
    {
        new() { aboveScore = 200, bonus = 100, line = "Wow, this is crazy messy." },
        new() { aboveScore = 500, bonus = 200, line = "Something is really off." }
    };

    [Header("Night score dialogue")]
    [SerializeField] private ScoreReaction[] scoreReactions =
    {
        new() { minimumScore = 250, line = "I am starting to feel like she's gone finally." },
        new() { minimumScore = 500, line = "How drunk was I last night? I made such a mess." },
        new() { minimumScore = 1000, line = "Holy shit, something is very wrong." }
    };

    private ScoreZone startingRoom;
    private int itemScore;
    private int searchBonus;
    private int messBonus;
    private int keyBonus;
    private int drawerBonus;
    private int noticeChange;
    private int NightScore => itemScore + searchBonus + messBonus + keyBonus + drawerBonus;
    private string sleepResult;
    private string searchResult;
    private string keyResult;
    private string finalReaction;

    private GameObject background;
    private TMP_Text sleepText;
    private TMP_Text recapText;
    private TMP_Text scoreText;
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
        ScoreZone foundRoom = GetKeysRoom(out bool inDrawer);
        int startIndex = Mathf.Max(0, GetRoomIndex(startingRoom));
        int foundIndex = GetRoomIndex(foundRoom);

        int[] roomScores = new int[searchOrder.Length];
        itemScore = 0;
        foreach (ItemScore item in SceneScore.Items)
        {
            if (item == null || !item.isActiveAndEnabled)
                continue;

            itemScore += item.totalScore;
            int index = GetRoomIndex(item == keys ? foundRoom : item.CurrentRoom);
            if (index >= 0)
                roomScores[index] += item.totalScore;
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
        searchBonus = visits.Count * pointsPerRoomSearched;
        keyResult = keysMissingLine;
        keyBonus = drawerBonus = 0;
        if (foundIndex >= 0)
        {
            Physics.SyncTransforms();
            Transform viewpoint = searchOrder[foundIndex].cameraPosition;
            if (viewpoint == null)
                viewpoint = foundRoom.VisibilityViewpoint;
            bool inside = inDrawer || keys.CheckHidden(searchCamera, viewpoint);
            keyResult = inDrawer ? keysInDrawerLine : inside ? keysInsideLine : keysOutLine;
            keyBonus = inside ? hiddenKeysBonus : 0;
            drawerBonus = inDrawer ? drawerKeysBonus : 0;
            if (keyBonus > 0)
                keyResult += $" (+{keyBonus} hidden)";
            if (drawerBonus > 0)
                keyResult += $" (+{drawerBonus} drawer)";
        }
        int score = NightScore;
        finalReaction = GetScoreReaction(score)?.line;
        var (minimum, maximum) = GetScoreThresholds(day);
        noticeChange = score < minimum ? -1 : score > maximum ? 1 : 0;
        return noticeChange;
    }

    private static (long minimum, long maximum) GetScoreThresholds(int day)
    {
        long increase = (day - 1L) * DailyScoreIncrease;
        return (500 + increase, 1000 + increase);
    }

    internal void Show(TMP_FontAsset uiFont, TMP_FontAsset hisFont, int day, long notice)
    {
        if (background == null)
        {
            var panel = CreateRegion("Morning recap", transform, Vector2.zero, Vector2.one);
            background = panel.gameObject;
            panel.gameObject.AddComponent<Image>().color = Color.black;
            var red = new Color32(255, 114, 114, 255);
            sleepText = CreateLabel("Sleep result", panel, new(0.06f, 0.83f), new(0.94f, 0.95f),
                hisFont, red, 36f, TextAlignmentOptions.Center);
            recapText = CreateLabel("Search and reaction", panel, new(0.12f, 0.29f), new(0.88f, 0.81f),
                hisFont, red, 26f, TextAlignmentOptions.TopLeft);
            scoreText = CreateLabel("Night score and notice", panel, new(0.06f, 0.14f), new(0.94f, 0.28f),
                uiFont, Color.white, 26f, TextAlignmentOptions.Center);
            thresholdText = CreateLabel("Tomorrow's thresholds", panel, new(0.06f, 0.08f), new(0.94f, 0.14f),
                uiFont, Color.white, 18f, TextAlignmentOptions.Center);
            prompt = CreateLabel("Next day", panel, new(0.06f, 0.025f), new(0.94f, 0.08f),
                uiFont, new Color32(176, 176, 176, 255), 18f, TextAlignmentOptions.Center);
        }

        background.SetActive(true);
        sleepText.text = sleepResult;
        recapText.text = string.IsNullOrEmpty(searchResult) ? keyResult : $"{searchResult}\n\n{keyResult}";
        if (!string.IsNullOrWhiteSpace(finalReaction))
            recapText.text += $"\n\n{finalReaction}";
        string drawerScore = drawerBonus > 0 ? $"  +  Keys in a drawer bonus {drawerBonus}" : string.Empty;
        string noticeMessage = noticeChange switch
        {
            -1 => "There was not much mess, and he notices you less.",
            1 => "This was a huge mess, and he's more aware of you.",
            _ => "He is not more or less sure he's being haunted."
        };
        scoreText.text = $"Night score {NightScore}\n"
            + $"Total item mess {itemScore}  +  Rooms he had to search to find his keys {searchBonus}\n"
            + $"Mess in those rooms {messBonus}  +  Hidden keys bonus {keyBonus}{drawerScore}\n"
            + $"\n{noticeMessage} His notice is now {notice}.";
        int nextDay = day + 1;
        var (minimum, maximum) = GetScoreThresholds(nextDay);
        thresholdText.text = $"Tomorrow's thresholds: Below {minimum:N0} loses 1 notice"
            + $"   |   {minimum:N0} to {maximum:N0} holds   |   Above {maximum:N0} gains 1 notice";
        prompt.text = $"Click to start Day {nextDay}";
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

    private ScoreZone GetKeysRoom(out bool inDrawer)
    {
        inDrawer = false;
        if (keys == null || !keys.gameObject.activeInHierarchy)
            return null;

        Vector3 position = keys.ScoringPosition;
        if (keys.TryGetComponent(out DragAndDropEvents drag))
        {
            foreach (DrawerContents drawer in FindObjectsByType<DrawerContents>())
            {
                if (drawer.gameObject.scene == keys.gameObject.scene
                    && drawer.TryGetInteriorPosition(drag, position, out Vector3 interiorPosition))
                {
                    inDrawer = true;
                    return ScoreZone.FindRoom(interiorPosition) ?? keys.CurrentRoom;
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
