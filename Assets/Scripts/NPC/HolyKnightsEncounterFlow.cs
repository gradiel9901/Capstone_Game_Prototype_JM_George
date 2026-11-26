using System.Collections;
using UnityEngine;

/// <summary>
/// Manages the 3-Phase narrative encounter in "the holy knights" scene:
/// - Trigger Zone Entry when Vael approaches up the southern forest path
/// - Live squad reactions (Commander Garrick, Inquisitor Lyra, Sister Elara, Scout Vane)
/// - Post-dialogue handoff: Scout Vane moves northeast to scout the dark mire while the
///   remaining knights hold the campfire clearing as a safe camp hub.
/// </summary>
public class HolyKnightsEncounterFlow : MonoBehaviour
{
    [Header("Squad References")]
    [SerializeField] private HolyKnightNPC commanderGarrick; // Templar (brown-haired)
    [SerializeField] private HolyKnightNPC inquisitorLyra;   // Paladin (blonde)
    [SerializeField] private HolyKnightNPC sisterElara;      // Priestess (hooded healer)
    [SerializeField] private HolyKnightNPC scoutVane;        // Navigator (dark-haired tracker)

    [Header("Post-Cutscene Waypoint")]
    [SerializeField] private Vector3 vaneScoutTargetOffset = new Vector3(2.4f, 1.8f, 0f);

    private bool hasTriggered = false;

    private void Awake()
    {
        AutoBindKnightsIfMissing();
    }

    private void Start()
    {
        MissionTrackerHUD.SetMission("ROAD TO THE WEEPING MIRE", "Approach the Holy Knights' camp ahead");
    }

    private void AutoBindKnightsIfMissing()
    {
        if (commanderGarrick == null) commanderGarrick = FindKnight("HolyKnight_Templar");
        if (inquisitorLyra == null) inquisitorLyra = FindKnight("HolyKnight_Paladin");
        if (sisterElara == null) sisterElara = FindKnight("HolyKnight_Priestess");
        if (scoutVane == null) scoutVane = FindKnight("HolyKnight_Navigator");
    }

