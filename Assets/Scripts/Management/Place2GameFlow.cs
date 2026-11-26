using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Place2GameFlow : MonoBehaviour
{
    public const string CrystalName = "Kael's Dawnshard";
    public const string CrystalOrigin =
        "Origin: This radiant shard holds the dormant holy magic of Kael, the 1st Human Hero. " +
        "Its sacred light still hums softly inside, yet no one in this age knows a way to awaken or use the holy magic within it.";

    [Header("References")]
    [SerializeField] private VaelDialogueRunner dialogueRunner;
    [SerializeField] private GameObject portalToNextArea;
    [SerializeField] private Sprite questCrystalSprite;
    [SerializeField] private Sprite chiefPortraitSprite;
    [SerializeField] private Sprite[] chiefFallbackRunFrames;

    private bool sawBoars = false;
    private bool enteredVillageDepth = false;
    private int initialBoarCount = 3;
    private int lastReportedBoarsKilled = -1;
    private Vector3 playerStartPos;
    private bool victorySequenceStarted = false;
    private GameObject zeldaBannerGo;
    private bool bannerOpen = false;
    private float bannerOpenTime;

    private void Start()
    {
        RunningVillagerNPC.ResetCasualtyCount();

        if (portalToNextArea != null)
        {
            var pCol = portalToNextArea.GetComponent<Collider2D>();
            if (pCol != null) pCol.enabled = false;
            portalToNextArea.SetActive(false);
        }

        if (dialogueRunner == null)
            dialogueRunner = FindAnyObjectByType<VaelDialogueRunner>(FindObjectsInactive.Include);

        int boarCount = Mathf.Max(CorruptedBoarAI.ActiveBoars.Count, FindObjectsByType<CorruptedBoarAI>().Length);
        sawBoars = boarCount > 0;
        initialBoarCount = Mathf.Max(1, boarCount);
        if (PlayerController.Instance != null)
            playerStartPos = PlayerController.Instance.transform.position;

        MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", "Go deeper into Briar-Rest village");

        if (dialogueRunner != null)
        {
            dialogueRunner.PlayDialogue("Vael", new[]
            {
                "What are those things?! Those boars... they look completely corrupted!",
                "No—these aren't the same beasts that slaughtered my tribe... There's something darker twisting them.",
                "I can't hesitate! They're tearing through the villagers—I have to save them!"
            });
        }
    }

    private void Update()
    {
        if (bannerOpen)
        {
            if (Time.unscaledTime - bannerOpenTime >= 0.35f)
            {
                var kb = Keyboard.current;
                var mouse = Mouse.current;
                bool dismiss = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
                               (mouse != null && mouse.leftButton.wasPressedThisFrame);
                if (dismiss)
                {
                    CloseZeldaNotification();
                }
            }
            return;
        }

        // Auto-update mission once player goes deeper into the village -> Kill the 3 Corrupted Boars
        if (!victorySequenceStarted && sawBoars && !VaelDialogueRunner.IsDialogueOpen)
        {
            int alive = CorruptedBoarAI.ActiveBoars.Count;
            int killed = Mathf.Clamp(initialBoarCount - alive, 0, initialBoarCount);

            if (!enteredVillageDepth)
            {
                bool movedDeeper = PlayerController.Instance != null &&
                                   Vector2.Distance(PlayerController.Instance.transform.position, playerStartPos) >= 3.2f;
                bool nearBoar = IsPlayerNearAnyBoar(11.5f);
                if (movedDeeper || nearBoar || killed > 0)
                {
                    enteredVillageDepth = true;
                    lastReportedBoarsKilled = killed;
                    MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", $"Kill the {initialBoarCount} Corrupted Boars ({killed}/{initialBoarCount})");
                }
            }
            else if (killed != lastReportedBoarsKilled)
            {
                lastReportedBoarsKilled = killed;
                if (alive > 0)
                    MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", $"Kill the {initialBoarCount} Corrupted Boars ({killed}/{initialBoarCount})");
                else
                    MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", "Speak with the Village Chief");
            }
        }

        if (!victorySequenceStarted && sawBoars && CorruptedBoarAI.ActiveBoars.Count == 0 && !VaelDialogueRunner.IsDialogueOpen)
        {
            victorySequenceStarted = true;
            MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", "Speak with the Village Chief");
            StartCoroutine(VictoryAndChiefRewardRoutine());
        }
    }

    private static bool IsPlayerNearAnyBoar(float radius)
    {
        if (PlayerController.Instance == null) return false;
        Vector3 p = PlayerController.Instance.transform.position;
        for (int i = 0; i < CorruptedBoarAI.ActiveBoars.Count; i++)
        {
            var b = CorruptedBoarAI.ActiveBoars[i];
            if (b != null && Vector2.Distance(p, b.transform.position) <= radius) return true;
        }
        return false;
    }

    private IEnumerator VictoryAndChiefRewardRoutine()
    {
        yield return new WaitForSecondsRealtime(0.45f);

        // 1. Vael reflects on the boars' dark durability
        bool done1 = false;
        if (dialogueRunner != null)
        {
            dialogueRunner.PlayDialogue("Vael", new[]
            {
                "Those boars were infused with pure darkness... That's why their hides were so much more durable than normal beasts.",
                "If this corruption keeps spreading, no village out here will survive."
            }, () => done1 = true);
            while (!done1) yield return null;
        }

        // 2. Find an alive villager (or spawn one if all perished) to approach Vael as the Village Chief
        RunningVillagerNPC chief = FindAliveVillager();
        if (chief == null)
        {
            chief = SpawnFallbackChief();
        }

        if (chief != null && PlayerController.Instance != null)
        {
            // Pause random panic movement by disabling its wander script while walking smoothly to Vael
            chief.enabled = false;
            var sr = chief.GetComponent<SpriteRenderer>();
            var bRoot = chief.transform.Find("ChatBubble");
            if (bRoot != null)
            {
                bRoot.gameObject.SetActive(true);
                var tmp = bRoot.GetComponentInChildren<TextMeshPro>(true);
                if (tmp != null) tmp.text = "WAIT!!";
            }

            Vector3 targetPos = PlayerController.Instance.transform.position + new Vector3(1.35f, 0f, 0f);
            float timeout = 4f;
            while (timeout > 0f && Vector2.Distance(chief.transform.position, targetPos) > 0.25f)
            {
                timeout -= Time.deltaTime;
                Vector3 next = Vector3.MoveTowards(chief.transform.position, targetPos, 2.8f * Time.deltaTime);
                if (sr != null) sr.flipX = (next.x < chief.transform.position.x);
                chief.transform.position = next;
                yield return null;
            }
        }

        // 3. Hidden condition: Chief only gives the crystal if ALL villagers survived (0 casualties)
        bool zeroCasualties = RunningVillagerNPC.CasualtyCount == 0 && !AnyVillagerDead();

        bool done2 = false;
        if (dialogueRunner != null)
        {
            Sprite chiefArt = chiefPortraitSprite;
            if (chiefArt == null && chief != null)
                chiefArt = chief.GetComponent<SpriteRenderer>()?.sprite;

            string[] chiefLines = zeroCasualties
                ? new[]
                {
                    "Wait—please! Thank you for saving every single one of us!",
                    "I am the chief of this village. Not a single soul was lost thanks to your bravery.",
                    "Please, take this sacred crystal as our deepest gratitude. My family has guarded it for generations—perhaps you can uncover its purpose."
                }
                : new[]
                {
                    "Wait—thank you, traveler... You stopped those corrupted beasts before they wiped us all out.",
                    "I am the chief of this village. Sadly, we lost some of our people in the chaos, though the survivors will make it out.",
                    "The road ahead is clear now. Please, keep moving forward and stop whatever is sending these monsters."
                };

            dialogueRunner.PlayDialogue("Village Chief", chiefLines, () => done2 = true, chiefArt);
            while (!done2) yield return null;
        }

        // Unlock the exit portal to the next area regardless of casualties (all boars are dead)
        if (portalToNextArea != null)
        {
            portalToNextArea.SetActive(true);
            var pCol = portalToNextArea.GetComponent<Collider2D>();
            if (pCol != null) pCol.enabled = true;
        }

        // 4. Only award Kael's Dawnshard if zero villagers were killed!
        if (zeroCasualties)
        {
            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.AddQuestItem(CrystalName, questCrystalSprite, CrystalOrigin);
            }
            ShowZeldaNotification();
            while (bannerOpen) yield return null;
        }

        // 5. Show ACT I COMPLETE cinematic banner after the Village Chief's gratitude
        SaveSystem.SetStoryFlag("act1_completed", true);
        MainQuestBannerUI.Show("ACT I", "Ashes of Vaelwood", "Act I Complete — Proceed through the eastern portal", 3.4f, true);
        MissionTrackerHUD.SetMission("ACT I COMPLETE", "Enter the eastern portal toward the forest");
    }

    private static bool AnyVillagerDead()
    {
        foreach (var v in FindObjectsByType<RunningVillagerNPC>())
        {
            if (v != null && v.IsDead) return true;
        }
        return false;
    }

    private RunningVillagerNPC FindAliveVillager()
    {
        RunningVillagerNPC best = null;
        float bestDist = float.MaxValue;
        Vector3 pPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
        foreach (var v in FindObjectsByType<RunningVillagerNPC>())
        {
            if (v == null || v.IsDead) continue;
            float d = Vector2.Distance(v.transform.position, pPos);
            if (d < bestDist) { bestDist = d; best = v; }
        }
        return best;
    }

    private RunningVillagerNPC SpawnFallbackChief()
    {
        Vector3 pPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
        var go = new GameObject("VillageChief_Survivor");
        go.transform.position = pPos + new Vector3(4.5f, 0.4f, 0f);
        go.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = chiefPortraitSprite != null ? chiefPortraitSprite : (chiefFallbackRunFrames != null && chiefFallbackRunFrames.Length > 0 ? chiefFallbackRunFrames[0] : null);
        sr.sortingOrder = 5;
        return go.AddComponent<RunningVillagerNPC>();
    }

    private void ShowZeldaNotification()
    {
        if (PlayerController.Instance != null)
            PlayerController.Instance.DisableMovement();

        if (zeldaBannerGo == null)
        {
            var canvasGo = new GameObject("ZeldaQuestItemCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var cardGo = new GameObject("ZeldaRewardCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardGo.transform.SetParent(canvasGo.transform, false);
            var crt = cardGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = new Vector2(0f, 30f);
            crt.sizeDelta = new Vector2(560f, 240f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.color = new Color32(20, 18, 34, 244);
            var outline = cardGo.AddComponent<Outline>();
            outline.effectColor = new Color32(250, 206, 72, 255);
            outline.effectDistance = new Vector2(3f, -3f);

            // Radiant golden glow behind the crystal
            var glowGo = new GameObject("CrystalGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glowGo.transform.SetParent(cardGo.transform, false);
            var grt = glowGo.GetComponent<RectTransform>();
            grt.anchoredPosition = new Vector2(0f, 38f);
            grt.sizeDelta = new Vector2(116f, 116f);
            glowGo.GetComponent<Image>().color = new Color(0.38f, 0.85f, 1.0f, 0.28f);

            var iconGo = new GameObject("CrystalIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(cardGo.transform, false);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchoredPosition = new Vector2(0f, 38f);
            irt.sizeDelta = new Vector2(84f, 84f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = questCrystalSprite;
            iconImg.preserveAspect = true;

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(cardGo.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0f, -36f);
            trt.sizeDelta = new Vector2(520f, 38f);
            var tTmp = titleGo.GetComponent<TextMeshProUGUI>();
            tTmp.text = $"You received {CrystalName}!";
            tTmp.fontSize = 24f;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = new Color32(255, 224, 102, 255);

            var subGo = new GameObject("Sub", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(cardGo.transform, false);
            var srt = subGo.GetComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(0f, -72f);
            srt.sizeDelta = new Vector2(500f, 32f);
            var sTmp = subGo.GetComponent<TextMeshProUGUI>();
            sTmp.text = "Stored in Backpack [I]  ->  Quest Items Tab";
            sTmp.fontSize = 15f;
            sTmp.alignment = TextAlignmentOptions.Center;
            sTmp.color = new Color32(190, 232, 255, 255);

            var hintGo = new GameObject("Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintGo.transform.SetParent(cardGo.transform, false);
            var hrt = hintGo.GetComponent<RectTransform>();
            hrt.anchoredPosition = new Vector2(0f, -100f);
            hrt.sizeDelta = new Vector2(360f, 22f);
            var hTmp = hintGo.GetComponent<TextMeshProUGUI>();
            hTmp.text = "[Space / E / Click to Continue]";
            hTmp.fontSize = 12f;
            hTmp.alignment = TextAlignmentOptions.Center;
            hTmp.color = new Color32(205, 198, 185, 220);

            zeldaBannerGo = canvasGo;
        }

        zeldaBannerGo.SetActive(true);
        bannerOpen = true;
        bannerOpenTime = Time.unscaledTime;
    }

    private void CloseZeldaNotification()
    {
        bannerOpen = false;
        if (zeldaBannerGo != null) zeldaBannerGo.SetActive(false);
        if (PlayerController.Instance != null)
            PlayerController.Instance.EnableMovement();
    }
}
