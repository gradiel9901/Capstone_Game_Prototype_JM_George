using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Master 3-Stage controller for ACT II — Mission 1: Cold Welcome inside "the holy knights" scene.
/// Stage 1: The Rejected Offer (Talk [E] to Commander Garrick after intro -> Cinder-Barricade blocks bridge)
/// Stage 2: Exploration, Caged Wolf moral choice, Zone C West Watchtower Ambush, Obsidian Totem & Private Tomas rescue
/// Stage 3: The Bridge Standoff (Fight 3 Frenzied Beasts alongside AI Ally Commander Garrick -> Reward & Mission 2 unlock)
/// </summary>
public class ColdWelcomeMissionManager : MonoBehaviour
{
    public static ColdWelcomeMissionManager Instance { get; private set; }

    public enum Stage
    {
        WaitingForIntro = 0,
        ReadyToTalkGarrick = 1,
        ClearTotemAndRescue = 2,
        BridgeUnlocked = 3,
        BridgeStandoffActive = 4,
        MissionComplete = 5
    }

    [Header("Squad & NPCs")]
    [SerializeField] private HolyKnightNPC commanderGarrick;
    [SerializeField] private HolyKnightNPC inquisitorLyra;
    [SerializeField] private HolyKnightNPC sisterElara;
    [SerializeField] private HolyKnightNPC scoutVane;
    [SerializeField] private Transform privateTomas;

    [Header("Zone B & C Gameplay Objects")]
    [SerializeField] private GameObject cinderBarricadeObj;
    [SerializeField] private Transform bridgeTriggerPoint;
    [SerializeField] private Transform[] beastSpawnPoints;
    [SerializeField] private GameObject frenziedBeastPrefab;
    [SerializeField] private Sprite rewardBucklerIcon;

    [Header("World Prompts")]
    [SerializeField] private TextMeshPro garrickPrompt;
    [SerializeField] private TextMeshPro tomasPrompt;

    private Stage currentStage = Stage.WaitingForIntro;
    private bool tomasRescued = false;
    private readonly List<EnemyHealth> activeBridgeBeasts = new List<EnemyHealth>();
    private int lastBeastKills = -1;

    private void Awake()
    {
        Instance = this;
        if (garrickPrompt != null) garrickPrompt.gameObject.SetActive(false);
        if (tomasPrompt != null) tomasPrompt.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        ObsidianTotemTarget.OnTotemShattered += HandleTotemShattered;
    }

    private void OnDisable()
    {
        ObsidianTotemTarget.OnTotemShattered -= HandleTotemShattered;
    }

    /// <summary>
    /// Builds a clean walkable waypoint path from the plateau down CarvedCliffStairs_SouthEast
    /// and up the Zone B ravine toward the Stone Pilgrim Bridge so NPCs never walk through cliffs or trees.
    /// </summary>
    private Vector3[] BuildStairRouteToBridge(Vector3 finalDestination)
    {
        var seStair = GameObject.Find("CarvedCliffStairs_SouthEast");
        if (seStair == null) return new[] { finalDestination };

        Vector3 sPos = seStair.transform.position;
        Vector3 topOfStairs = new Vector3(sPos.x, sPos.y + 1.15f, 0f);
        Vector3 bottomOfStairs = new Vector3(sPos.x, sPos.y - 1.35f, 0f);
        Vector3 eastFloorTurn = new Vector3(sPos.x + 2.8f, sPos.y - 1.25f, 0f);
        Vector3 northRavineEntry = new Vector3(sPos.x + 2.4f, sPos.y + 5.2f, 0f);
        Vector3 bridgeApproach = bridgeTriggerPoint != null
            ? new Vector3(bridgeTriggerPoint.position.x, bridgeTriggerPoint.position.y - 3.2f, 0f)
            : northRavineEntry;

        return new[]
        {
            topOfStairs,
            bottomOfStairs,
            eastFloorTurn,
            northRavineEntry,
            bridgeApproach,
            finalDestination
        };
    }

