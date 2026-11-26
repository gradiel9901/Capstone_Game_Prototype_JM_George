using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Moral Micro-Event in Zone B (The Overgrown Ravine):
/// A Corrupted Dire-Wolf caught in a Kingdom bear-trap guarded by 2 Cult Scouts.
/// Once the scouts are defeated, Vael can interact [E] to either Pry Open the Trap (compassion)
/// or Mercy Kill the dying beast.
/// </summary>
public class TrappedWolfChoice : MonoBehaviour
{
    [SerializeField] private EnemyHealth[] guardScouts;
    [SerializeField] private float interactRadius = 2.2f;
    [SerializeField] private TextMeshPro worldPrompt;

    private bool resolved = false;
    private bool choiceOpen = false;
    private GameObject choiceCanvasGo;
    private SpriteRenderer sr;
    private Vector3 basePos;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        basePos = transform.position;
        if (worldPrompt != null) worldPrompt.gameObject.SetActive(false);
    }

    private bool AreGuardsDefeated()
    {
        if (guardScouts == null || guardScouts.Length == 0) return true;
        for (int i = 0; i < guardScouts.Length; i++)
        {
            if (guardScouts[i] != null && guardScouts[i].currentHealth > 0) return false;
        }
        return true;
    }

    private void Update()
    {
        if (resolved) return;

        // Subtle whimpering shake in the bear trap
        transform.position = basePos + new Vector3(Mathf.Sin(Time.time * 18f) * 0.025f, 0f, 0f);

        if (choiceOpen)
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) ChoosePryOpenTrap();
                else if (kb.digit2Key.wasPressedThisFrame) ChooseMercyKill();
            }
            return;
        }

        if (VaelDialogueRunner.IsDialogueOpen || PlayerController.Instance == null)
        {
            if (worldPrompt != null) worldPrompt.gameObject.SetActive(false);
            return;
        }

        bool canInteract = AreGuardsDefeated() && Vector2.Distance(PlayerController.Instance.transform.position, transform.position) <= interactRadius;
        if (worldPrompt != null) worldPrompt.gameObject.SetActive(canInteract);

        if (canInteract && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            OpenMoralChoiceUI();
        }
    }

    private void OpenMoralChoiceUI()
    {
        choiceOpen = true;
        if (worldPrompt != null) worldPrompt.gameObject.SetActive(false);
        PlayerController.Instance?.DisableMovement();

        choiceCanvasGo = new GameObject("WolfMoralChoiceCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = choiceCanvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 550;
        var scaler = choiceCanvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite whiteSp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f));

        var panel = new GameObject("ChoicePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(choiceCanvasGo.transform, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.5f);
        prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(680f, 270f);
        panel.GetComponent<Image>().sprite = whiteSp;
        panel.GetComponent<Image>().color = new Color32(18, 22, 26, 242);
        var outl = panel.AddComponent<Outline>();
        outl.effectColor = new Color32(214, 174, 86, 255);
        outl.effectDistance = new Vector2(3f, -3f);

        CreateText(panel.transform, "THE TRAPPED DIRE-WOLF", 26f, new Color32(250, 214, 102, 255), new Vector2(0f, 92f), new Vector2(620f, 36f));
        CreateText(panel.transform, "The corrupted wolf whimpers, thrashing weakly in the rusted Kingdom bear-trap.", 19f, new Color32(236, 234, 226, 255), new Vector2(0f, 44f), new Vector2(620f, 46f));

        CreateChoiceButton(panel.transform, whiteSp, "[1] Pry Open the Trap  —  Calm the beast with Mireth's warmth", new Vector2(0f, -24f), new Color32(34, 78, 52, 245), ChoosePryOpenTrap);
        CreateChoiceButton(panel.transform, whiteSp, "[2] Mercy Kill  —  End its suffering cleanly (+35 Energy)", new Vector2(0f, -88f), new Color32(84, 38, 42, 245), ChooseMercyKill);
    }

    private void ChoosePryOpenTrap()
    {
        if (resolved) return;
        resolved = true;
        CloseChoiceUI();
        SaveSystem.SetStoryFlag("act2_wolf_spared", true);
        StartCoroutine(WolfFreedRoutine());
    }

    private void ChooseMercyKill()
    {
        if (resolved) return;
        resolved = true;
        CloseChoiceUI();
        SaveSystem.SetStoryFlag("act2_wolf_spared", false);
        if (PlayerEnergy.Instance != null) PlayerEnergy.Instance.AddEnergy(35f);

        MagicCastVfx.SpawnImpactBurst(transform.position, new Color(0.85f, 0.90f, 1f, 1f), new Color(0.60f, 0.25f, 0.9f, 1f), 16, ParticleShapeKind.SharpSpark);
        VaelDialogueRunner.Instance?.PlayDialogue("Vael", new[]
        {
            "Rest now... The rot won't hurt you anymore."
        });
        Destroy(gameObject, 0.25f);
    }

    private IEnumerator WolfFreedRoutine()
    {
        MagicCastVfx.SpawnImpactRing(transform.position, 1.8f, new Color(1f, 0.88f, 0.45f, 1f), 0.35f);
        MagicCastVfx.SpawnImpactBurst(transform.position, new Color(1f, 0.90f, 0.48f, 1f), new Color(0.55f, 0.96f, 0.72f, 1f), 22, ParticleShapeKind.SoftGlowOrb);
        if (sr != null) sr.color = Color.white; // Shakes off dark miasma tint!

        bool dlgDone = false;
        if (VaelDialogueRunner.Instance != null)
        {
            VaelDialogueRunner.Instance.PlayDialogue("Vael", new[]
            {
                "Easy... I've got you. Let's get these iron jaws open.",
                "The dark miasma is fading from its eyes... Go—run back into the deep woods!"
            }, () => dlgDone = true);
            while (!dlgDone) yield return null;
        }

        // Wolf dashes safely off into the northern woods (to return later in Act II!)
        Vector3 exitPos = transform.position + new Vector3(5.5f, 2.5f, 0f);
        if (sr != null) sr.flipX = false;
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, exitPos, 5.2f * Time.deltaTime);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void CloseChoiceUI()
    {
        choiceOpen = false;
        if (choiceCanvasGo != null) Destroy(choiceCanvasGo);
        PlayerController.Instance?.EnableMovement();
    }

    private static void CreateText(Transform parent, string text, float size, Color col, Vector2 pos, Vector2 sz)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = sz;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = col;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
    }

    private static void CreateChoiceButton(Transform parent, Sprite sp, string label, Vector2 pos, Color bgCol, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("ChoiceBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(610f, 52f);
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = bgCol;
        var outl = go.AddComponent<Outline>();
        outl.effectColor = new Color32(214, 174, 86, 220);
        outl.effectDistance = new Vector2(2f, -2f);
        go.GetComponent<Button>().onClick.AddListener(onClick);
        CreateText(go.transform, label, 18f, Color.white, Vector2.zero, new Vector2(590f, 44f));
    }
}
