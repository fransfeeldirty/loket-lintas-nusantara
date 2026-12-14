using System;
using System.Collections.Generic;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LoketNusantara.Gameplay
{
    public enum HudState
    {
        LoadingModel,
        Ready,
        Recording,
        Evaluating,
        MicError
    }

    public sealed class LoketHudView : MonoBehaviour
    {
        private GameObject _mainMenuPanel;
        private GameObject _hudPlayPanel;
        private GameObject _introVideoPanel;
        private RawImage _introVideoRawImage;
        private Button _skipIntroVideoButton;
        private GameObject _storyOnboardingPanel;
        private GameObject _dialectHandbookPanel;
        private GameObject _settingsBackdropPanel;
        private GameObject _settingsModalPanel;
        private GameObject _reportOverlayPanel;

        private Text _topPatienceText;
        private Text _topSpText;
        private readonly Image[] _guestBadgeBgs = new Image[6];
        private readonly Text[] _guestBadgeLabels = new Text[6];
        private Text _npcSubtitleText;
        private Text _challengeHeaderText;
        private Text _challengePhraseText;
        private Text _stateStatusText;
        private GameObject _micErrorBanner;
        private Text _micErrorText;

        private GameObject _stampBanner;
        private Image _stampBannerImage;
        private Text _stampBannerText;
        private Sprite _stampPassSprite;
        private Sprite _stampFailSprite;
        private Sprite _pttNormalSprite;
        private Sprite _pttRecordingSprite;

        private Button _replayExampleButton;
        private Button _replaySelfButton;
        private Button _compareVoicesButton;
        private GameObject _exampleBadgeObj;
        private Text _exampleBadgeText;
        private Button _pushToTalkButton;
        private Text _pushToTalkLabel;

        private Text _mainMenuMicStatusText;
        private Text _mainMenuEndlessRecordText;
        private RectTransform _mainMenuMicMeterFill;
        private Button _mainMenuRecheckMicButton;
        private Button _mainMenuReplayStoryButton;
        private Button _startShiftButton;
        private Button _startEndlessButton;
        private bool _isEndlessHudMode;
        private bool _isShowingEndlessReport;

        private Text _storyStepLabel;
        private Text _storyTitleText;
        private Text _storyBodyText;
        private GameObject _storyMicCheckGroup;
        private RectTransform _storyMicMeterFill;
        private Text _storyMicResultBadgeText;
        private Button _storyNextButton;
        private Text _storyNextButtonLabel;
        private Button _storyMicTestButton;
        private Text _storyMicTestButtonLabel;
        private Button _storySkipButton;
        private Button _storyRecheckMicButton;
        private bool _pointerHeldOnOnboardingMic;
        private Text _settingsMicDeviceText;
        private Text _autoVadToggleLabel;
        private Text _reducedMotionToggleLabel;
        private Button _closeSettingsButton;

        private Text _reportTitleText;
        private Text _reportRankText;
        private Text _reportDetailsText;
        private Button _reportPlayAgainButton;
        private Button _reportPlayHighlightButton;
        private Text _reportPlayHighlightLabel;
        private Image _reportPanelImage;
        private Sprite _reportPanelPassSprite;
        private Sprite _reportPanelFiredSprite;
        private Image _pakBalaiPortraitImage;
        private Sprite _pakBalaiPassSprite;
        private Sprite _pakBalaiFiredSprite;
        private Image _reportDecisionStampImage;
        private Sprite _reportStampLulusSprite;
        private Sprite _reportStampDipecatSprite;

        private Transform _handbookListContainer;
        private Button _handbookCloseButton;
        private string _dialectHandbookSummaryText = string.Empty;
        private bool _returnToReportOnHandbookClose;

        private bool _currentBoundPhraseHasClip = true;
        private bool _selfReplayAvailable;
        private bool _pointerHeldOnPtt;
        private GameObject _preModalSelectedObject;
        public GameObject CurrentFocusedObject { get; private set; }

        private readonly RectTransform[] _waveformBars = new RectTransform[24];
        private readonly Image[] _waveformBarImages = new Image[24];

        public bool HasCustomMainMenuSprites { get; private set; }
        public bool HasCustomGameplayHudSprites { get; private set; }
        public bool HasCustomReportSprites { get; private set; }
        public HudState CurrentState { get; private set; } = HudState.Ready;
        public bool IsMainMenuVisible => _mainMenuPanel != null && _mainMenuPanel.activeSelf;
        public bool IsGameplayHudVisible => _hudPlayPanel != null && _hudPlayPanel.activeSelf;
        public bool IsIntroVideoVisible => _introVideoPanel != null && _introVideoPanel.activeSelf;
        public bool IsStoryOnboardingVisible => _storyOnboardingPanel != null && _storyOnboardingPanel.activeSelf;
        public bool IsDialectHandbookVisible => _dialectHandbookPanel != null && _dialectHandbookPanel.activeSelf;
        public string DialectHandbookSummaryText => _dialectHandbookSummaryText;
        public bool IsOnboardingMicCheckUiVisible => _storyMicCheckGroup != null && _storyMicCheckGroup.activeSelf;
        public string StoryOnboardingBodyText => _storyBodyText != null ? _storyBodyText.text : string.Empty;
        public string StoryOnboardingMicResultText => _storyMicResultBadgeText != null ? _storyMicResultBadgeText.text : string.Empty;
        public bool IsSettingsVisible => _settingsBackdropPanel != null && _settingsBackdropPanel.activeSelf;
        public bool IsShiftReportVisible => _reportOverlayPanel != null && _reportOverlayPanel.activeSelf;
        public bool IsExampleBadgeVisible => _exampleBadgeObj != null && _exampleBadgeObj.activeSelf;
        public string ExampleBadgeText => _exampleBadgeText != null ? _exampleBadgeText.text : string.Empty;
        public string EvaluationStampText => _stampBannerText != null ? _stampBannerText.text : string.Empty;
        public string ShiftReportTitleText => _reportTitleText != null ? _reportTitleText.text : string.Empty;
        public string ShiftReportRankText => _reportRankText != null ? _reportRankText.text : string.Empty;
        public string ShiftReportDetailsText => _reportDetailsText != null ? _reportDetailsText.text : string.Empty;

        public Button PushToTalkButton => _pushToTalkButton;
        public Button ReplayExampleButton => _replayExampleButton;
        public Button StartEndlessButton => _startEndlessButton;
        public string MainMenuEndlessRecordText => _mainMenuEndlessRecordText != null ? _mainMenuEndlessRecordText.text : string.Empty;
        public bool IsSelfReplayButtonInteractable => _replaySelfButton != null && _replaySelfButton.interactable;
        public bool IsCompareVoicesButtonInteractable => _compareVoicesButton != null && _compareVoicesButton.interactable;
        public bool IsReportHighlightButtonVisible => _reportPlayHighlightButton != null && _reportPlayHighlightButton.gameObject.activeSelf;
        public Button MainMenuReplayStoryButton => _mainMenuReplayStoryButton;
        public Transform SettingsModalTransform => _settingsModalPanel != null ? _settingsModalPanel.transform : null;
        public bool IsMainMenuRecheckMicVisible => _mainMenuRecheckMicButton != null && _mainMenuRecheckMicButton.gameObject.activeSelf;
        public RectTransform MainMenuMicMeterBar => _mainMenuMicMeterFill;

        public event Action OnStartShiftRequested;
        public event Action OnStartEndlessRequested;
        public event Action OnReplayStoryRequested;
        public event Action OnSkipIntroVideoRequested;
        public event Action OnOpenDialectHandbookRequested;
        public event Action OnCloseDialectHandbookRequested;
        public event Action<TribeProfile> OnPreviewTribeGreetingRequested;
        public event Action OnOnboardingNextRequested;
        public event Action OnOnboardingSkipRequested;
        public event Action OnOnboardingMicTestDown;
        public event Action OnOnboardingMicTestUp;
        public event Action OnKeyboardToggleOnboardingMicTestRequested;
        public event Action OnReplayExampleRequested;
        public event Action OnReplaySelfRequested;
        public event Action OnCompareVoicesRequested;
        public event Action OnReportPlayHighlightRequested;
        public event Action OnPushToTalkDown;
        public event Action OnPushToTalkUp;
        public event Action OnKeyboardTogglePushToTalkRequested;
        public event Action OnRecheckMicRequested;
        public event Action OnCycleMicDeviceRequested;
        public event Action OnToggleAutoVadRequested;
        public event Action OnToggleReducedMotionRequested;
        public event Action OnOpenSettingsRequested;
        public event Action OnReturnToMainMenuRequested;
        public event Action OnQuitRequested;

        private void Awake()
        {
            if (Application.isPlaying && _startShiftButton == null)
            {
                Canvas canvas = GetComponent<Canvas>();
                if (canvas != null)
                {
                    BuildRuntimeUi(canvas);
                }
            }
        }

        public void BuildRuntimeUi(Canvas rootCanvas)
        {
            if (rootCanvas == null)
            {
                throw new ArgumentNullException(nameof(rootCanvas));
            }

            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = rootCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = rootCanvas.gameObject.AddComponent<CanvasScaler>();
            }
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (rootCanvas.GetComponent<GraphicRaycaster>() == null)
            {
                rootCanvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            for (int i = rootCanvas.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = rootCanvas.transform.GetChild(i);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }

            BuildHudPlayLayer(rootCanvas.transform);
            BuildMainMenuLayer(rootCanvas.transform);
            BuildIntroVideoLayer(rootCanvas.transform);
            BuildStoryOnboardingLayer(rootCanvas.transform);
            BuildDialectHandbookLayer(rootCanvas.transform);
            BuildReportLayer(rootCanvas.transform);
            BuildSettingsModalLayer(rootCanvas.transform);

            ShowMainMenu();
        }

        private void BuildHudPlayLayer(Transform root)
        {
            _hudPlayPanel = CreatePanel("HudPlayLayer", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);

            Sprite topBarSprite = Resources.Load<Sprite>("UI/GameplayHUD/TopStatusStrip");
            Sprite subStripSprite = Resources.Load<Sprite>("UI/GameplayHUD/NpcSubtitleStrip");
            Sprite cardSprite = Resources.Load<Sprite>("UI/GameplayHUD/ChallengeDeskCard");
            Sprite badgeSprite = Resources.Load<Sprite>("UI/GameplayHUD/ExampleHonestyBadge");
            Sprite stampDefaultSprite = Resources.Load<Sprite>("UI/GameplayHUD/EvaluationStampBanner");
            _stampPassSprite = Resources.Load<Sprite>("UI/GameplayHUD/EvaluationStampBanner_Pass");
            _stampFailSprite = Resources.Load<Sprite>("UI/GameplayHUD/EvaluationStampBanner_Fail");

            GameObject topBar = CreatePanel(
                "TopStatusStrip",
                _hudPlayPanel.transform,
                new Vector2(0.03f, 0.91f),
                new Vector2(0.97f, 0.98f),
                Vector2.zero,
                Vector2.zero,
                topBarSprite != null ? Color.white : LoketTheme.PanelDarkTeak);
            if (topBarSprite != null)
            {
                Image topImg = topBar.GetComponent<Image>();
                topImg.sprite = topBarSprite;
                topImg.type = Image.Type.Simple;
            }
            else
            {
                AddBrassBorder(topBar, 2f);
            }

            GameObject badgeStrip = CreatePanel("ShiftBadgeStrip", topBar.transform, new Vector2(0.015f, 0.14f), new Vector2(0.44f, 0.86f), Vector2.zero, Vector2.zero, Color.clear);
            for (int i = 0; i < _guestBadgeBgs.Length; i++)
            {
                float x0 = i / 6f;
                float x1 = (i + 0.92f) / 6f;
                GameObject badgeGo = CreatePanel($"Badge_{i}", badgeStrip.transform, new Vector2(x0, 0f), new Vector2(x1, 1f), Vector2.zero, Vector2.zero, LoketTheme.ButtonSurfaceTeak);
                AddBrassBorder(badgeGo, 1f);
                _guestBadgeBgs[i] = badgeGo.GetComponent<Image>();
                _guestBadgeLabels[i] = CreateLabel("BadgeText", badgeGo.transform, $"{i + 1}", 14, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, Vector2.zero, Vector2.one);
                _guestBadgeLabels[i].fontStyle = FontStyle.Bold;
            }

            _topPatienceText = CreateLabel("PatienceText", topBar.transform, "Kesabaran: 3/3", 20, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.45f, 0f), new Vector2(0.64f, 1f));
            _topSpText = CreateLabel("SpText", topBar.transform, "SP: 0/3", 20, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.65f, 0f), new Vector2(0.84f, 1f));

            Button openSettingsBtn = CreateAccessibleButton("BtnOpenSettings", topBar.transform, "Pengaturan [Esc]", new Vector2(0.85f, 0.14f), new Vector2(0.985f, 0.86f), false, () => RequestToggleSettings());

            GameObject subPanel = CreatePanel(
                "NpcSubtitleStrip",
                _hudPlayPanel.transform,
                new Vector2(0.18f, 0.34f),
                new Vector2(0.82f, 0.41f),
                Vector2.zero,
                Vector2.zero,
                subStripSprite != null ? Color.white : LoketTheme.PanelDarkTeak);
            if (subStripSprite != null)
            {
                Image subImg = subPanel.GetComponent<Image>();
                subImg.sprite = subStripSprite;
                subImg.type = Image.Type.Simple;
            }
            _npcSubtitleText = CreateLabel("NpcSubtitle", subPanel.transform, "", 20, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

            _stampBanner = CreatePanel(
                "EvaluationStampBanner",
                _hudPlayPanel.transform,
                new Vector2(0.18f, 0.42f),
                new Vector2(0.82f, 0.58f),
                Vector2.zero,
                Vector2.zero,
                stampDefaultSprite != null ? Color.white : LoketTheme.StampPassGreen);
            _stampBannerImage = _stampBanner.GetComponent<Image>();
            if (stampDefaultSprite != null)
            {
                _stampBannerImage.sprite = stampDefaultSprite;
                _stampBannerImage.type = Image.Type.Simple;
            }
            else
            {
                AddBrassBorder(_stampBanner, 2.5f);
            }
            _stampBannerText = CreateLabel("StampText", _stampBanner.transform, "", 19, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.92f));
            _stampBanner.SetActive(false);

            GameObject card = CreatePanel(
                "ChallengeDeskCard",
                _hudPlayPanel.transform,
                new Vector2(0.14f, 0.03f),
                new Vector2(0.86f, 0.33f),
                Vector2.zero,
                Vector2.zero,
                cardSprite != null ? Color.white : LoketTheme.PanelDarkTeak);
            if (cardSprite != null)
            {
                Image cardImg = card.GetComponent<Image>();
                cardImg.sprite = cardSprite;
                cardImg.type = Image.Type.Simple;
            }
            else
            {
                AddBrassBorder(card, 2f);
            }

            _challengeHeaderText = CreateLabel("Header", card.transform, "TIRUKAN LOGAT DAERAH", 19, TextAnchor.MiddleLeft, LoketTheme.AccentAgedBrass, new Vector2(0.04f, 0.81f), new Vector2(0.64f, 0.95f));
            _stateStatusText = CreateLabel("StateStatus", card.transform, "Siap menerima suara", 17, TextAnchor.MiddleRight, LoketTheme.TextWarmIvory, new Vector2(0.64f, 0.81f), new Vector2(0.96f, 0.95f));

            _challengePhraseText = CreateLabel("TargetPhrase", card.transform, "\"...\"", 26, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.79f));

            GameObject waveRow = CreatePanel("WaveformContainer", card.transform, new Vector2(0.18f, 0.40f), new Vector2(0.82f, 0.50f), Vector2.zero, Vector2.zero, Color.clear);
            for (int i = 0; i < _waveformBars.Length; i++)
            {
                float x0 = i / (float)_waveformBars.Length;
                float x1 = (i + 0.65f) / _waveformBars.Length;
                GameObject bar = CreatePanel($"Bar_{i}", waveRow.transform, new Vector2(x0, 0.1f), new Vector2(x1, 0.35f), Vector2.zero, Vector2.zero, LoketTheme.AccentAgedBrass);
                _waveformBars[i] = bar.GetComponent<RectTransform>();
                _waveformBarImages[i] = bar.GetComponent<Image>();
            }

            _replaySelfButton = CreateAccessibleButton("BtnReplaySelf", card.transform, "Dengar Suaramu [R]", new Vector2(0.04f, 0.25f), new Vector2(0.48f, 0.38f), false, () =>
            {
                if (!Input.GetKey(KeyCode.Space))
                {
                    OnReplaySelfRequested?.Invoke();
                }
            });
            _replaySelfButton.interactable = false;
            _compareVoicesButton = CreateAccessibleButton("BtnCompareVoices", card.transform, "Asli vs Kamu [C]", new Vector2(0.52f, 0.25f), new Vector2(0.96f, 0.38f), false, () =>
            {
                if (!Input.GetKey(KeyCode.Space))
                {
                    OnCompareVoicesRequested?.Invoke();
                }
            });
            _compareVoicesButton.interactable = false;

            _replayExampleButton = CreateAccessibleButton("BtnReplayExample", card.transform, "Dengar Contoh [Spasi]", new Vector2(0.04f, 0.05f), new Vector2(0.34f, 0.22f), false, () =>
            {
                if (!Input.GetKey(KeyCode.Space))
                {
                    OnReplayExampleRequested?.Invoke();
                }
            });

            _exampleBadgeObj = CreatePanel("ExampleHonestyBadge", card.transform, new Vector2(0.35f, 0.07f), new Vector2(0.51f, 0.20f), Vector2.zero, Vector2.zero, badgeSprite != null ? Color.white : LoketTheme.ButtonSurfaceTeak);
            if (badgeSprite != null)
            {
                Image badgeImg = _exampleBadgeObj.GetComponent<Image>();
                badgeImg.sprite = badgeSprite;
                badgeImg.type = Image.Type.Simple;
            }
            else
            {
                AddBrassBorder(_exampleBadgeObj, 1f);
            }
            _exampleBadgeText = CreateLabel("BadgeLabel", _exampleBadgeObj.transform, "[CONTOH AWAL]", 15, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, Vector2.zero, Vector2.one);

            _pushToTalkButton = CreateAccessibleButton("BtnPushToTalk", card.transform, "Tahan [V] atau Klik Tahan untuk Bicara", new Vector2(0.53f, 0.05f), new Vector2(0.96f, 0.22f), true, () =>
            {
                if (_pointerHeldOnPtt)
                {
                    _pointerHeldOnPtt = false;
                    return;
                }
                if (!Input.GetKey(KeyCode.Space))
                {
                    OnKeyboardTogglePushToTalkRequested?.Invoke();
                }
            });
            _pushToTalkLabel = _pushToTalkButton.GetComponentInChildren<Text>();

            Color darkInk = new Color(0.102f, 0.078f, 0.063f, 1f);
            bool hudApplied = topBarSprite != null && subStripSprite != null && cardSprite != null && badgeSprite != null
                && _stampPassSprite != null && _stampFailSprite != null;
            hudApplied &= ApplyGameplayHudButtonSprites(openSettingsBtn, "BtnOpenSettings", LoketTheme.TextWarmIvory, hasDisabledSprite: false, new Vector2(0.18f, 0.08f), new Vector2(0.95f, 0.92f), 16);
            hudApplied &= ApplyGameplayHudButtonSprites(_replaySelfButton, "BtnReplaySelf", LoketTheme.TextWarmIvory, hasDisabledSprite: true, new Vector2(0.10f, 0.08f), new Vector2(0.94f, 0.92f), 17);
            hudApplied &= ApplyGameplayHudButtonSprites(_compareVoicesButton, "BtnCompareVoices", LoketTheme.TextWarmIvory, hasDisabledSprite: true, new Vector2(0.10f, 0.08f), new Vector2(0.94f, 0.92f), 17);
            hudApplied &= ApplyGameplayHudButtonSprites(_replayExampleButton, "BtnReplayExample", darkInk, hasDisabledSprite: true, new Vector2(0.13f, 0.08f), new Vector2(0.94f, 0.92f), 17);
            hudApplied &= ApplyGameplayHudButtonSprites(_pushToTalkButton, "BtnPushToTalk", darkInk, hasDisabledSprite: true, new Vector2(0.11f, 0.08f), new Vector2(0.95f, 0.92f), 18);
            _pttNormalSprite = Resources.Load<Sprite>("UI/GameplayHUD/BtnPushToTalk_Normal");
            _pttRecordingSprite = Resources.Load<Sprite>("UI/GameplayHUD/BtnPushToTalk_Recording");
            HasCustomGameplayHudSprites = hudApplied && _pttNormalSprite != null && _pttRecordingSprite != null;

            var trigger = _pushToTalkButton.gameObject.AddComponent<EventTrigger>();
            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ =>
            {
                _pointerHeldOnPtt = true;
                OnPushToTalkDown?.Invoke();
            });
            trigger.triggers.Add(downEntry);

            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => OnPushToTalkUp?.Invoke());
            trigger.triggers.Add(upEntry);

            _micErrorBanner = CreatePanel("MicErrorBanner", _hudPlayPanel.transform, new Vector2(0.20f, 0.54f), new Vector2(0.80f, 0.68f), Vector2.zero, Vector2.zero, LoketTheme.StampFailRed);
            AddBrassBorder(_micErrorBanner, 2f);
            _micErrorText = CreateLabel("MicErrText", _micErrorBanner.transform, "Mikrofon tidak terdeteksi.", 21, TextAnchor.MiddleLeft, LoketTheme.TextWarmIvory, new Vector2(0.03f, 0.10f), new Vector2(0.68f, 0.90f));
            CreateAccessibleButton("BtnRecheckMicInline", _micErrorBanner.transform, "Periksa Ulang Mikrofon", new Vector2(0.70f, 0.18f), new Vector2(0.97f, 0.82f), true, () => OnRecheckMicRequested?.Invoke());
            _micErrorBanner.SetActive(false);
        }

        private static bool ApplyGameplayHudButtonSprites(
            Button button,
            string spritePrefix,
            Color labelColor,
            bool hasDisabledSprite,
            Vector2 labelAnchorMin,
            Vector2 labelAnchorMax,
            int fontSize)
        {
            if (button == null)
            {
                return false;
            }

            Sprite normal = Resources.Load<Sprite>($"UI/GameplayHUD/{spritePrefix}_Normal");
            Sprite hover = Resources.Load<Sprite>($"UI/GameplayHUD/{spritePrefix}_Hover");
            Sprite pressed = Resources.Load<Sprite>($"UI/GameplayHUD/{spritePrefix}_Pressed");
            Sprite disabled = hasDisabledSprite ? Resources.Load<Sprite>($"UI/GameplayHUD/{spritePrefix}_Disabled") : normal;
            if (normal == null || hover == null || pressed == null || disabled == null)
            {
                return false;
            }

            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = normal;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }

            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = pressed,
                selectedSprite = hover,
                disabledSprite = disabled
            };

            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.color = labelColor;
                RectTransform labelRt = label.rectTransform;
                labelRt.anchorMin = labelAnchorMin;
                labelRt.anchorMax = labelAnchorMax;
                label.fontSize = fontSize;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = fontSize;
            }

            return true;
        }

        private void BuildMainMenuLayer(Transform root)
        {
            Sprite panelSprite = Resources.Load<Sprite>("UI/MainMenu/Panel_LoketCenter_2x");
            Sprite logoSprite = Resources.Load<Sprite>("UI/MainMenu/Logo_LoketLintasNusantara");

            _mainMenuPanel = CreatePanel("MainMenuOverlay", root, new Vector2(0.20f, 0.12f), new Vector2(0.80f, 0.88f), Vector2.zero, Vector2.zero, panelSprite != null ? Color.white : LoketTheme.PanelDarkTeak);
            if (panelSprite != null)
            {
                Image panelImg = _mainMenuPanel.GetComponent<Image>();
                panelImg.sprite = panelSprite;
                panelImg.type = Image.Type.Simple;
                panelImg.color = Color.white;
            }
            else
            {
                AddBrassBorder(_mainMenuPanel, 3f);
            }

            if (logoSprite != null)
            {
                GameObject logoGo = CreatePanel("LogoHeader", _mainMenuPanel.transform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero, Color.white);
                Image logoImg = logoGo.GetComponent<Image>();
                logoImg.sprite = logoSprite;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
            }
            else
            {
                CreateLabel("Title", _mainMenuPanel.transform, "LOKET LINTAS NUSANTARA", 42, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f));
            }

            CreateLabel("Subtitle", _mainMenuPanel.transform, "Ujian Pelayanan Suara & Logat Daerah Indonesia (6 Tamu Reguler atau Mode Lembur)", 17, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.06f, 0.735f), new Vector2(0.94f, 0.785f));

            _mainMenuEndlessRecordText = CreateLabel("EndlessRecordSummary", _mainMenuPanel.transform, LocalProgressStore.FormatEndlessRecordSummary(null), 15, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.06f, 0.692f), new Vector2(0.94f, 0.735f));

            _mainMenuMicStatusText = CreateLabel("MicStatus", _mainMenuPanel.transform, "Status Mikrofon: Memeriksa perangkat...", 17, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.08f, 0.635f), new Vector2(0.92f, 0.69f));

            GameObject meterTrack = CreatePanel("MainMenuMicMeterTrack", _mainMenuPanel.transform, new Vector2(0.24f, 0.59f), new Vector2(0.76f, 0.625f), Vector2.zero, Vector2.zero, LoketTheme.ButtonSurfaceTeak);
            AddBrassBorder(meterTrack, 1f);
            GameObject meterFill = CreatePanel("MainMenuMicMeterFill", meterTrack.transform, Vector2.zero, new Vector2(0.08f, 1f), Vector2.zero, Vector2.zero, LoketTheme.AccentAgedBrass);
            _mainMenuMicMeterFill = meterFill.GetComponent<RectTransform>();

            _startShiftButton = CreateAccessibleButton("BtnStartShift", _mainMenuPanel.transform, "Mulai Shift Reguler", new Vector2(0.24f, 0.47f), new Vector2(0.495f, 0.56f), true, () => OnStartShiftRequested?.Invoke());
            _startEndlessButton = CreateAccessibleButton("BtnStartEndless", _mainMenuPanel.transform, "Mode Lembur (Endless)", new Vector2(0.505f, 0.47f), new Vector2(0.76f, 0.56f), false, () => OnStartEndlessRequested?.Invoke());
            Button handbookBtn = CreateAccessibleButton("BtnMainMenuHandbook", _mainMenuPanel.transform, "Buku Panduan Logat & Rekor", new Vector2(0.24f, 0.37f), new Vector2(0.50f, 0.44f), false, () => OnOpenDialectHandbookRequested?.Invoke());
            _mainMenuReplayStoryButton = CreateAccessibleButton("BtnReplayStory", _mainMenuPanel.transform, "Putar Ulang Cerita", new Vector2(0.51f, 0.37f), new Vector2(0.76f, 0.44f), false, () => OnReplayStoryRequested?.Invoke());
            Button settingsBtn = CreateAccessibleButton("BtnMenuSettings", _mainMenuPanel.transform, "Pengaturan Mikrofon & Kamera", new Vector2(0.24f, 0.26f), new Vector2(0.76f, 0.34f), false, () => RequestToggleSettings());
            _mainMenuRecheckMicButton = CreateAccessibleButton("BtnMainMenuRecheckMic", _mainMenuPanel.transform, "Periksa Ulang Mikrofon", new Vector2(0.28f, 0.17f), new Vector2(0.72f, 0.24f), false, () => OnRecheckMicRequested?.Invoke());
            Button quitBtn = CreateAccessibleButton("BtnQuit", _mainMenuPanel.transform, "Keluar Permainan", new Vector2(0.24f, 0.06f), new Vector2(0.76f, 0.14f), false, () => OnQuitRequested?.Invoke());

            Color darkInk = new Color(0.102f, 0.078f, 0.063f, 1f);
            Color deepCrimson = new Color(0.478f, 0.094f, 0.106f, 1f);

            bool allApplied = panelSprite != null && logoSprite != null;
            allApplied &= ApplyCustomButtonSprites(_startShiftButton, "BtnStartShift", darkInk, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), 17);
            ApplyCustomButtonSprites(_startEndlessButton, "BtnReplayStory", darkInk, new Vector2(0.16f, 0.08f), new Vector2(0.94f, 0.92f), 16);
            allApplied &= ApplyCustomButtonSprites(handbookBtn, "BtnMainMenuHandbook", darkInk, new Vector2(0.14f, 0.08f), new Vector2(0.95f, 0.78f), 15);
            allApplied &= ApplyCustomButtonSprites(_mainMenuReplayStoryButton, "BtnReplayStory", darkInk, new Vector2(0.20f, 0.08f), new Vector2(0.95f, 0.92f), 16);
            allApplied &= ApplyCustomButtonSprites(settingsBtn, "BtnMenuSettings", LoketTheme.TextWarmIvory);
            allApplied &= ApplyCustomButtonSprites(_mainMenuRecheckMicButton, "BtnMainMenuRecheckMic", deepCrimson);
            allApplied &= ApplyCustomButtonSprites(quitBtn, "BtnQuit", LoketTheme.TextWarmIvory);
            HasCustomMainMenuSprites = allApplied;
        }

        private static bool ApplyCustomButtonSprites(
            Button button,
            string spritePrefix,
            Color labelColor,
            Vector2? labelAnchorMin = null,
            Vector2? labelAnchorMax = null,
            int customFontSize = 0)
        {
            if (button == null)
            {
                return false;
            }

            Sprite normal = Resources.Load<Sprite>($"UI/MainMenu/{spritePrefix}_Normal");
            Sprite hover = Resources.Load<Sprite>($"UI/MainMenu/{spritePrefix}_Hover");
            Sprite pressed = Resources.Load<Sprite>($"UI/MainMenu/{spritePrefix}_Pressed");
            if (normal == null || hover == null || pressed == null)
            {
                return false;
            }

            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = normal;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }

            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = pressed,
                selectedSprite = hover,
                disabledSprite = normal
            };

            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.color = labelColor;
                if (labelAnchorMin.HasValue && labelAnchorMax.HasValue)
                {
                    RectTransform labelRt = label.rectTransform;
                    labelRt.anchorMin = labelAnchorMin.Value;
                    labelRt.anchorMax = labelAnchorMax.Value;
                }
                if (customFontSize > 0)
                {
                    label.fontSize = customFontSize;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 12;
                    label.resizeTextMaxSize = customFontSize;
                }
            }

            return true;
        }

        public Color GetMainMenuButtonLabelColor(string buttonName)
        {
            if (_mainMenuPanel == null || string.IsNullOrWhiteSpace(buttonName))
            {
                return Color.clear;
            }
            Transform tf = _mainMenuPanel.transform.Find(buttonName);
            Text txt = tf != null ? tf.GetComponentInChildren<Text>() : null;
            return txt != null ? txt.color : Color.clear;
        }

        private void BuildIntroVideoLayer(Transform root)
        {
            _introVideoPanel = CreatePanel("IntroVideoOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.047f, 0.035f, 0.027f, 1f));

            var videoGo = new GameObject("IntroVideoSurface", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            videoGo.transform.SetParent(_introVideoPanel.transform, false);
            var rt = videoGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _introVideoRawImage = videoGo.GetComponent<RawImage>();
            _introVideoRawImage.color = Color.white;
            _introVideoRawImage.raycastTarget = false;

            var fitter = videoGo.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;

            _skipIntroVideoButton = CreateAccessibleButton("BtnSkipIntroVideo", _introVideoPanel.transform, "Lewati Video [Spasi/Esc]", new Vector2(0.74f, 0.04f), new Vector2(0.96f, 0.12f), true, () =>
            {
                if (!Input.GetKey(KeyCode.Space))
                {
                    OnSkipIntroVideoRequested?.Invoke();
                }
            });

            _introVideoPanel.SetActive(false);
        }

        private void BuildDialectHandbookLayer(Transform root)
        {
            _dialectHandbookPanel = CreatePanel("DialectHandbookOverlay", root, new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f), Vector2.zero, Vector2.zero, LoketTheme.PanelSolidTeak);
            AddBrassBorder(_dialectHandbookPanel, 3f);

            CreateLabel("HandbookTitle", _dialectHandbookPanel.transform, "BUKU PANDUAN LOGAT NUSANTARA", 34, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));
            CreateLabel("HandbookSubtitle", _dialectHandbookPanel.transform, "Dengarkan sapaan asli tiap suku dan pantau rekor kelulusan terbaikmu.", 19, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.86f));

            GameObject listObj = CreatePanel("HandbookListContainer", _dialectHandbookPanel.transform, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.79f), Vector2.zero, Vector2.zero, Color.clear);
            _handbookListContainer = listObj.transform;

            _handbookCloseButton = CreateAccessibleButton("BtnCloseHandbook", _dialectHandbookPanel.transform, "Tutup Buku Panduan [Esc]", new Vector2(0.30f, 0.03f), new Vector2(0.70f, 0.12f), true, () => CloseDialectHandbook());
            _dialectHandbookPanel.SetActive(false);
        }

        private void BuildStoryOnboardingLayer(Transform root)
        {
            _storyOnboardingPanel = CreatePanel("StoryOnboardingOverlay", root, new Vector2(0.16f, 0.14f), new Vector2(0.84f, 0.86f), Vector2.zero, Vector2.zero, LoketTheme.PanelSolidTeak);
            AddBrassBorder(_storyOnboardingPanel, 3f);

            _storyStepLabel = CreateLabel("StoryStep", _storyOnboardingPanel.transform, "SURAT TUGAS HARI PERTAMA (1/3)", 20, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.94f));
            _storyTitleText = CreateLabel("StoryTitle", _storyOnboardingPanel.transform, "", 32, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.83f));
            _storyBodyText = CreateLabel("StoryBody", _storyOnboardingPanel.transform, "", 24, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.66f));

            _storyMicCheckGroup = CreatePanel("StoryMicCheckGroup", _storyOnboardingPanel.transform, new Vector2(0.12f, 0.20f), new Vector2(0.88f, 0.44f), Vector2.zero, Vector2.zero, Color.clear);

            GameObject meterTrack = CreatePanel("OnboardingMicMeterTrack", _storyMicCheckGroup.transform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.90f), Vector2.zero, Vector2.zero, LoketTheme.ButtonSurfaceTeak);
            AddBrassBorder(meterTrack, 1.5f);
            GameObject meterFill = CreatePanel("OnboardingMicMeterFill", meterTrack.transform, Vector2.zero, new Vector2(0.05f, 1f), Vector2.zero, Vector2.zero, LoketTheme.AccentAgedBrass);
            _storyMicMeterFill = meterFill.GetComponent<RectTransform>();

            _storyMicResultBadgeText = CreateLabel("MicCheckResultBadge", _storyMicCheckGroup.transform, "Status: Belum diuji", 20, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.68f));

            _storyMicTestButton = CreateAccessibleButton("BtnOnboardingMicTest", _storyMicCheckGroup.transform, "Tahan [V] atau Klik Tahan untuk Uji Suara", new Vector2(0.04f, 0.04f), new Vector2(0.62f, 0.40f), true, () =>
            {
                if (_pointerHeldOnOnboardingMic)
                {
                    _pointerHeldOnOnboardingMic = false;
                    return;
                }
                if (!Input.GetKey(KeyCode.Space))
                {
                    OnKeyboardToggleOnboardingMicTestRequested?.Invoke();
                }
            });
            _storyMicTestButtonLabel = _storyMicTestButton.GetComponentInChildren<Text>();

            var trigger = _storyMicTestButton.gameObject.AddComponent<EventTrigger>();
            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ =>
            {
                _pointerHeldOnOnboardingMic = true;
                OnOnboardingMicTestDown?.Invoke();
            });
            trigger.triggers.Add(downEntry);
            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => OnOnboardingMicTestUp?.Invoke());
            trigger.triggers.Add(upEntry);

            _storyRecheckMicButton = CreateAccessibleButton("BtnOnboardingRecheckMic", _storyMicCheckGroup.transform, "Periksa Ulang Mic", new Vector2(0.65f, 0.04f), new Vector2(0.96f, 0.40f), false, () => OnRecheckMicRequested?.Invoke());

            _storySkipButton = CreateAccessibleButton("BtnStorySkip", _storyOnboardingPanel.transform, "Lewati Prolog", new Vector2(0.08f, 0.06f), new Vector2(0.46f, 0.17f), false, () => OnOnboardingSkipRequested?.Invoke());
            _storyNextButton = CreateAccessibleButton("BtnStoryNext", _storyOnboardingPanel.transform, "Lanjut [Spasi/Enter]", new Vector2(0.54f, 0.06f), new Vector2(0.92f, 0.17f), true, () => OnOnboardingNextRequested?.Invoke());
            _storyNextButtonLabel = _storyNextButton.GetComponentInChildren<Text>();

            _storyOnboardingPanel.SetActive(false);
        }

        private void BuildReportLayer(Transform root)
        {
            _reportPanelPassSprite = Resources.Load<Sprite>("UI/ShiftReport/ReportPanel_Pass");
            _reportPanelFiredSprite = Resources.Load<Sprite>("UI/ShiftReport/ReportPanel_Fired");
            _pakBalaiPassSprite = Resources.Load<Sprite>("UI/ShiftReport/PakBalai_Portrait_Pass");
            _pakBalaiFiredSprite = Resources.Load<Sprite>("UI/ShiftReport/PakBalai_Portrait_Fired");
            _reportStampLulusSprite = Resources.Load<Sprite>("UI/ShiftReport/ReportStamp_Lulus");
            _reportStampDipecatSprite = Resources.Load<Sprite>("UI/ShiftReport/ReportStamp_Dipecat");

            _reportOverlayPanel = CreatePanel(
                "ShiftReportOverlay",
                root,
                new Vector2(0.10f, 0.08f),
                new Vector2(0.90f, 0.92f),
                Vector2.zero,
                Vector2.zero,
                _reportPanelPassSprite != null ? Color.white : LoketTheme.PanelSolidTeak);
            _reportPanelImage = _reportOverlayPanel.GetComponent<Image>();
            if (_reportPanelPassSprite != null)
            {
                _reportPanelImage.sprite = _reportPanelPassSprite;
                _reportPanelImage.type = Image.Type.Simple;
            }
            else
            {
                AddBrassBorder(_reportOverlayPanel, 3f);
            }

            GameObject portraitGo = CreatePanel("PakBalaiPortrait", _reportOverlayPanel.transform, new Vector2(0.03f, 0.19f), new Vector2(0.35f, 0.87f), Vector2.zero, Vector2.zero, _pakBalaiPassSprite != null ? Color.white : Color.clear);
            _pakBalaiPortraitImage = portraitGo.GetComponent<Image>();
            _pakBalaiPortraitImage.preserveAspect = true;
            _pakBalaiPortraitImage.raycastTarget = false;
            if (_pakBalaiPassSprite != null)
            {
                _pakBalaiPortraitImage.sprite = _pakBalaiPassSprite;
            }

            GameObject stampGo = CreatePanel("ReportDecisionStamp", _reportOverlayPanel.transform, new Vector2(0.05f, 0.05f), new Vector2(0.33f, 0.16f), Vector2.zero, Vector2.zero, _reportStampLulusSprite != null ? Color.white : Color.clear);
            _reportDecisionStampImage = stampGo.GetComponent<Image>();
            _reportDecisionStampImage.preserveAspect = true;
            _reportDecisionStampImage.raycastTarget = false;
            if (_reportStampLulusSprite != null)
            {
                _reportDecisionStampImage.sprite = _reportStampLulusSprite;
            }

            _reportTitleText = CreateLabel("ReportTitle", _reportOverlayPanel.transform, "RAPOR EVALUASI PEGAWAI LOKET", 27, TextAnchor.MiddleLeft, LoketTheme.AccentAgedBrass, new Vector2(0.38f, 0.84f), new Vector2(0.96f, 0.94f));
            _reportTitleText.resizeTextForBestFit = true;
            _reportTitleText.resizeTextMinSize = 18;
            _reportTitleText.resizeTextMaxSize = 27;

            _reportRankText = CreateLabel("ReportRank", _reportOverlayPanel.transform, "", 21, TextAnchor.MiddleLeft, LoketTheme.TextWarmIvory, new Vector2(0.38f, 0.77f), new Vector2(0.96f, 0.835f));
            _reportDetailsText = CreateLabel("ReportDetails", _reportOverlayPanel.transform, "", 18, TextAnchor.UpperLeft, LoketTheme.TextWarmIvory, new Vector2(0.38f, 0.27f), new Vector2(0.96f, 0.75f));

            _reportPlayHighlightButton = CreateAccessibleButton("BtnReportPlayHighlight", _reportOverlayPanel.transform, "Putar Momen Terkocak", new Vector2(0.38f, 0.18f), new Vector2(0.96f, 0.255f), false, () => OnReportPlayHighlightRequested?.Invoke());
            _reportPlayHighlightLabel = _reportPlayHighlightButton.GetComponentInChildren<Text>();
            _reportPlayHighlightButton.gameObject.SetActive(false);

            _reportPlayAgainButton = CreateAccessibleButton("BtnPlayAgain", _reportOverlayPanel.transform, "Main Shift Baru (Acak Lagi)", new Vector2(0.38f, 0.05f), new Vector2(0.57f, 0.15f), true, () =>
            {
                if (_isShowingEndlessReport)
                {
                    OnStartEndlessRequested?.Invoke();
                }
                else
                {
                    OnStartShiftRequested?.Invoke();
                }
            });
            Button reportHandbookBtn = CreateAccessibleButton("BtnReportHandbook", _reportOverlayPanel.transform, "Buku Panduan Logat", new Vector2(0.585f, 0.05f), new Vector2(0.775f, 0.15f), false, () => OnOpenDialectHandbookRequested?.Invoke());
            Button backMenuBtn = CreateAccessibleButton("BtnBackMenu", _reportOverlayPanel.transform, "Menu Utama", new Vector2(0.79f, 0.05f), new Vector2(0.96f, 0.15f), false, () => OnReturnToMainMenuRequested?.Invoke());

            Color darkInk = new Color(0.102f, 0.078f, 0.063f, 1f);
            bool reportApplied = _reportPanelPassSprite != null && _reportPanelFiredSprite != null
                && _pakBalaiPassSprite != null && _pakBalaiFiredSprite != null
                && _reportStampLulusSprite != null && _reportStampDipecatSprite != null;
            reportApplied &= ApplyCustomButtonSpritesFromFolder(_reportPlayHighlightButton, "UI/ShiftReport", "BtnReportPlayHighlight", LoketTheme.TextWarmIvory, new Vector2(0.07f, 0.08f), new Vector2(0.95f, 0.92f), 17);
            reportApplied &= ApplyCustomButtonSpritesFromFolder(_reportPlayAgainButton, "UI/ShiftReport", "BtnPlayAgain", darkInk, new Vector2(0.16f, 0.08f), new Vector2(0.95f, 0.92f), 16);
            reportApplied &= ApplyCustomButtonSpritesFromFolder(reportHandbookBtn, "UI/ShiftReport", "BtnReportHandbook", darkInk, new Vector2(0.16f, 0.08f), new Vector2(0.95f, 0.92f), 16);
            reportApplied &= ApplyCustomButtonSpritesFromFolder(backMenuBtn, "UI/ShiftReport", "BtnBackMenu", LoketTheme.TextWarmIvory, new Vector2(0.16f, 0.08f), new Vector2(0.95f, 0.92f), 16);
            HasCustomReportSprites = reportApplied;

            _reportOverlayPanel.SetActive(false);
        }

        private static bool ApplyCustomButtonSpritesFromFolder(
            Button button,
            string resourceFolder,
            string spritePrefix,
            Color labelColor,
            Vector2 labelAnchorMin,
            Vector2 labelAnchorMax,
            int fontSize)
        {
            if (button == null)
            {
                return false;
            }

            Sprite normal = Resources.Load<Sprite>($"{resourceFolder}/{spritePrefix}_Normal");
            Sprite hover = Resources.Load<Sprite>($"{resourceFolder}/{spritePrefix}_Hover");
            Sprite pressed = Resources.Load<Sprite>($"{resourceFolder}/{spritePrefix}_Pressed");
            if (normal == null || hover == null || pressed == null)
            {
                return false;
            }

            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = normal;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }

            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = pressed,
                selectedSprite = hover,
                disabledSprite = normal
            };

            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.color = labelColor;
                RectTransform labelRt = label.rectTransform;
                labelRt.anchorMin = labelAnchorMin;
                labelRt.anchorMax = labelAnchorMax;
                label.fontSize = fontSize;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = fontSize;
            }

            return true;
        }

        private void BuildSettingsModalLayer(Transform root)
        {
            _settingsBackdropPanel = CreatePanel("SettingsModalBackdrop", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.03f, 0.02f, 0.78f));

            _settingsModalPanel = CreatePanel("SettingsModal", _settingsBackdropPanel.transform, new Vector2(0.25f, 0.18f), new Vector2(0.75f, 0.82f), Vector2.zero, Vector2.zero, LoketTheme.PanelSolidTeak);
            AddBrassBorder(_settingsModalPanel, 3f);

            CreateLabel("SettingsHeading", _settingsModalPanel.transform, "PENGATURAN AUDIO & AKSESIBILITAS", 30, TextAnchor.MiddleCenter, LoketTheme.AccentAgedBrass, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.94f));
            _settingsMicDeviceText = CreateLabel("MicDeviceLabel", _settingsModalPanel.transform, "Mikrofon Aktif: -", 20, TextAnchor.MiddleCenter, LoketTheme.TextWarmIvory, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.80f));

            Button btnCycle = CreateAccessibleButton("BtnCycleMic", _settingsModalPanel.transform, "Ganti Perangkat Mikrofon", new Vector2(0.10f, 0.54f), new Vector2(0.52f, 0.65f), false, () => OnCycleMicDeviceRequested?.Invoke());
            Button btnRecheck = CreateAccessibleButton("BtnRecheckMicModal", _settingsModalPanel.transform, "Periksa Ulang Mikrofon", new Vector2(0.55f, 0.54f), new Vector2(0.90f, 0.65f), false, () => OnRecheckMicRequested?.Invoke());

            Button vadBtn = CreateAccessibleButton("BtnToggleVad", _settingsModalPanel.transform, "Mode Bicara: Tahan Tombol V (Push-to-Talk)", new Vector2(0.15f, 0.39f), new Vector2(0.85f, 0.50f), false, () => OnToggleAutoVadRequested?.Invoke());
            _autoVadToggleLabel = vadBtn.GetComponentInChildren<Text>();

            Button motionBtn = CreateAccessibleButton("BtnToggleMotion", _settingsModalPanel.transform, "Gerak Paralaks Kamera: Aktif", new Vector2(0.15f, 0.24f), new Vector2(0.85f, 0.35f), false, () => OnToggleReducedMotionRequested?.Invoke());
            _reducedMotionToggleLabel = motionBtn.GetComponentInChildren<Text>();

            _closeSettingsButton = CreateAccessibleButton("BtnCloseSettings", _settingsModalPanel.transform, "Tutup Pengaturan [Esc]", new Vector2(0.28f, 0.08f), new Vector2(0.72f, 0.19f), true, () => SetSettingsVisible(false));

            WireCircularVerticalNavigation(new Selectable[] { btnCycle, btnRecheck, vadBtn, motionBtn, _closeSettingsButton });
            _settingsBackdropPanel.SetActive(false);
        }

        private static void WireCircularVerticalNavigation(Selectable[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                Selectable prev = controls[(i - 1 + controls.Length) % controls.Length];
                Selectable next = controls[(i + 1) % controls.Length];
                controls[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = prev,
                    selectOnLeft = prev,
                    selectOnDown = next,
                    selectOnRight = next
                };
            }
        }

        private void RequestToggleSettings()
        {
            if (OnOpenSettingsRequested != null)
            {
                OnOpenSettingsRequested.Invoke();
            }
            else
            {
                ToggleSettingsModal();
            }
        }

        private void HideAllPrimaryPanels()
        {
            if (_mainMenuPanel != null)
            {
                _mainMenuPanel.SetActive(false);
            }
            if (_hudPlayPanel != null)
            {
                _hudPlayPanel.SetActive(false);
            }
            if (_introVideoPanel != null)
            {
                _introVideoPanel.SetActive(false);
            }
            if (_storyOnboardingPanel != null)
            {
                _storyOnboardingPanel.SetActive(false);
            }
            if (_dialectHandbookPanel != null)
            {
                _dialectHandbookPanel.SetActive(false);
            }
            if (_reportOverlayPanel != null)
            {
                _reportOverlayPanel.SetActive(false);
            }
            SetSettingsVisible(false);
        }

        public void ShowIntroVideoOverlay(Texture targetTexture)
        {
            if (_introVideoPanel == null)
            {
                return;
            }
            HideAllPrimaryPanels();
            if (_introVideoRawImage != null)
            {
                _introVideoRawImage.texture = targetTexture;
            }
            _introVideoPanel.SetActive(true);
            SelectForKeyboard(_skipIntroVideoButton);
        }

        public void ShowMainMenu()
        {
            HideAllPrimaryPanels();
            _returnToReportOnHandbookClose = false;
            _mainMenuPanel.SetActive(true);
            SelectForKeyboard(_startShiftButton);
        }

        public void ShowDialectHandbook(IReadOnlyList<TribeProfile> tribes, PlayerProgressData progress)
        {
            if (_dialectHandbookPanel == null || _handbookListContainer == null)
            {
                return;
            }

            _returnToReportOnHandbookClose = IsShiftReportVisible;
            HideAllPrimaryPanels();
            _dialectHandbookPanel.SetActive(true);

            for (int i = _handbookListContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _handbookListContainer.GetChild(i);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }

            var sb = new System.Text.StringBuilder();
            if (tribes != null && tribes.Count > 0)
            {
                int count = tribes.Count;
                for (int i = 0; i < count; i++)
                {
                    TribeProfile t = tribes[i];
                    if (t == null)
                    {
                        continue;
                    }

                    bool hasHuman = HasAnyHumanVoice(t);
                    string voiceTag = hasHuman ? "Suara Asli" : "[CONTOH AWAL]";
                    int best = LocalProgressStore.GetBestScore(progress, t.tribeId);
                    int passes = LocalProgressStore.GetPassCount(progress, t.tribeId);
                    string recordLabel = passes > 0
                        ? $"Rekor: {best}% ({passes}x lulus)"
                        : "Belum Lulus";

                    string lineSummary = $"{t.tribeDisplayName} ({t.regionName}, {t.npcDisplayName}) | {voiceTag} | {recordLabel}";
                    sb.AppendLine(lineSummary);

                    float yTop = 1f - i / (float)count;
                    float yBot = 1f - (i + 0.90f) / (float)count;
                    GameObject row = CreatePanel($"HandbookRow_{t.tribeId}", _handbookListContainer, new Vector2(0f, yBot), new Vector2(1f, yTop), Vector2.zero, Vector2.zero, LoketTheme.ButtonSurfaceTeak);
                    AddBrassBorder(row, 1f);

                    CreateLabel("TribeInfo", row.transform, lineSummary, 18, TextAnchor.MiddleLeft, LoketTheme.TextWarmIvory, new Vector2(0.02f, 0.05f), new Vector2(0.74f, 0.95f));
                    TribeProfile capturedTribe = t;
                    CreateAccessibleButton($"BtnPreview_{t.tribeId}", row.transform, "Dengar Sapaan", new Vector2(0.76f, 0.12f), new Vector2(0.98f, 0.88f), false, () => TriggerHandbookGreetingPreview(capturedTribe));
                }
            }

            _dialectHandbookSummaryText = sb.ToString();
            SelectForKeyboard(_handbookCloseButton);
        }

        public void TriggerHandbookGreetingPreview(TribeProfile tribe)
        {
            if (tribe != null)
            {
                OnPreviewTribeGreetingRequested?.Invoke(tribe);
            }
        }

        public void TriggerOnboardingMicTestKeyboardToggle()
        {
            OnKeyboardToggleOnboardingMicTestRequested?.Invoke();
        }

        public bool IsAnyOnboardingButtonSelected()
        {
            if (!IsStoryOnboardingVisible || _storyOnboardingPanel == null)
            {
                return false;
            }
            EventSystem es = ResolveEventSystem();
            GameObject selected = (es != null && es.currentSelectedGameObject != null)
                ? es.currentSelectedGameObject
                : CurrentFocusedObject;
            return selected != null && selected.transform.IsChildOf(_storyOnboardingPanel.transform);
        }

        public void CloseDialectHandbook()
        {
            if (_dialectHandbookPanel != null)
            {
                _dialectHandbookPanel.SetActive(false);
            }
            OnCloseDialectHandbookRequested?.Invoke();

            if (_returnToReportOnHandbookClose && _reportOverlayPanel != null)
            {
                _returnToReportOnHandbookClose = false;
                HideAllPrimaryPanels();
                _reportOverlayPanel.SetActive(true);
                SelectForKeyboard(_reportPlayAgainButton);
                return;
            }

            ShowMainMenu();
        }

        private static bool HasAnyHumanVoice(TribeProfile tribe)
        {
            if (tribe == null || tribe.challengePhrases == null)
            {
                return false;
            }
            for (int i = 0; i < tribe.challengePhrases.Count; i++)
            {
                if (tribe.challengePhrases[i] != null && tribe.challengePhrases[i].isHumanRecorded)
                {
                    return true;
                }
            }
            return false;
        }

        public void ShowStoryOnboarding(StoryOnboardingController controller)
        {
            if (controller == null || _storyOnboardingPanel == null)
            {
                return;
            }

            HideAllPrimaryPanels();
            _storyOnboardingPanel.SetActive(true);

            _storyStepLabel.text = controller.CurrentStepLabel;
            _storyTitleText.text = controller.CurrentTitle;
            _storyBodyText.text = controller.CurrentBody;

            bool isMicStep = controller.CurrentStage == OnboardingStage.MicCheck;
            _storyMicCheckGroup.SetActive(isMicStep);
            if (isMicStep)
            {
                _storyBodyText.rectTransform.anchorMin = new Vector2(0.08f, 0.46f);
                _storyBodyText.rectTransform.anchorMax = new Vector2(0.92f, 0.67f);
                _storyMicResultBadgeText.text = $"Status: {controller.MicCheckStatusText}";
                _storyMicResultBadgeText.color = controller.IsMicCheckPassed
                    ? LoketTheme.AccentAgedBrass
                    : LoketTheme.TextWarmIvory;
                _storyNextButtonLabel.text = "Buka Loket 01 Sekarang";
                _storyNextButton.interactable = controller.IsMicCheckPassed;
                _storySkipButton.GetComponentInChildren<Text>().text = "Lewati Uji Mikrofon";
                SelectForKeyboard(controller.IsMicCheckPassed ? _storyNextButton : _storyMicTestButton);
            }
            else
            {
                _storyBodyText.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
                _storyBodyText.rectTransform.anchorMax = new Vector2(0.92f, 0.66f);
                _storyNextButtonLabel.text = "Lanjut [Spasi/Enter]";
                _storyNextButton.interactable = true;
                _storySkipButton.GetComponentInChildren<Text>().text = "Lewati Prolog";
                SelectForKeyboard(_storyNextButton);
            }
        }

        public void UpdateOnboardingMicMeter(float normalizedLevel, bool isRecordingNow)
        {
            if (_storyMicMeterFill != null)
            {
                float w = Mathf.Clamp(normalizedLevel, 0.04f, 1.0f);
                _storyMicMeterFill.anchorMax = new Vector2(w, 1f);
            }
            if (_storyMicTestButtonLabel != null)
            {
                _storyMicTestButtonLabel.text = isRecordingNow
                    ? "Sedang Mendengarkan... (Lepas untuk Cek)"
                    : "Tahan [V] atau Klik Tahan untuk Uji Suara";
            }
        }

        public void ShowGameplayHud()
        {
            HideAllPrimaryPanels();
            _hudPlayPanel.SetActive(true);
            _stampBanner.SetActive(false);
            SelectForKeyboard(_pushToTalkButton);
        }

        public void ToggleSettingsModal()
        {
            SetSettingsVisible(!IsSettingsVisible);
        }

        public void SetSettingsVisible(bool visible)
        {
            if (_settingsBackdropPanel == null)
            {
                return;
            }

            EventSystem es = ResolveEventSystem();
            if (visible && !_settingsBackdropPanel.activeSelf)
            {
                _preModalSelectedObject = (es != null && es.currentSelectedGameObject != null)
                    ? es.currentSelectedGameObject
                    : CurrentFocusedObject;
                _settingsBackdropPanel.SetActive(true);
                SelectForKeyboard(_closeSettingsButton);
            }
            else if (!visible && _settingsBackdropPanel.activeSelf)
            {
                _settingsBackdropPanel.SetActive(false);
                if (_preModalSelectedObject != null && _preModalSelectedObject.activeInHierarchy)
                {
                    CurrentFocusedObject = _preModalSelectedObject;
                    if (es != null)
                    {
                        es.SetSelectedGameObject(_preModalSelectedObject);
                    }
                }
            }
        }

        public void CycleSelectableFocus(bool backward)
        {
            EventSystem es = ResolveEventSystem();
            Transform activeScope = GetActiveNavigationScope();
            if (activeScope == null)
            {
                return;
            }

            Selectable[] all = activeScope.GetComponentsInChildren<Selectable>(false);
            var activeList = new List<Selectable>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].IsInteractable() && all[i].navigation.mode != Navigation.Mode.None)
                {
                    activeList.Add(all[i]);
                }
            }

            if (activeList.Count == 0)
            {
                return;
            }

            GameObject current = (es != null && es.currentSelectedGameObject != null)
                ? es.currentSelectedGameObject
                : CurrentFocusedObject;
            int idx = activeList.FindIndex(s => s.gameObject == current);
            int nextIdx;
            if (idx < 0)
            {
                nextIdx = 0;
            }
            else
            {
                nextIdx = backward
                    ? (idx - 1 + activeList.Count) % activeList.Count
                    : (idx + 1) % activeList.Count;
            }

            CurrentFocusedObject = activeList[nextIdx].gameObject;
            if (es != null)
            {
                es.SetSelectedGameObject(CurrentFocusedObject);
            }
        }

        private Transform GetActiveNavigationScope()
        {
            if (IsSettingsVisible)
            {
                return _settingsModalPanel.transform;
            }
            if (IsIntroVideoVisible)
            {
                return _introVideoPanel.transform;
            }
            if (IsDialectHandbookVisible)
            {
                return _dialectHandbookPanel.transform;
            }
            if (IsStoryOnboardingVisible)
            {
                return _storyOnboardingPanel.transform;
            }
            if (IsShiftReportVisible)
            {
                return _reportOverlayPanel.transform;
            }
            if (IsMainMenuVisible)
            {
                return _mainMenuPanel.transform;
            }
            return _hudPlayPanel != null ? _hudPlayPanel.transform : null;
        }

        public void UpdateMicrophoneSummary(string deviceName, bool hasMic, bool autoVad, bool reducedMotion)
        {
            string label = hasMic ? $"Mikrofon Aktif: {deviceName}" : "Mikrofon Tidak Terdeteksi (Hubungkan mikrofon PC)";
            if (_mainMenuMicStatusText != null)
            {
                _mainMenuMicStatusText.text = label;
            }
            if (_mainMenuRecheckMicButton != null)
            {
                _mainMenuRecheckMicButton.gameObject.SetActive(!hasMic);
            }
            if (_settingsMicDeviceText != null)
            {
                _settingsMicDeviceText.text = label;
            }
            if (_autoVadToggleLabel != null)
            {
                _autoVadToggleLabel.text = autoVad
                    ? "Mode Bicara: Deteksi Suara Otomatis (Aktif)"
                    : "Mode Bicara: Tahan Tombol V (Push-to-Talk)";
            }
            if (_reducedMotionToggleLabel != null)
            {
                _reducedMotionToggleLabel.text = reducedMotion
                    ? "Gerak Paralaks Kamera: Dikurangi (Reduced Motion)"
                    : "Gerak Paralaks Kamera: Aktif";
            }
        }

        public void UpdateMainMenuMicMeter(float normalizedLevel)
        {
            if (_mainMenuMicMeterFill != null)
            {
                float w = Mathf.Clamp(normalizedLevel, 0.04f, 1.0f);
                _mainMenuMicMeterFill.anchorMax = new Vector2(w, 1f);
            }
        }

        public void SetHudState(HudState state, string detailMessage = null)
        {
            CurrentState = state;
            if (_micErrorBanner != null)
            {
                _micErrorBanner.SetActive(state == HudState.MicError);
            }

            switch (state)
            {
                case HudState.LoadingModel:
                    _stateStatusText.text = detailMessage ?? "Memuat model suara Bahasa Indonesia...";
                    SetControlsInteractable(pushToTalk: false, replayExample: false);
                    break;
                case HudState.Ready:
                    _stateStatusText.text = detailMessage ?? "Siap menerima suara";
                    UpdatePushToTalkVisual(isRecording: false);
                    SetControlsInteractable(pushToTalk: true, replayExample: _currentBoundPhraseHasClip);
                    break;
                case HudState.Recording:
                    _stateStatusText.text = detailMessage ?? "Merekam suara... Lepas tombol saat selesai";
                    UpdatePushToTalkVisual(isRecording: true);
                    SetControlsInteractable(pushToTalk: true, replayExample: false);
                    break;
                case HudState.Evaluating:
                    _stateStatusText.text = detailMessage ?? "Menilai logat dan kata...";
                    UpdatePushToTalkVisual(isRecording: false);
                    SetControlsInteractable(pushToTalk: false, replayExample: false);
                    break;
                case HudState.MicError:
                    string err = string.IsNullOrWhiteSpace(detailMessage)
                        ? "Mikrofon tidak terdeteksi. Hubungkan mikrofon lalu periksa ulang."
                        : detailMessage;
                    _stateStatusText.text = "Galat Mikrofon";
                    UpdatePushToTalkVisual(isRecording: false);
                    if (_micErrorText != null)
                    {
                        _micErrorText.text = err;
                    }
                    SetControlsInteractable(pushToTalk: true, replayExample: _currentBoundPhraseHasClip);
                    break;
            }
        }

        private void UpdatePushToTalkVisual(bool isRecording)
        {
            if (_pushToTalkLabel != null)
            {
                _pushToTalkLabel.text = isRecording
                    ? "Sedang Merekam... (Lepas untuk Menilai)"
                    : "Tahan [V] atau Klik Tahan untuk Bicara";
                if (HasCustomGameplayHudSprites)
                {
                    _pushToTalkLabel.color = isRecording
                        ? LoketTheme.TextWarmIvory
                        : new Color(0.102f, 0.078f, 0.063f, 1f);
                }
            }

            if (HasCustomGameplayHudSprites && _pushToTalkButton != null)
            {
                Image pttImg = _pushToTalkButton.GetComponent<Image>();
                if (pttImg != null)
                {
                    pttImg.sprite = isRecording ? _pttRecordingSprite : _pttNormalSprite;
                }
            }
        }

        public void SetNpcSubtitle(string speakerName, string subtitle)
        {
            if (_npcSubtitleText == null)
            {
                return;
            }
            _npcSubtitleText.text = string.IsNullOrWhiteSpace(subtitle)
                ? string.Empty
                : $"{speakerName}: \"{subtitle}\"";
        }

        public void ResetShiftBadges()
        {
            for (int i = 0; i < _guestBadgeBgs.Length; i++)
            {
                if (_guestBadgeBgs[i] != null)
                {
                    _guestBadgeBgs[i].color = LoketTheme.ButtonSurfaceTeak;
                }
                if (_guestBadgeLabels[i] != null)
                {
                    _guestBadgeLabels[i].text = $"{i + 1}";
                    _guestBadgeLabels[i].color = LoketTheme.TextWarmIvory;
                }
            }
        }

        public void UpdateEndlessRecordSummary(PlayerProgressData progress)
        {
            if (_mainMenuEndlessRecordText != null)
            {
                _mainMenuEndlessRecordText.text = LocalProgressStore.FormatEndlessRecordSummary(progress);
            }
        }

        public void SetEndlessMode(bool isEndless, int currentStreak = 0)
        {
            _isEndlessHudMode = isEndless;
            if (isEndless)
            {
                UpdatePatienceAndSp(3, 0, currentStreak);
            }
        }

        public void SetGuestBadgeActive(int index)
        {
            if (index < 0)
            {
                return;
            }
            int slot = _isEndlessHudMode ? (index % _guestBadgeBgs.Length) : index;
            if (slot < 0 || slot >= _guestBadgeBgs.Length)
            {
                return;
            }
            if (_guestBadgeBgs[slot] != null)
            {
                _guestBadgeBgs[slot].color = LoketTheme.AccentAgedBrass;
            }
            if (_guestBadgeLabels[slot] != null)
            {
                _guestBadgeLabels[slot].text = $"#{index + 1} AKTIF";
                _guestBadgeLabels[slot].color = LoketTheme.PanelSolidTeak;
            }
        }

        public void SetGuestBadgeResult(int index, string tribeId, int score, bool passed)
        {
            if (index < 0)
            {
                return;
            }
            int slot = _isEndlessHudMode ? (index % _guestBadgeBgs.Length) : index;
            if (slot < 0 || slot >= _guestBadgeBgs.Length)
            {
                return;
            }
            string code = string.IsNullOrWhiteSpace(tribeId)
                ? $"#{index + 1}"
                : tribeId.Substring(0, Mathf.Min(5, tribeId.Length)).ToUpperInvariant();

            if (_guestBadgeBgs[slot] != null)
            {
                _guestBadgeBgs[slot].color = passed ? LoketTheme.StampPassGreen : LoketTheme.StampFailRed;
            }
            if (_guestBadgeLabels[slot] != null)
            {
                _guestBadgeLabels[slot].text = passed ? $"{code} {score}%" : $"{code} SP";
                _guestBadgeLabels[slot].color = LoketTheme.TextWarmIvory;
            }
        }

        public string GetGuestBadgeText(int index)
        {
            if (index < 0 || index >= _guestBadgeLabels.Length || _guestBadgeLabels[index] == null)
            {
                return string.Empty;
            }
            return _guestBadgeLabels[index].text;
        }

        public void BindChallenge(
            TribeProfile tribe,
            PhraseEntry phrase,
            int patience,
            int spCount,
            int guestIndex,
            int totalGuests)
        {
            if (tribe == null || phrase == null)
            {
                return;
            }

            SetGuestBadgeActive(guestIndex - 1);
            UpdatePatienceAndSp(patience, spCount);

            _challengeHeaderText.text = $"TIRUKAN LOGAT {tribe.tribeDisplayName.ToUpperInvariant()} ({tribe.regionName.ToUpperInvariant()})";
            _challengePhraseText.text = $"\"{phrase.targetPhrase}\"";

            _currentBoundPhraseHasClip = phrase.referenceVoiceClip != null;

            if (!_currentBoundPhraseHasClip)
            {
                _replayExampleButton.interactable = false;
                _exampleBadgeObj.SetActive(true);
                _exampleBadgeText.text = "[PLACEHOLDER]";
            }
            else if (!phrase.isHumanRecorded)
            {
                _replayExampleButton.interactable = CurrentState == HudState.Ready || CurrentState == HudState.MicError;
                _exampleBadgeObj.SetActive(true);
                _exampleBadgeText.text = "[CONTOH AWAL]";
            }
            else
            {
                _replayExampleButton.interactable = CurrentState == HudState.Ready || CurrentState == HudState.MicError;
                _exampleBadgeObj.SetActive(false);
                _exampleBadgeText.text = string.Empty;
            }
        }

        public void UpdatePatienceAndSp(int patience, int spCount, int endlessStreak = -1)
        {
            if (_topPatienceText != null)
            {
                _topPatienceText.text = $"Kesabaran: {patience}/3";
            }
            if (_topSpText != null)
            {
                _topSpText.text = (_isEndlessHudMode && endlessStreak >= 0)
                    ? $"SP: {spCount}/3 | Streak: x{endlessStreak}"
                    : $"SP: {spCount}/3";
            }
        }

        public void SetSelfReplayAvailable(bool available)
        {
            _selfReplayAvailable = available;
            RefreshSelfReplayButtonsInteractable();
        }

        private void RefreshSelfReplayButtonsInteractable()
        {
            bool stateAllowsReplay = CurrentState == HudState.Ready || CurrentState == HudState.MicError;
            if (_replaySelfButton != null)
            {
                _replaySelfButton.interactable = _selfReplayAvailable && stateAllowsReplay;
            }
            if (_compareVoicesButton != null)
            {
                _compareVoicesButton.interactable = _selfReplayAvailable && stateAllowsReplay && _currentBoundPhraseHasClip;
            }
        }

        public void SetReportHighlightAvailable(bool available, string caption = null)
        {
            if (_reportPlayHighlightButton == null)
            {
                return;
            }
            _reportPlayHighlightButton.gameObject.SetActive(available);
            if (_reportPlayHighlightLabel != null && !string.IsNullOrWhiteSpace(caption))
            {
                _reportPlayHighlightLabel.text = caption;
            }
        }

        public void ShowEvaluationStamp(AccentEvaluationResult result, string roastComment = null)
        {
            if (_stampBanner == null)
            {
                return;
            }

            _stampBanner.SetActive(true);
            if (result.Status == EvaluationStatus.TooQuietOrShort)
            {
                ApplyStampBannerVisual(isPass: false);
                _stampBannerText.text = $"SUARA TERLALU PELAN ({result.FeedbackMessageId})";
                return;
            }

            int wordPct = Mathf.RoundToInt(result.TextSimilarity * 100f);
            int prosodyPct = Mathf.RoundToInt(result.ProsodySimilarity * 100f);
            string roastLine = string.IsNullOrWhiteSpace(roastComment) ? string.Empty : $"\n{roastComment}";

            if (result.Passed)
            {
                ApplyStampBannerVisual(isPass: true);
                _stampBannerText.text = $"BERKAS DISAHKAN (Kemiripan {result.FinalScore}%)\nKata: {wordPct}% | Cengkok: {prosodyPct}%{roastLine}";
            }
            else
            {
                ApplyStampBannerVisual(isPass: false);
                _stampBannerText.text = $"ULANGI LAGI (Kemiripan {result.FinalScore}%: {result.FeedbackMessageId})\nKata: {wordPct}% | Cengkok: {prosodyPct}%{roastLine}";
            }
        }

        private void ApplyStampBannerVisual(bool isPass)
        {
            if (_stampBannerImage == null)
            {
                return;
            }
            Sprite targetSprite = isPass ? _stampPassSprite : _stampFailSprite;
            if (targetSprite != null)
            {
                _stampBannerImage.sprite = targetSprite;
                _stampBannerImage.color = Color.white;
            }
            else
            {
                _stampBannerImage.color = isPass ? LoketTheme.StampPassGreen : LoketTheme.StampFailRed;
            }
        }

        public void HideEvaluationStamp()
        {
            if (_stampBanner != null)
            {
                _stampBanner.SetActive(false);
            }
        }

        public void ShowGameOver(ShiftReport report)
        {
            ShowShiftReport(report, null);
        }

        public void ShowEndlessReport(
            ShiftReport report,
            int passedGuests,
            int bestStreak,
            bool isNewEndlessRecord)
        {
            ShowShiftReport(report, null);
            _isShowingEndlessReport = true;

            Text playAgainLabel = _reportPlayAgainButton != null ? _reportPlayAgainButton.GetComponentInChildren<Text>() : null;
            if (playAgainLabel != null)
            {
                playAgainLabel.text = "Main Lembur Lagi";
            }

            string recordTag = isNewEndlessRecord ? " [REKOR LEMBUR BARU!]" : string.Empty;
            if (_reportRankText != null)
            {
                _reportRankText.text = $"Tamu Lulus: {passedGuests}  |  Streak Tertinggi: x{bestStreak}{recordTag}";
            }
        }

        public void ShowShiftReport(ShiftReport report, IReadOnlyList<string> newRecordTribeIds = null)
        {
            _isShowingEndlessReport = false;
            Text playAgainLabel = _reportPlayAgainButton != null ? _reportPlayAgainButton.GetComponentInChildren<Text>() : null;
            if (playAgainLabel != null)
            {
                playAgainLabel.text = "Main Shift Baru (Acak Lagi)";
            }
            HideAllPrimaryPanels();
            if (_reportPlayHighlightButton != null)
            {
                _reportPlayHighlightButton.gameObject.SetActive(false);
            }

            if (_reportPanelImage != null)
            {
                Sprite panelSprite = report.IsFired ? _reportPanelFiredSprite : _reportPanelPassSprite;
                if (panelSprite != null)
                {
                    _reportPanelImage.sprite = panelSprite;
                    _reportPanelImage.color = Color.white;
                }
                else
                {
                    _reportPanelImage.color = LoketTheme.PanelSolidTeak;
                }
            }

            if (_pakBalaiPortraitImage != null)
            {
                Sprite portraitSprite = report.IsFired ? _pakBalaiFiredSprite : _pakBalaiPassSprite;
                _pakBalaiPortraitImage.sprite = portraitSprite;
                _pakBalaiPortraitImage.color = portraitSprite != null ? Color.white : Color.clear;
            }

            if (_reportDecisionStampImage != null)
            {
                Sprite stampSprite = report.IsFired ? _reportStampDipecatSprite : _reportStampLulusSprite;
                _reportDecisionStampImage.sprite = stampSprite;
                _reportDecisionStampImage.color = stampSprite != null ? Color.white : Color.clear;
            }

            _reportOverlayPanel.SetActive(true);
            _reportTitleText.text = string.IsNullOrWhiteSpace(report.SkHeadline)
                ? "RAPOR EVALUASI PEGAWAI LOKET"
                : report.SkHeadline;
            _reportRankText.text = report.IsFired ? "Masa Percobaan Gagal Diselesaikan" : report.RankTitle;

            var sb = new System.Text.StringBuilder();
            if (!string.IsNullOrWhiteSpace(report.EpilogueNarrative))
            {
                sb.AppendLine(report.EpilogueNarrative);
                sb.AppendLine();
            }
            sb.AppendLine($"Rata-rata Kemiripan: {report.AverageScore:F1}%  |  SP: {report.SpCount}/3");
            sb.AppendLine($"Paling Fasih: {report.BestTribeName}  |  Paling Kaku: {report.StiffestTribeName}");
            sb.AppendLine();

            if (report.GuestEntries != null && report.GuestEntries.Count > 0)
            {
                for (int i = 0; i < report.GuestEntries.Count; i++)
                {
                    GuestShiftEntry entry = report.GuestEntries[i];
                    string statusText = entry.Passed ? $"Lulus ({entry.Score}%)" : "Gagal (SP)";
                    bool isNewRecord = newRecordTribeIds != null && ContainsIgnoreCase(newRecordTribeIds, entry.TribeId);
                    string badge = isNewRecord ? " [REKOR BARU!]" : string.Empty;
                    sb.AppendLine($"{i + 1}. {entry.TribeDisplayName}: {statusText}{badge}");
                }
            }

            _reportDetailsText.text = sb.ToString();
            SelectForKeyboard(_reportPlayAgainButton);
        }

        private static bool ContainsIgnoreCase(IReadOnlyList<string> items, string target)
        {
            if (items == null || string.IsNullOrWhiteSpace(target))
            {
                return false;
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void UpdateWaveformBars(float[] levels24)
        {
            if (levels24 == null)
            {
                return;
            }

            Color barColor = CurrentState == HudState.Recording
                ? LoketTheme.TextWarmIvory
                : LoketTheme.AccentAgedBrass;

            int count = Mathf.Min(_waveformBars.Length, levels24.Length);
            for (int i = 0; i < count; i++)
            {
                if (_waveformBars[i] == null)
                {
                    continue;
                }
                float h = Mathf.Clamp(levels24[i], 0.08f, 1.0f);
                _waveformBars[i].anchorMin = new Vector2(_waveformBars[i].anchorMin.x, 0.5f - h * 0.45f);
                _waveformBars[i].anchorMax = new Vector2(_waveformBars[i].anchorMax.x, 0.5f + h * 0.45f);
                _waveformBarImages[i].color = barColor;
            }
        }

        private void SetControlsInteractable(bool pushToTalk, bool replayExample)
        {
            if (_pushToTalkButton != null)
            {
                _pushToTalkButton.interactable = pushToTalk;
            }
            if (_replayExampleButton != null)
            {
                _replayExampleButton.interactable = replayExample;
            }
            RefreshSelfReplayButtonsInteractable();
        }

        private void SelectForKeyboard(Selectable control)
        {
            if (control == null)
            {
                return;
            }
            CurrentFocusedObject = control.gameObject;
            EventSystem es = ResolveEventSystem();
            if (es != null)
            {
                es.SetSelectedGameObject(control.gameObject);
            }
        }

        private static EventSystem ResolveEventSystem()
        {
            return EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>();
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color bgColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = bgColor.a > 0.01f;
            return go;
        }

        private static void AddBrassBorder(GameObject panel, float px)
        {
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(LoketTheme.AccentAgedBrass.r, LoketTheme.AccentAgedBrass.g, LoketTheme.AccentAgedBrass.b, 0.65f);
            outline.effectDistance = new Vector2(px, -px);
        }

        private static Text CreateLabel(
            string name,
            Transform parent,
            string content,
            int fontSize,
            TextAnchor align,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var txt = go.GetComponent<Text>();
            txt.font = LoketTheme.GetUiFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateAccessibleButton(
            string name,
            Transform parent,
            string labelText,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool primaryBrassStyle,
            Action onClick)
        {
            Color bg = primaryBrassStyle ? LoketTheme.AccentAgedBrass : LoketTheme.ButtonSurfaceTeak;
            Color fg = primaryBrassStyle ? LoketTheme.PanelSolidTeak : LoketTheme.TextWarmIvory;

            GameObject go = CreatePanel(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero, bg);
            if (!primaryBrassStyle)
            {
                AddBrassBorder(go, 1.5f);
            }

            var btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.90f, 0.84f, 1f);
            cb.pressedColor = new Color(0.78f, 0.74f, 0.66f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            go.AddComponent<KeyboardFocusRing>();

            Text lbl = CreateLabel("Text", go.transform, labelText, 20, TextAnchor.MiddleCenter, fg, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            lbl.fontStyle = FontStyle.Bold;

            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }

            return btn;
        }
    }
}