    /// <summary>
    /// Called by HolyKnightsEncounterFlow right after the intro cutscene & ACT II banner start.
    /// </summary>
    public void BeginMissionOneAfterIntro()
    {
        if (currentStage != Stage.WaitingForIntro) return;
        currentStage = Stage.ReadyToTalkGarrick;

        // Lyra & Vane march down the carved cliff stairs and up the ravine trail so the player sees the exact path!
        if (inquisitorLyra != null && bridgeTriggerPoint != null)
        {
            var path = BuildStairRouteToBridge(bridgeTriggerPoint.position + new Vector3(-0.3f, 2.8f, 0f));
            inquisitorLyra.MoveAlongPath(path, 3.1f, false, () =>
            {
                if (inquisitorLyra != null) inquisitorLyra.gameObject.SetActive(false);
            });
        }
        if (scoutVane != null && bridgeTriggerPoint != null)
        {
            var path = BuildStairRouteToBridge(bridgeTriggerPoint.position + new Vector3(0.6f, 3.2f, 0f));
            scoutVane.MoveAlongPath(path, 3.4f, false, () =>
            {
                if (scoutVane != null) scoutVane.gameObject.SetActive(false);
            });
        }

        if (cinderBarricadeObj != null) cinderBarricadeObj.SetActive(true);

        MissionTrackerHUD.SetMission("MISSION 1: COLD WELCOME", "Speak with Commander Garrick at the clearing [E]");
    }

    private void Update()
    {
        if (VaelDialogueRunner.IsDialogueOpen || PlayerController.Instance == null)
        {
            if (garrickPrompt != null) garrickPrompt.gameObject.SetActive(false);
            if (tomasPrompt != null) tomasPrompt.gameObject.SetActive(false);
            return;
        }

        Vector3 pPos = PlayerController.Instance.transform.position;
        var kb = Keyboard.current;

        // STAGE 1: Talk [E] to Commander Garrick
        if (currentStage == Stage.ReadyToTalkGarrick && commanderGarrick != null)
        {
            bool nearGarrick = Vector2.Distance(pPos, commanderGarrick.transform.position) <= 2.4f;
            if (garrickPrompt != null) garrickPrompt.gameObject.SetActive(nearGarrick);
            if (nearGarrick && kb != null && kb.eKey.wasPressedThisFrame)
            {
                if (garrickPrompt != null) garrickPrompt.gameObject.SetActive(false);
                PlayStage1RejectedOfferDialogue();
            }
        }

        // STAGE 2 OPTIONAL: Untie Private Tomas in West Watchtower Ruin
        if (!tomasRescued && currentStage >= Stage.ClearTotemAndRescue && privateTomas != null)
        {
            bool nearTomas = Vector2.Distance(pPos, privateTomas.position) <= 2.3f;
            if (tomasPrompt != null) tomasPrompt.gameObject.SetActive(nearTomas);
            if (nearTomas && kb != null && kb.eKey.wasPressedThisFrame)
            {
                tomasRescued = true;
                if (tomasPrompt != null) tomasPrompt.gameObject.SetActive(false);
                PlayTomasRescueDialogue();
            }
        }

        // STAGE 3 TRIGGER: Stepping onto the cleared Stone Pilgrim Bridge
        if (currentStage == Stage.BridgeUnlocked && bridgeTriggerPoint != null)
        {
            if (Vector2.Distance(pPos, bridgeTriggerPoint.position) <= 2.6f)
            {
                StartBridgeStandoff();
            }
        }

        // STAGE 3 PROGRESS: Track the 3 Frenzied Beasts
        if (currentStage == Stage.BridgeStandoffActive)
        {
            int alive = 0;
            for (int i = 0; i < activeBridgeBeasts.Count; i++)
            {
                if (activeBridgeBeasts[i] != null && activeBridgeBeasts[i].currentHealth > 0) alive++;
            }
            int killed = Mathf.Clamp(activeBridgeBeasts.Count - alive, 0, activeBridgeBeasts.Count);
            if (killed != lastBeastKills)
            {
                lastBeastKills = killed;
                MissionTrackerHUD.SetMission("MISSION 1: COLD WELCOME", $"Hold the Stone Bridge with Commander Garrick ({killed}/{activeBridgeBeasts.Count})");
            }
            if (alive == 0)
            {
                CompleteMissionOne();
            }
        }
    }