    private static HolyKnightNPC FindKnight(string objName)
    {
        var go = GameObject.Find(objName);
        return go != null ? go.GetComponent<HolyKnightNPC>() : null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered) return;
        if (other == null || other.GetComponent<PlayerController>() == null) return;
        hasTriggered = true;
        StartCoroutine(RunEncounterCutscene());
    }

    private IEnumerator RunEncounterCutscene()
    {
        AutoBindKnightsIfMissing();

        // Ensure VaelDialogueRunner exists
        VaelDialogueRunner runner = VaelDialogueRunner.Instance != null
            ? VaelDialogueRunner.Instance
            : FindAnyObjectByType<VaelDialogueRunner>();
        if (runner == null)
        {
            var go = new GameObject("VaelDialogueRunner");
            runner = go.AddComponent<VaelDialogueRunner>();
        }

        // Brief pause as squad reacts to Vael stepping into the clearing
        if (commanderGarrick != null) commanderGarrick.SetFacing(false);
        if (inquisitorLyra != null) inquisitorLyra.SetFacing(true);
        yield return new WaitForSeconds(0.15f);

        Color garrickCol = new Color32(246, 184, 92, 255);
        Color lyraCol = new Color32(255, 232, 148, 255);
        Color elaraCol = new Color32(168, 240, 198, 255);
        Color vaneCol = new Color32(142, 212, 248, 255);
        Color vaelCol = new Color32(250, 212, 92, 255);

        Sprite garrickPort = commanderGarrick != null ? commanderGarrick.PortraitSprite : null;
        Sprite lyraPort = inquisitorLyra != null ? inquisitorLyra.PortraitSprite : null;
        Sprite elaraPort = sisterElara != null ? sisterElara.PortraitSprite : null;
        Sprite vanePort = scoutVane != null ? scoutVane.PortraitSprite : null;

        var sequence = new VaelDialogueRunner.DialogueEntry[]
        {
            // PHASE 1: Trigger Zone Entry
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Commander Garrick",
                speakerColor = garrickCol,
                portrait = garrickPort,
                line = "Hold it right there, boy! State your business. This perimeter is under Kingdom quarantine—no civilians beyond Briar-Rest.",
                onLineShown = () =>
                {
                    if (commanderGarrick != null)
                        commanderGarrick.MoveToPosition(commanderGarrick.transform.position + new Vector3(0.25f, -0.55f, 0f), 2.4f, false);
                }
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Inquisitor Lyra",
                speakerColor = lyraCol,
                portrait = lyraPort,
                line = "Look at his garb, Garrick. He's no villager from Briar-Rest. He's one of the canopy dwellers... or worse, a cultist scout.",
                onLineShown = () =>
                {
                    if (inquisitorLyra != null) inquisitorLyra.SetFacing(true);
                }
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Vael",
                speakerColor = vaelCol,
                portrait = null,
                line = "I'm not with the cult. Their ritual burned my home to ash. I just came from Briar-Rest—the boars are dead, and the survivors are safe."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Scout Vane",
                speakerColor = vaneCol,
                portrait = vanePort,
                line = "...He's telling the truth, Commander. My tracks from the village showed three corrupted beasts cornering the town square. One blade put them all down cleanly.",
                onLineShown = () =>
                {
                    // Vane glances back briefly toward Vael/Garrick, then stays alert
                    if (scoutVane != null) scoutVane.SetFacing(true);
                }
            },

            // PHASE 2: The Clash of Ideals
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Sister Elara",
                speakerColor = elaraCol,
                portrait = elaraPort,
                line = "Wait... look at his arms. Those markings... they glow with the old light of the Vaelwood, yet they're stained with dark miasma. How are you even standing in this air without coughing up blood?",
                onLineShown = () =>
                {
                    if (sisterElara != null)
                        sisterElara.MoveToPosition(sisterElara.transform.position + new Vector3(0.85f, -0.35f, 0f), 2.0f, false);
                }
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Inquisitor Lyra",
                speakerColor = lyraCol,
                portrait = lyraPort,
                line = "Tainted by the rot, just like the beasts. Step aside, forest-child. The High Church has decreed this entire wood a nest of heresy. We are marching into the Weeping Mire to burn the corruption out at its root."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Vael",
                speakerColor = vaelCol,
                portrait = null,
                line = "If you burn the roots, you'll kill the forest—and every innocent creature trapped inside it. The beasts aren't evil. They're in pain from the cult's poison."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Commander Garrick",
                speakerColor = garrickCol,
                portrait = garrickPort,
                line = "Save your breath arguing with the Inquisitor, kid. Orders are orders. Look—if you're heading deeper into those shadows anyway, keep your blade drawn. The cult's acolytes have fortified the mire ahead, and half our vanguard hasn't reported back."
            },

            // PHASE 3: Gameplay Handoff
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Inquisitor Lyra",
                speakerColor = lyraCol,
                portrait = lyraPort,
                line = "Do not get in the Church's way, tainted one. If you fall to the darkness ahead, my blade will not hesitate."
            },
            new VaelDialogueRunner.DialogueEntry
            {
                speakerName = "Sister Elara",
                speakerColor = elaraCol,
                portrait = elaraPort,
                line = "Be careful in the dark ahead... and if you find any of our missing scouts, please—show them the same mercy you showed those villagers."
            }
        };

        runner.PlaySequence(sequence, OnEncounterFinished);
    }

    private void OnEncounterFinished()
    {
        if (inquisitorLyra != null) inquisitorLyra.SetFacing(false);
        if (commanderGarrick != null) commanderGarrick.SetFacing(false);

        // Save story progression flag & display cinematic Main Story Quest Banner
        SaveSystem.SetStoryFlag("act2_blinding_verdict_started", true);
        MainQuestBannerUI.Show("ACT II", "Blinding Verdict", "Venture into the Weeping Mire ahead", 3.4f);

        // Kick off Mission 1: Cold Welcome (Lyra & Vane march down the carved stairs to show the player the path!)
        var m1 = ColdWelcomeMissionManager.Instance ?? FindAnyObjectByType<ColdWelcomeMissionManager>();
        if (m1 != null)
        {
            m1.BeginMissionOneAfterIntro();
        }
        else
        {
            if (scoutVane != null)
                scoutVane.MoveToPosition(scoutVane.transform.position + vaneScoutTargetOffset, 2.6f, false);
            MissionTrackerHUD.SetMission("ACT II: BLINDING VERDICT", "Descend the plateau and venture into the Weeping Mire");
        }
    }
}
