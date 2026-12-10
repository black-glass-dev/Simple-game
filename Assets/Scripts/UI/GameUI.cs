using System;
using System.Collections;
using System.Collections.Generic;
using LanternsOfSaltwind.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LanternsOfSaltwind.UI
{
    public sealed class GameUI : MonoBehaviour
    {
        private static readonly Color Ink = Hex("173E4A");
        private static readonly Color Cream = Hex("FFF6E6");
        private static readonly Color Sea = Hex("2A7480");
        private static readonly Color Coral = Hex("E78168");
        private static readonly Color Amber = Hex("F4BE63");
        private static readonly Color Muted = Hex("517078");

        private GameSession session;
        private RectTransform root;
        private RectTransform boardRoot;
        private RectTransform ordersRoot;
        private Text coinsText;
        private Text xpText;
        private Text objectiveText;
        private Image objectiveIcon;
        private Image feedbackIcon;
        private readonly List<Image> orderIcons = new List<Image>();
        private readonly Sprite[] itemSprites = new Sprite[GameCatalog.MaxItemLevel + 1];
        private Text storyTitle;
        private Text storyBody;
        private Image storyPortrait;
        private Text portraitInitial;
        private Text portraitBrows;
        private Text portraitEyes;
        private Text portraitMouth;
        private PortraitExpression portraitExpression;
        private PortraitIdle portraitIdle;
        private Text statusText;
        private Text energyText;
        private Image energyFill;
        private Text boardHintText;
        private Text restorationText;
        private Button storyButton;
        private Button kettleButton;
        private Button clearButton;
        private Button seaGlassButton;
        private Button coralButton;
        private GameObject restoreChoiceGroup;
        private Image boardSurface;
        private Image storySurface;
        private readonly List<GameObject> boardCells = new List<GameObject>();
        private readonly List<GameObject> orderCards = new List<GameObject>();
        private Sprite roundSprite;
        private Sprite circleSprite;
        private AudioSource sfxSource;
        private AudioClip mergeClip;
        private AudioClip orderClip;
        private AudioClip restoreClip;
        private int pendingPulseCell = -1;
        private int selectedCell = -1;
        private int feedbackItemLevel;
        private float nextHudTick;
        private string feedbackMessage;
        private float feedbackUntil;
        private Coroutine refreshRoutine;
        private GameObject pauseOverlay;

        public void Initialize(GameSession gameSession)
        {
            session = gameSession;
            BuildSprites();
            BuildAudio();
            BuildInterface();
            session.Changed += ScheduleRefresh;
            session.Feedback += OnFeedback;
            session.Merged += OnMerged;
            Refresh();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (pauseOverlay != null) ClosePause();
                else ShowPause();
            }

            if (session != null && Time.unscaledTime >= nextHudTick)
            {
                nextHudTick = Time.unscaledTime + 1f;
                RefreshEnergyDisplay();
                RefreshFeedbackDisplay();
            }
        }

        private void OnDestroy()
        {
            if (session == null) return;
            session.Changed -= ScheduleRefresh;
            session.Feedback -= OnFeedback;
            session.Merged -= OnMerged;
        }

        private void BuildInterface()
        {
            RectTransform canvasRect = GetComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 1600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(eventSystem);
            }

            Image backdrop = AddPanel("Full-bleed illustrated harbor", transform, Vector2.zero, Vector2.one, Color.white);
            Sprite harborSprite = Resources.Load<Sprite>("SaltwindHarbor");
            if (harborSprite != null)
            {
                backdrop.sprite = harborSprite;
                backdrop.type = Image.Type.Simple;
                backdrop.preserveAspect = false;
            }
            root = CreateRect("Safe Area", transform, Vector2.zero, Vector2.one, Color.clear);
            ApplySafeArea();

            BuildHeader();
            BuildObjective();
            BuildStoryCard();
            BuildOrders();
            BuildBoard();
            BuildFooter();
            BuildPauseButton();
        }

        private void BuildHeader()
        {
            AddText("Harbor label", root, new Vector2(0.055f, 0.954f), new Vector2(0.65f, 0.994f), "SALTWIND ISLAND  /  DAY ONE", 16, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
            AddText("Game title", root, new Vector2(0.055f, 0.905f), new Vector2(0.69f, 0.963f), "Lanterns of Saltwind", 36, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform coin = AddPanel("Shell counter", root, new Vector2(0.68f, 0.928f), new Vector2(0.94f, 0.974f), Cream).rectTransform;
            coinsText = AddText("Shells", coin, Vector2.zero, Vector2.one, "SHELLS 0", 19, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform level = AddPanel("Level counter", root, new Vector2(0.68f, 0.895f), new Vector2(0.84f, 0.924f), Hex("F3E1B9")).rectTransform;
            xpText = AddText("Experience", level, Vector2.zero, Vector2.one, "LV 1  /  0 XP", 14, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void BuildObjective()
        {
            RectTransform card = AddPanel("Next objective card", root, new Vector2(0.045f, 0.825f), new Vector2(0.955f, 0.892f), Hex("FFF9EC")).rectTransform;
            AddText("Objective eyebrow", card, new Vector2(0.035f, 0.57f), new Vector2(0.965f, 0.97f), "YOUR NEXT STEP", 14, Sea, FontStyle.Bold, TextAnchor.MiddleLeft);
            objectiveText = AddText("Objective", card, new Vector2(0.035f, 0.04f), new Vector2(0.82f, 0.64f), "", 19, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            objectiveText.resizeTextForBestFit = true;
            objectiveText.resizeTextMinSize = 15;
            RectTransform iconPlate = AddPanel("Objective item icon plate", card, new Vector2(0.85f, 0.10f), new Vector2(0.97f, 0.90f), Hex("F3E7CC")).rectTransform;
            RectTransform iconRect = CreateRect("Objective item illustration", iconPlate, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Color.white);
            objectiveIcon = iconRect.GetComponent<Image>();
            objectiveIcon.sprite = itemSprites[1];
            objectiveIcon.type = Image.Type.Simple;
            objectiveIcon.preserveAspect = true;
            objectiveIcon.raycastTarget = false;
            objectiveIcon.gameObject.SetActive(false);
        }

        private void BuildStoryCard()
        {
            storySurface = AddPanel("Field notes", root, new Vector2(0.045f, 0.725f), new Vector2(0.955f, 0.812f), Hex("F9EAD0"));
            RectTransform avatar = AddPanel("Story portrait", storySurface.rectTransform, new Vector2(0.025f, 0.15f), new Vector2(0.16f, 0.87f), Hex("D37D67"), true).rectTransform;
            portraitInitial = AddText("Character initial", avatar, new Vector2(0.72f, 0.72f), new Vector2(0.98f, 0.99f), "M", 11, Cream, FontStyle.Bold, TextAnchor.MiddleCenter);
            portraitBrows = AddText("Character brows", avatar, new Vector2(0.18f, 0.61f), new Vector2(0.82f, 0.84f), "^   ^", 15, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            portraitEyes = AddText("Character eyes", avatar, new Vector2(0.19f, 0.39f), new Vector2(0.81f, 0.66f), "o   o", 14, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            portraitMouth = AddText("Character mouth", avatar, new Vector2(0.30f, 0.11f), new Vector2(0.70f, 0.40f), "u", 18, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            storyPortrait = avatar.GetComponent<Image>();
            portraitExpression = avatar.gameObject.AddComponent<PortraitExpression>();
            portraitExpression.Initialize(portraitBrows, portraitEyes, portraitMouth);
            portraitIdle = avatar.gameObject.AddComponent<PortraitIdle>();
            portraitIdle.Initialize(portraitEyes.rectTransform);
            storyTitle = AddText("Speaker", storySurface.rectTransform, new Vector2(0.19f, 0.67f), new Vector2(0.78f, 0.96f), "FIELD NOTES  /  MARA", 14, Sea, FontStyle.Bold, TextAnchor.MiddleLeft);
            storyBody = AddText("Story text", storySurface.rectTransform, new Vector2(0.19f, 0.11f), new Vector2(0.80f, 0.73f), "", 17, Ink, FontStyle.Normal, TextAnchor.MiddleLeft);
            storyBody.resizeTextForBestFit = true;
            storyBody.resizeTextMinSize = 14;
            storyButton = AddButton("Story acknowledge", storySurface.rectTransform, new Vector2(0.805f, 0.23f), new Vector2(0.98f, 0.76f), Sea, "GOT IT", 13, () => session.AcknowledgeStory());
        }

        private void BuildOrders()
        {
            AddText("Order heading", root, new Vector2(0.055f, 0.686f), new Vector2(0.95f, 0.72f), "HARBOR ORDERS", 16, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            ordersRoot = CreateRect("Order cards", root, new Vector2(0.045f, 0.588f), new Vector2(0.955f, 0.681f), Color.clear);
            for (int i = 0; i < GameCatalog.Orders.Length; i++)
            {
                float width = 0.315f;
                float gap = 0.025f;
                float left = i * (width + gap);
                RectTransform card = AddPanel("Order " + (i + 1), ordersRoot, new Vector2(left, 0.02f), new Vector2(left + width, 0.98f), Cream).rectTransform;
                OrderDropTarget target = card.gameObject.AddComponent<OrderDropTarget>();
                target.Initialize(this, i);
                orderCards.Add(card.gameObject);
                AddText("Customer initial", card, new Vector2(0.035f, 0.54f), new Vector2(0.27f, 0.91f), "", 19, Sea, FontStyle.Bold, TextAnchor.MiddleCenter);
                AddText("Customer", card, new Vector2(0.28f, 0.55f), new Vector2(0.97f, 0.91f), "", 13, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
                RectTransform itemPlate = AddPanel("Requested item icon plate", card, new Vector2(0.04f, 0.04f), new Vector2(0.31f, 0.53f), Hex("F1E5C8")).rectTransform;
                RectTransform iconRect = CreateRect("Requested item illustration", itemPlate, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), Color.white);
                Image orderIcon = iconRect.GetComponent<Image>();
                orderIcon.type = Image.Type.Simple;
                orderIcon.preserveAspect = true;
                orderIcon.raycastTarget = false;
                orderIcons.Add(orderIcon);
                AddText("Order reward", card, new Vector2(0.35f, 0.04f), new Vector2(0.97f, 0.53f), "", 13, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
            }
        }

        private void BuildBoard()
        {
            boardHintText = AddText("Board gesture hint", root, new Vector2(0.055f, 0.565f), new Vector2(0.945f, 0.588f), "DRAG TO MOVE  /  TAP TO SELECT", 12, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            boardSurface = AddPanel("Merge board", root, new Vector2(0.045f, 0.225f), new Vector2(0.955f, 0.565f), Hex("B8D2C3"));
            boardRoot = CreateRect("Board tiles", boardSurface.rectTransform, new Vector2(0.018f, 0.025f), new Vector2(0.982f, 0.975f), Color.clear);
            for (int row = 0; row < GameCatalog.BoardHeight; row++)
            {
                for (int col = 0; col < GameCatalog.BoardWidth; col++)
                {
                    int cell = row * GameCatalog.BoardWidth + col;
                    float xMin = (float)col / GameCatalog.BoardWidth;
                    float xMax = (float)(col + 1) / GameCatalog.BoardWidth;
                    float yMax = 1f - (float)row / GameCatalog.BoardHeight;
                    float yMin = 1f - (float)(row + 1) / GameCatalog.BoardHeight;
                    RectTransform tile = AddPanel("Board cell " + cell, boardRoot, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Hex((row + col) % 2 == 0 ? "DAE6D9" : "D1E0D3")).rectTransform;
                    SetOffsets(tile, 4, 4, -4, -4);
                    BoardCellDropTarget target = tile.gameObject.AddComponent<BoardCellDropTarget>();
                    target.Initialize(this, cell);
                    boardCells.Add(tile.gameObject);
                }
            }
        }

        private void BuildFooter()
        {
            RectTransform footer = AddPanel("Kettle and recovery", root, new Vector2(0.045f, 0.045f), new Vector2(0.955f, 0.205f), Hex("FFF8E9")).rectTransform;
            kettleButton = AddButton("Kettle generator", footer, new Vector2(0.025f, 0.44f), new Vector2(0.36f, 0.93f), Sea, "BREW  /  1", 21, () => session.Generate());
            Text kettleButtonLabel = kettleButton.GetComponentInChildren<Text>();
            RectTransform kettleButtonLabelRect = kettleButtonLabel.rectTransform;
            kettleButtonLabelRect.anchorMin = new Vector2(0.25f, 0f);
            kettleButtonLabelRect.anchorMax = Vector2.one;
            kettleButtonLabelRect.offsetMin = Vector2.zero;
            kettleButtonLabelRect.offsetMax = Vector2.zero;
            RectTransform kettleIconRect = CreateRect("Duneleaf brew illustration", kettleButton.transform, new Vector2(0.03f, 0.08f), new Vector2(0.25f, 0.92f), Color.white);
            Image kettleIcon = kettleIconRect.GetComponent<Image>();
            kettleIcon.sprite = itemSprites[1];
            kettleIcon.type = Image.Type.Simple;
            kettleIcon.preserveAspect = true;
            kettleIcon.raycastTarget = false;
            AddText("Kettle label", footer, new Vector2(0.025f, 0.10f), new Vector2(0.36f, 0.45f), "KETTLE", 13, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            clearButton = AddButton("Clear small item", footer, new Vector2(0.39f, 0.48f), new Vector2(0.60f, 0.88f), Hex("E6D5B9"), "CLEAR 1", 15, () => session.ClearOneSmallItem());
            AddText("Clear label", footer, new Vector2(0.39f, 0.13f), new Vector2(0.60f, 0.50f), "FREE SPACE", 12, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform feedbackIconRect = CreateRect("Feedback item illustration", footer, new Vector2(0.63f, 0.55f), new Vector2(0.72f, 0.93f), Color.white);
            feedbackIcon = feedbackIconRect.GetComponent<Image>();
            feedbackIcon.type = Image.Type.Simple;
            feedbackIcon.preserveAspect = true;
            feedbackIcon.raycastTarget = false;
            feedbackIcon.gameObject.SetActive(false);
            statusText = AddText("Feedback and energy", footer, new Vector2(0.72f, 0.52f), new Vector2(0.98f, 0.94f), "", 14, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 12;
            energyText = AddText("Energy countdown", footer, new Vector2(0.63f, 0.22f), new Vector2(0.98f, 0.52f), "", 12, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
            RectTransform energyTrack = AddPanel("Energy meter track", footer, new Vector2(0.63f, 0.08f), new Vector2(0.98f, 0.18f), Hex("D7E5D9")).rectTransform;
            RectTransform energyFillRect = CreateRect("Energy meter fill", energyTrack, Vector2.zero, Vector2.one, Amber);
            energyFill = energyFillRect.GetComponent<Image>();
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;
            energyFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            energyFill.fillAmount = 1f;
            energyFill.raycastTarget = false;
            restorationText = AddText("Restoration task", root, new Vector2(0.07f, 0.012f), new Vector2(0.93f, 0.042f), "", 13, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);

            restoreChoiceGroup = new GameObject("Restoration choices", typeof(RectTransform));
            RectTransform choiceRoot = restoreChoiceGroup.GetComponent<RectTransform>();
            choiceRoot.SetParent(root, false);
            choiceRoot.anchorMin = new Vector2(0.07f, 0.055f);
            choiceRoot.anchorMax = new Vector2(0.93f, 0.19f);
            choiceRoot.offsetMin = Vector2.zero;
            choiceRoot.offsetMax = Vector2.zero;
            seaGlassButton = AddButton("Choose sea glass paint", choiceRoot, new Vector2(0.02f, 0.02f), new Vector2(0.49f, 0.98f), Sea, "SEA-GLASS", 14, () => session.Restore("Sea-glass"));
            coralButton = AddButton("Choose coral paint", choiceRoot, new Vector2(0.51f, 0.02f), new Vector2(0.98f, 0.98f), Coral, "CORAL", 14, () => session.Restore("Coral"));
        }

        private void BuildPauseButton()
        {
            AddButton("Pause", root, new Vector2(0.87f, 0.895f), new Vector2(0.95f, 0.924f), Hex("E9E1CA"), "||", 18, ShowPause);
        }

        private void Refresh()
        {
            if (session == null || root == null) return;
            GameSaveData data = session.Data;
            coinsText.text = "SHELLS " + data.coins;
            xpText.text = "LV " + (1 + data.experience / 25) + "  /  " + data.experience + " XP";
            RefreshObjective(data);
            RefreshFeedbackDisplay();
            RefreshEnergyDisplay();
            RefreshStory(data);
            RefreshOrders(data);
            RefreshBoard(data);
            RefreshTask(data);
            ApplySafeArea();
            if (pendingPulseCell >= 0)
            {
                int cell = pendingPulseCell;
                pendingPulseCell = -1;
                StartCoroutine(PulseCell(cell));
            }
        }

        private void RefreshFeedbackDisplay()
        {
            if (session == null || statusText == null) return;
            bool activeFeedback = Time.unscaledTime < feedbackUntil && !string.IsNullOrEmpty(feedbackMessage);
            statusText.text = activeFeedback ? feedbackMessage : session.StatusText();
            bool showItem = activeFeedback && feedbackItemLevel > 0 && feedbackItemLevel < itemSprites.Length &&
                            itemSprites[feedbackItemLevel] != null;
            if (feedbackIcon != null)
            {
                feedbackIcon.gameObject.SetActive(showItem);
                if (showItem) feedbackIcon.sprite = itemSprites[feedbackItemLevel];
            }
        }

        private void RefreshObjective(GameSaveData data)
        {
            objectiveText.text = session.ObjectiveText();
            int level = !data.tutorialMergeDone ? 1 :
                (!data.completedOrders[0] ? 2 :
                (!data.completedOrders[1] ? 1 :
                (string.IsNullOrEmpty(data.restorationChoice) ? 0 : (!data.completedOrders[2] ? 4 : 0))));
            objectiveIcon.gameObject.SetActive(level > 0 && itemSprites[level] != null);
            if (level > 0) objectiveIcon.sprite = itemSprites[level];
        }

        private void RefreshEnergyDisplay()
        {
            if (session == null || energyText == null) return;
            GameSaveData data = session.Data;
            int previousEnergy = data.energy;
            SaveService.RegenerateEnergy(data);
            if (data.energy > previousEnergy)
            {
                session.RefreshAfterResume();
                return;
            }

            if (energyFill != null)
                energyFill.fillAmount = Mathf.Clamp01((float)data.energy / GameCatalog.MaxEnergy);
            if (data.energy >= GameCatalog.MaxEnergy)
            {
                energyText.text = "KETTLE FULL  /  " + data.energy + " OF " + GameCatalog.MaxEnergy;
                return;
            }

            long intervalTicks = TimeSpan.FromSeconds(GameCatalog.EnergyRegenSeconds).Ticks;
            long elapsedTicks = Math.Max(0L, DateTime.UtcNow.Ticks - data.energyTimestampUtcTicks);
            int remainingSeconds = Mathf.CeilToInt((float)(intervalTicks - elapsedTicks % intervalTicks) / TimeSpan.TicksPerSecond);
            string countdown = string.Format("{0}:{1:00}", remainingSeconds / 60, remainingSeconds % 60);
            energyText.text = "ENERGY  " + data.energy + "/" + GameCatalog.MaxEnergy + "  /  +1 IN " + countdown;
        }

        private void RefreshStory(GameSaveData data)
        {
            bool neriSpeaking = data.storyIndex == 1 || data.storyIndex == 3;
            storyTitle.text = data.storyPending ? "NEW NOTE  /  " + (neriSpeaking ? "NERI" : "MARA") : "FIELD NOTES  /  " + (neriSpeaking ? "NERI" : "MARA");
            storyBody.text = GameCatalog.Story[Mathf.Clamp(data.storyIndex, 0, GameCatalog.Story.Length - 1)];
            storyPortrait.color = neriSpeaking ? Sea : Hex("D37D67");
            portraitInitial.text = neriSpeaking ? "N" : "M";
            portraitInitial.color = neriSpeaking ? Hex("D8F2EA") : Cream;
            PortraitEmotion emotion = data.storyIndex == 1 ? PortraitEmotion.Worried :
                (data.storyIndex == 2 ? PortraitEmotion.Determined :
                (data.storyIndex == 3 ? PortraitEmotion.Surprised : PortraitEmotion.Curious));
            portraitExpression.SetEmotion(emotion);
            storyButton.gameObject.SetActive(data.storyPending);
            storySurface.color = data.storyPending ? Hex("FFE9C6") : Hex("F9EAD0");
        }

        private void RefreshOrders(GameSaveData data)
        {
            int selectedLevel = -1;
            int selectedIndex = MergeRules.FindItemAt(data, selectedCell);
            if (selectedIndex >= 0) selectedLevel = data.items[selectedIndex].level;
            for (int i = 0; i < orderCards.Count; i++)
            {
                bool visible = session.IsOrderVisible(i);
                GameObject card = orderCards[i];
                card.SetActive(visible);
                if (!visible) continue;
                OrderDefinition order = GameCatalog.Orders[i];
                Text[] labels = card.GetComponentsInChildren<Text>(true);
                labels[0].text = order.Initial;
                labels[1].text = data.completedOrders[i] ? "SAILED" : order.Customer;
                labels[2].text = data.completedOrders[i] ? "DELIVERED" : "+" + order.Coins + " SHELLS\n+" + order.Experience + " XP";
                orderIcons[i].sprite = itemSprites[order.ItemLevel];
                orderIcons[i].color = data.completedOrders[i] ? Hex("CAD7C9") : Color.white;
                bool matching = selectedLevel == order.ItemLevel && !data.completedOrders[i];
                card.GetComponent<Image>().color = data.completedOrders[i] ? Hex("D8E6D9") :
                    (matching ? Hex("D9E9C9") : Cream);
            }
        }

        private void RefreshBoard(GameSaveData data)
        {
            for (int i = boardRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = boardRoot.GetChild(i);
                if (child.GetComponent<BoardCellDropTarget>() == null) Destroy(child.gameObject);
            }
            boardSurface.color = string.IsNullOrEmpty(data.restorationChoice) ? Hex("B8D2C3") :
                (data.restorationChoice == "Coral" ? Hex("E9B79C") : Hex("9CCFC1"));
            if (boardHintText != null)
                boardHintText.text = selectedCell >= 0 ? "NOW TAP A MATCH, OPEN TILE, OR ORDER" : "DRAG TO MOVE  /  TAP TO SELECT";
            for (int cell = 0; cell < boardCells.Count; cell++)
            {
                Image tileImage = boardCells[cell].GetComponent<Image>();
                Color baseColor = ((cell / GameCatalog.BoardWidth) + (cell % GameCatalog.BoardWidth)) % 2 == 0 ? Hex("DAE6D9") : Hex("D1E0D3");
                bool occupied = MergeRules.FindItemAt(data, cell) >= 0;
                tileImage.color = cell == selectedCell ? Hex("F5D58C") :
                    (selectedCell >= 0 && !occupied ? Hex("C4DDC1") : baseColor);
            }
            for (int i = 0; i < data.items.Count; i++)
            {
                BoardItem item = data.items[i];
                if (item == null || item.cell < 0 || item.cell >= boardCells.Count) continue;
                RectTransform tile = boardCells[item.cell].GetComponent<RectTransform>();
                RectTransform token = CreateRect("Item " + GameCatalog.ItemNames[item.level], tile, new Vector2(0.075f, 0.08f), new Vector2(0.925f, 0.92f), LevelColor(item.level));
                Image tokenImage = token.GetComponent<Image>();
                tokenImage.raycastTarget = true;
                BoardItemDragHandler drag = token.gameObject.AddComponent<BoardItemDragHandler>();
                drag.Initialize(this, item.cell, item.level);
                RectTransform illustrationRect = CreateRect("Item illustration", token, new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.94f), Color.white);
                Image illustration = illustrationRect.GetComponent<Image>();
                illustration.sprite = itemSprites[item.level];
                illustration.type = Image.Type.Simple;
                illustration.preserveAspect = true;
                illustration.raycastTarget = false;
            }
        }

        private void RefreshTask(GameSaveData data)
        {
            bool canRestore = data.completedOrders[0] && data.completedOrders[1] && string.IsNullOrEmpty(data.restorationChoice) && data.coins >= GameCatalog.RestorationCost;
            bool restored = !string.IsNullOrEmpty(data.restorationChoice);
            restoreChoiceGroup.SetActive(canRestore);
            kettleButton.gameObject.SetActive(!canRestore);
            clearButton.gameObject.SetActive(!canRestore && MergeRules.FirstEmptyCell(data) < 0);
            if (restored)
                restorationText.text = "RESTORED  /  " + data.restorationChoice.ToUpperInvariant() + " PAINT  /  " + (data.completedOrders[2] ? "LOGBOOK TRAIL FOUND" : "THE HARBOR IS OPEN AGAIN");
            else if (canRestore)
                restorationText.text = "A choice for the Lantern Room is ready";
            else
            {
                int completed = (data.completedOrders[0] ? 1 : 0) + (data.completedOrders[1] ? 1 : 0);
                restorationText.text = "RESTORATION  /  " + completed + "/2 ORDERS  /  " + data.coins + "/8 SHELLS";
            }
        }

        private void ScheduleRefresh()
        {
            if (refreshRoutine == null && isActiveAndEnabled) refreshRoutine = StartCoroutine(RefreshNextFrame());
        }

        private IEnumerator RefreshNextFrame()
        {
            yield return null;
            refreshRoutine = null;
            Refresh();
        }

        public void TapBoardItem(int cell)
        {
            if (selectedCell == cell)
            {
                selectedCell = -1;
                feedbackItemLevel = 0;
                ShowTapFeedback("Selection cleared. Tap any sprig to choose it.");
                return;
            }
            if (selectedCell >= 0)
            {
                DropOnCell(selectedCell, cell);
                return;
            }

            selectedCell = cell;
            feedbackItemLevel = ItemLevelAt(cell);
            ShowTapFeedback("Selected. Tap a matching item, an open tile, or an order.");
        }

        public void TapEmptyCell(int cell)
        {
            if (selectedCell >= 0)
            {
                DropOnCell(selectedCell, cell);
                return;
            }
            feedbackItemLevel = 0;
            ShowTapFeedback("Tap an item first, then tap an open tile to move it.");
        }

        public void TapOrder(int orderIndex)
        {
            if (selectedCell >= 0)
            {
                DropOnOrder(selectedCell, orderIndex);
                return;
            }
            feedbackItemLevel = 0;
            ShowTapFeedback("Select a board item, then tap its matching harbor order.");
        }

        private void ShowTapFeedback(string message)
        {
            feedbackMessage = message;
            feedbackUntil = Time.unscaledTime + 3f;
            Refresh();
        }

        private int ItemLevelAt(int cell)
        {
            int index = MergeRules.FindItemAt(session.Data, cell);
            return index >= 0 ? session.Data.items[index].level : 0;
        }

        public void DropOnCell(int fromCell, int toCell)
        {
            feedbackItemLevel = ItemLevelAt(fromCell);
            selectedCell = -1;
            session.MoveOrMerge(fromCell, toCell);
        }

        public void DropOnOrder(int fromCell, int orderIndex)
        {
            feedbackItemLevel = ItemLevelAt(fromCell);
            selectedCell = -1;
            session.Deliver(fromCell, orderIndex);
        }

        public void BeginDrag(int cell, int level, PointerEventData eventData, out GameObject ghost)
        {
            RectTransform dragVisual = CreateRect("Dragged item ghost", root, Vector2.zero, Vector2.zero, LevelColor(level));
            dragVisual.anchorMin = Vector2.zero;
            dragVisual.anchorMax = Vector2.zero;
            dragVisual.sizeDelta = new Vector2(104, 104);
            dragVisual.position = eventData.position;
            dragVisual.GetComponent<Image>().raycastTarget = false;
            RectTransform iconRect = CreateRect("Dragged item illustration", dragVisual, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Color.white);
            Image icon = iconRect.GetComponent<Image>();
            icon.sprite = itemSprites[level];
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            ghost = dragVisual.gameObject;
        }

        public void MoveGhost(GameObject ghost, PointerEventData eventData)
        {
            if (ghost != null) ghost.transform.position = eventData.position;
        }

        private void OnMerged(int cell)
        {
            pendingPulseCell = cell;
            feedbackItemLevel = ItemLevelAt(cell);
        }

        private static int FindItemLevelInMessage(string message)
        {
            for (int level = 1; level <= GameCatalog.MaxItemLevel; level++)
                if (message.IndexOf(GameCatalog.ItemNames[level], StringComparison.OrdinalIgnoreCase) >= 0)
                    return level;
            return 0;
        }

        private void OnFeedback(string message)
        {
            int namedItemLevel = FindItemLevelInMessage(message);
            bool itemDeliveryFeedback = message.IndexOf("delighted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        message.IndexOf("requested item yet", StringComparison.OrdinalIgnoreCase) >= 0;
            if (namedItemLevel > 0) feedbackItemLevel = namedItemLevel;
            else if (!itemDeliveryFeedback) feedbackItemLevel = 0;
            feedbackMessage = message;
            feedbackUntil = Time.unscaledTime + 2.6f;
            RefreshFeedbackDisplay();
            if (message.StartsWith("Lovely!", System.StringComparison.Ordinal))
            {
                if (portraitIdle != null) portraitIdle.React();
                Play(mergeClip);
#if UNITY_ANDROID && !UNITY_EDITOR
                Handheld.Vibrate();
#endif
            }
            else if (message.Contains("delighted"))
            {
                if (portraitIdle != null) portraitIdle.React();
                Play(orderClip);
            }
            else if (message.Contains("shines"))
            {
                if (portraitIdle != null) portraitIdle.React();
                Play(restoreClip);
            }
            else if (message.Contains("sprig!")) Play(mergeClip);
        }

        private IEnumerator PulseCell(int cell)
        {
            if (cell < 0 || cell >= boardCells.Count) yield break;
            Transform token = boardCells[cell].transform.childCount > 0 ? boardCells[cell].transform.GetChild(0) : null;
            if (token == null) yield break;
            Vector3 original = token.localScale;
            float elapsed = 0f;
            while (elapsed < 0.16f && token != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.16f);
                float pop = 1f + 0.16f * Mathf.Sin(t * Mathf.PI);
                token.localScale = original * pop;
                yield return null;
            }
            if (token != null) token.localScale = original;
        }

        private void ShowPause()
        {
            if (pauseOverlay != null) return;
            pauseOverlay = AddPanel("Pause overlay", root, Vector2.zero, Vector2.one, new Color(0.05f, 0.16f, 0.20f, 0.78f)).gameObject;
            RectTransform card = AddPanel("Pause card", pauseOverlay.transform, new Vector2(0.13f, 0.39f), new Vector2(0.87f, 0.61f), Cream).rectTransform;
            AddText("Pause title", card, new Vector2(0.04f, 0.57f), new Vector2(0.96f, 0.93f), "A QUIET MOMENT", 25, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            AddText("Pause detail", card, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.64f), "Your harbor progress is saved on this device.", 17, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            AddButton("Resume", card, new Vector2(0.25f, 0.07f), new Vector2(0.75f, 0.38f), Sea, "BACK TO THE HARBOR", 16, ClosePause);
        }

        private void ClosePause()
        {
            if (pauseOverlay == null) return;
            Destroy(pauseOverlay);
            pauseOverlay = null;
        }

        private void ApplySafeArea()
        {
            if (root == null) return;
            Rect safe = Screen.safeArea;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
        }

        private void BuildSprites()
        {
            roundSprite = MakeRoundedSprite(48, 9);
            circleSprite = MakeRoundedSprite(48, 24);
            itemSprites[1] = Resources.Load<Sprite>("Items/Duneleaf");
            itemSprites[2] = Resources.Load<Sprite>("Items/TeaSprig");
            itemSprites[3] = Resources.Load<Sprite>("Items/TeaTin");
            itemSprites[4] = Resources.Load<Sprite>("Items/WarmCup");
            for (int level = 1; level <= GameCatalog.MaxItemLevel; level++)
                if (itemSprites[level] == null)
                    Debug.LogError("Missing original item illustration for level " + level + ". Check Assets/Resources/Items.");
        }

        private Sprite MakeRoundedSprite(int size, int radius)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Generated UI shape";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float r = radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = x < r ? r : (x >= size - r ? size - r - 1 : x);
                    float cy = y < r ? r : (y >= size - r ? size - r - 1 : y);
                    float dx = x - cx;
                    float dy = y - cy;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    byte alpha = (byte)(distance <= r - 1 ? 255 : (distance >= r ? 0 : Mathf.RoundToInt((r - distance) * 255)));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private void BuildAudio()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            mergeClip = MakeTone("Merge chime", 660f, 0.09f, 0.11f);
            orderClip = MakeTone("Order chime", 790f, 0.12f, 0.12f);
            restoreClip = MakeTone("Restoration chime", 520f, 0.18f, 0.13f);
        }

        private AudioClip MakeTone(string clipName, float frequency, float seconds, float volume)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * seconds));
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = Mathf.Min(1f, i / 180f) * Mathf.Clamp01((count - i) / 500f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
        }

        private RectTransform CreateRect(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject item = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = item.GetComponent<Image>();
            image.sprite = roundSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = true;
            return rect;
        }

        private Image AddPanel(string objectName, Transform parent, Vector2 min, Vector2 max, Color color, bool circle = false)
        {
            RectTransform rect = CreateRect(objectName, parent, min, max, color);
            Image image = rect.GetComponent<Image>();
            if (circle)
            {
                image.sprite = circleSprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
            }
            return image;
        }

        private Text AddText(string objectName, Transform parent, Vector2 min, Vector2 max, string content, int size, Color color, FontStyle style, TextAnchor alignment)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = new Vector2(3, 1);
            rect.offsetMax = new Vector2(-3, -1);
            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private Button AddButton(string objectName, Transform parent, Vector2 min, Vector2 max, Color color, string label, int size, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = CreateRect(objectName, parent, min, max, color);
            Image image = rect.GetComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(color, Ink, 0.12f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(onClick);
            AddText("Button label", rect, Vector2.zero, Vector2.one, label, size, Cream, FontStyle.Bold, TextAnchor.MiddleCenter);
            return button;
        }

        private void SetOffsets(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static Color LevelColor(int level)
        {
            switch (level)
            {
                case 1: return Hex("EFCB86");
                case 2: return Hex("9FCFC2");
                case 3: return Hex("83B2C0");
                default: return Hex("F0A57C");
            }
        }

        private static Color Hex(string value)
        {
            Color color;
            ColorUtility.TryParseHtmlString("#" + value, out color);
            return color;
        }

    }
}