    private void PlayStage1RejectedOfferDialogue()
    {
        var runner = VaelDialogueRunner.Instance ?? FindAnyObjectByType<VaelDialogueRunner>();
        if (runner == null) return;

        Color garrickCol = new Color32(246, 184, 92, 255);
        Color elaraCol = new Color32(168, 240, 198, 255);
        Color vaelCol = new Color32(250, 212, 92, 255);

        runner.PlaySequence(new[]
        {
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Commander Garrick",
                speakerColor = garrickCol,
                portrait = commanderGarrick != null ? commanderGarrick.PortraitSprite : null,
                line = "Damn it! Those hooded rats collapsed the old pilgrim bridge behind Lyra's squad! If the cultists ambush them in that fog, they're trapped."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Vael",
                speakerColor = vaelCol,
                portrait = null,
                line = "Let me help. I know how to cut through Vaelwood briars without triggering the spores."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Commander Garrick",
                speakerColor = garrickCol,
                portrait = commanderGarrick != null ? commanderGarrick.PortraitSprite : null,
                line = "I told you, boy—this is Kingdom business. Stay out of our way and head back to Briar-Rest before you get yourself killed."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Sister Elara",
                speakerColor = elaraCol,
                portrait = sisterElara != null ? sisterElara.PortraitSprite : null,
                line = "Don't listen to his pride... Look at the bridge—those black thorns won't yield to normal steel. There's an old Cult totem channeling dark mana into the roots from the west watchtower. If you shatter it, the bridge might clear..."
            }
        }, () =>
        {
            currentStage = Stage.ClearTotemAndRescue;
            UpdateStage2MissionText();
        });
    }

    private void UpdateStage2MissionText()
    {
        if (currentStage != Stage.ClearTotemAndRescue) return;
        string opt = tomasRescued ? "Optional: Private Tomas rescued!" : "Optional: Find missing Vanguard Scout";
        MissionTrackerHUD.SetMission("MISSION 1: COLD WELCOME", $"Destroy the Cult Mana-Totem in the West Watchtower (0/1)\n{opt}");
    }

    private void PlayTomasRescueDialogue()
    {
        var runner = VaelDialogueRunner.Instance ?? FindAnyObjectByType<VaelDialogueRunner>();
        SaveSystem.SetStoryFlag("act2_tomas_rescued", true);

        Color tomasCol = new Color32(158, 224, 255, 255);
        Color vaelCol = new Color32(250, 212, 92, 255);
        Sprite tomasPort = privateTomas != null ? privateTomas.GetComponent<SpriteRenderer>()?.sprite : null;

        if (runner != null)
        {
            runner.PlaySequence(new[]
            {
                new VaelDialogueRunner.DialogueEntry
                {
                    speakerName = "Private Tomas",
                    speakerColor = tomasCol,
                    portrait = tomasPort,
                    line = "Y-you're not with the cult... Thank the Light! Those zealots jumped me while I was scouting the flank. They're setting up an ambush for Inquisitor Lyra just past the bridge!"
                },
                new VaelDialogueRunner.DialogueEntry
                {
                    speakerName = "Vael",
                    speakerColor = vaelCol,
                    portrait = null,
                    line = "Get back to Commander Garrick at the clearing. Tell him the bridge is clear—and tell him to bring reinforcements."
                }
            }, () =>
            {
                StartCoroutine(TomasRunToSafetyRoutine());
                UpdateStage2MissionText();
            });
        }
    }

    private IEnumerator TomasRunToSafetyRoutine()
    {
        if (privateTomas == null || commanderGarrick == null) yield break;
        Vector3 safeSpot = commanderGarrick.transform.position + new Vector3(-1.2f, -0.6f, 0f);
        float t = 0f;
        while (t < 4f && Vector2.Distance(privateTomas.position, safeSpot) > 0.35f)
        {
            t += Time.deltaTime;
            privateTomas.position = Vector3.MoveTowards(privateTomas.position, safeSpot, 4.2f * Time.deltaTime);
            yield return null;
        }
    }

    private void HandleTotemShattered()
    {
        if (currentStage >= Stage.BridgeUnlocked) return;
        currentStage = Stage.BridgeUnlocked;

        if (cinderBarricadeObj != null)
        {
            MagicCastVfx.SpawnImpactRing(cinderBarricadeObj.transform.position, 2.6f, new Color(0.75f, 0.30f, 1f, 1f), 0.38f);
            cinderBarricadeObj.SetActive(false);
        }

        // Garrick & Elara march down the carved stairs and up the ravine to reinforce the Stone Bridge
        if (commanderGarrick != null && bridgeTriggerPoint != null)
        {
            var gPath = BuildStairRouteToBridge(bridgeTriggerPoint.position + new Vector3(-0.9f, -1.8f, 0f));
            commanderGarrick.MoveAlongPath(gPath, 3.4f, false);
        }
        if (sisterElara != null && bridgeTriggerPoint != null)
        {
            var ePath = BuildStairRouteToBridge(bridgeTriggerPoint.position + new Vector3(1.1f, -2.2f, 0f));
            sisterElara.MoveAlongPath(ePath, 3.0f, true);
        }

        MissionTrackerHUD.SetMission("MISSION 1: COLD WELCOME", "The Cinder-Barricade withered! Cross the Stone Bridge to hold the line");
    }

    private void StartBridgeStandoff()
    {
        currentStage = Stage.BridgeStandoffActive;
        activeBridgeBeasts.Clear();
        lastBeastKills = -1;

        if (frenziedBeastPrefab != null && beastSpawnPoints != null)
        {
            for (int i = 0; i < beastSpawnPoints.Length; i++)
            {
                if (beastSpawnPoints[i] == null) continue;
                var beastGo = Instantiate(frenziedBeastPrefab, beastSpawnPoints[i].position, Quaternion.identity);
                beastGo.name = $"FrenziedBeast_{i + 1}";
                var eh = beastGo.GetComponent<EnemyHealth>();
                if (eh != null) activeBridgeBeasts.Add(eh);
            }
        }

        // Activate Commander Garrick as AI Ally on the bridge!
        if (commanderGarrick != null && bridgeTriggerPoint != null)
        {
            var ally = commanderGarrick.GetComponent<HolyKnightAllyAI>() ?? commanderGarrick.gameObject.AddComponent<HolyKnightAllyAI>();
            ally.SetCombatActive(true, bridgeTriggerPoint.position);
        }

        MissionTrackerHUD.SetMission("MISSION 1: COLD WELCOME", $"Hold the Stone Bridge with Commander Garrick (0/{activeBridgeBeasts.Count})");
    }

    private void CompleteMissionOne()
    {
        currentStage = Stage.MissionComplete;

        if (commanderGarrick != null)
        {
            var ally = commanderGarrick.GetComponent<HolyKnightAllyAI>();
            if (ally != null) ally.SetCombatActive(false, commanderGarrick.transform.position);
        }

        var runner = VaelDialogueRunner.Instance ?? FindAnyObjectByType<VaelDialogueRunner>();
        Color garrickCol = new Color32(246, 184, 92, 255);
        Color vaelCol = new Color32(250, 212, 92, 255);

        System.Action finishReward = () =>
        {
            SaveSystem.SetStoryFlag("mission1_cold_welcome_complete", true);
            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.AddQuestItem(
                    "Kingdom Iron Buckler",
                    rewardBucklerIcon,
                    "Awarded by Commander Garrick after defending the Stone Pilgrim Bridge and rescuing Private Tomas.");
            }
            PlayerHealth.Instance?.HealPercentOfMaxHealth(1f);
            MainQuestBannerUI.Show("MISSION 1", "Cold Welcome", "Reward: Kingdom Iron Buckler • Unlocked Mission 2: A Trail of Ash", 3.8f, true);
            MissionTrackerHUD.SetMission("MISSION 2: A TRAIL OF ASH", "Follow Inquisitor Lyra deeper into the Weeping Mire");
        };

        if (runner != null)
        {
            runner.PlaySequence(new[]
            {
                new VaelDialogueRunner.DialogueEntry
                {
                    speakerName = "Commander Garrick",
                    speakerColor = garrickCol,
                    portrait = commanderGarrick != null ? commanderGarrick.PortraitSprite : null,
                    line = "...Tomas told me what you did at the watchtower. And you cleared the thorns when my own steel couldn't scratch them."
                },
                new VaelDialogueRunner.DialogueEntry
                {
                    speakerName = "Vael",
                    speakerColor = vaelCol,
                    portrait = null,
                    line = "Like I said—I'm not your enemy. Your Inquisitor is walking into a trap deeper in the woods."
                },
                new VaelDialogueRunner.DialogueEntry
                {
                    speakerName = "Commander Garrick",
                    speakerColor = garrickCol,
                    portrait = commanderGarrick != null ? commanderGarrick.PortraitSprite : null,
                    line = "I still don't trust those glowing scars on your arms, kid. Neither does Lyra. But a man who saves my soldiers earns his place on the march. Take this—consider it payment for Tomas's life."
                }
            }, finishReward);
        }
        else
        {
            finishReward();
        }
    }
}
