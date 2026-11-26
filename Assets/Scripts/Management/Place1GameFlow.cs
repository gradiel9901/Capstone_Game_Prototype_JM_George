using System.Collections;
using UnityEngine;

public class Place1GameFlow : MonoBehaviour
{
    [SerializeField] private GameObject portalToNextTown;
    [SerializeField] private VaelDialogueRunner dialogueRunner;

    private bool pickedUpBasicSword = false;

    private void OnEnable()
    {
        DroppedWeaponPickup.OnWeaponPickedUp += HandleWeaponPickedUp;
    }

    private void OnDisable()
    {
        DroppedWeaponPickup.OnWeaponPickedUp -= HandleWeaponPickedUp;
    }

    private void Start()
    {
        if (portalToNextTown != null)
        {
            // Keep portal disabled until Basic Sword is picked up
            var col = portalToNextTown.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }

        if (dialogueRunner == null)
            dialogueRunner = FindAnyObjectByType<VaelDialogueRunner>(FindObjectsInactive.Include);

        if (dialogueRunner != null)
        {
            dialogueRunner.PlayDialogue("Vael", new[]
            {
                "...No. I ran as fast as I could, and I still didn't make it in time.",
                "The fires have already swallowed half the town... Everyone who stayed behind—they're gone.",
                "I can't freeze up now. Look—there's a sword beside that fallen guard. I'd better pick it up first."
            });
        }

        MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", "Pick up the sword beside the fallen guard [E]");
    }

    private void HandleWeaponPickedUp(WeaponInfo info)
    {
        if (pickedUpBasicSword) return;
        pickedUpBasicSword = true;

        if (portalToNextTown != null)
        {
            portalToNextTown.SetActive(true);
            var col = portalToNextTown.GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
        }

        if (dialogueRunner == null)
            dialogueRunner = FindAnyObjectByType<VaelDialogueRunner>(FindObjectsInactive.Include);

        if (dialogueRunner != null)
        {
            dialogueRunner.PlayDialogue("Vael", new[]
            {
                "Forgive me, soldier... I'll make sure your blade still protects what's left.",
                "Wait—listen! I can still hear people screaming from the east!",
                "There are still survivors ahead. That portal at the eastern road leads to the next district—I have to hurry!"
            }, TriggerActOneStartBanner);
        }
        else
        {
            TriggerActOneStartBanner();
        }
    }

    private void TriggerActOneStartBanner()
    {
        SaveSystem.SetStoryFlag("act1_started", true);
        MainQuestBannerUI.Show("ACT I", "Ashes of Vaelwood", "Follow the eastern road toward Briar-Rest", 3.4f, false);
        MissionTrackerHUD.SetMission("ACT I: ASHES OF VAELWOOD", "Go deeper into the village via the eastern portal");
    }
}
