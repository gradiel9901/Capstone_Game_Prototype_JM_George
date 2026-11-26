using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DroppedWeaponPickup : MonoBehaviour
{
    public static event System.Action<WeaponInfo> OnWeaponPickedUp;

    [SerializeField] private WeaponInfo weaponInfo;
    [SerializeField] private Sprite iconSprite;
    [SerializeField] private float interactRadius = 1.45f;

    private float spawnTime = -10f;
    private Vector3 basePos;
    private bool playerInRange = false;
    private GameObject promptObj;
    private TextMeshPro promptText;
    private ParticleSystem sparklePs;

    private void Awake()
    {
        basePos = transform.position;
        if (iconSprite == null)
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) iconSprite = sr.sprite;
        }
        EnsureSparkles();
        EnsurePrompt();
    }

    public static void Spawn(WeaponInfo info, Sprite icon, Vector3 position)
    {
        if (info == null) return;
        GameObject go = new GameObject($"Dropped_{info.name}");
        go.transform.position = position;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = icon;
        sr.sortingOrder = 5;
        go.transform.localScale = Vector3.one * 0.9f;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.85f;

        var pickup = go.AddComponent<DroppedWeaponPickup>();
        pickup.weaponInfo = info;
        pickup.iconSprite = icon;
        pickup.spawnTime = Time.time;
        pickup.basePos = position;
    }

    private void EnsureSparkles()
    {
        if (sparklePs != null) return;
        var existing = transform.Find("PickupSparkles");
        if (existing != null)
        {
            sparklePs = existing.GetComponent<ParticleSystem>();
            return;
        }

        var psObj = new GameObject("PickupSparkles");
        psObj.transform.SetParent(transform, false);
        psObj.transform.localPosition = Vector3.zero;

        sparklePs = psObj.AddComponent<ParticleSystem>();
        var main = sparklePs.main;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.maxParticles = 18;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.96f, 0.62f, 1f),
            new Color(1f, 1f, 1f, 0.95f)
        );

        var emission = sparklePs.emission;
        emission.rateOverTime = 7f;

        var shape = sparklePs.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.35f;

        var colOverLife = sparklePs.colorOverLifetime;
        colOverLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f), new GradientColorKey(Color.white, 0.5f), new GradientColorKey(new Color(1f, 0.85f, 0.35f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) }
        );
        colOverLife.color = grad;

        var psr = psObj.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 6;
        var defShader = Shader.Find("Sprites/Default");
        if (defShader != null)
        {
            psr.material = new Material(defShader);
        }
    }

    private void EnsurePrompt()
    {
        if (promptObj != null) return;
        var existing = transform.Find("PickupPrompt");
        if (existing != null)
        {
            promptObj = existing.gameObject;
            promptText = existing.GetComponent<TextMeshPro>();
            promptObj.SetActive(false);
            return;
        }

        promptObj = new GameObject("PickupPrompt");
        promptObj.transform.SetParent(transform, false);
        promptObj.transform.localPosition = new Vector3(0f, 0.72f, 0f);

        promptText = promptObj.AddComponent<TextMeshPro>();
        promptText.text = "[E] Pick Up";
        promptText.fontSize = 2.8f;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.color = new Color(1f, 0.95f, 0.62f, 1f);
        promptText.fontStyle = FontStyles.Bold;
        promptText.outlineWidth = 0.25f;
        promptText.outlineColor = new Color32(20, 16, 28, 255);
        promptText.sortingOrder = 25;
        promptObj.SetActive(false);
    }

    private void Update()
    {
        float bob = Mathf.Sin((Time.time - Mathf.Max(0f, spawnTime)) * 3.5f) * 0.08f;
        transform.position = new Vector3(basePos.x, basePos.y + bob, basePos.z);

        bool nearPlayer = playerInRange;
        if (!nearPlayer && PlayerController.Instance != null)
        {
            float dist = Vector2.Distance(PlayerController.Instance.transform.position, basePos);
            nearPlayer = dist <= interactRadius;
        }
        else if (nearPlayer && PlayerController.Instance != null)
        {
            float dist = Vector2.Distance(PlayerController.Instance.transform.position, basePos);
            if (dist > interactRadius * 1.25f) nearPlayer = false;
        }

        bool canShowPrompt = nearPlayer && !VaelDialogueRunner.IsDialogueOpen && !InventoryUI.IsOpen;
        if (promptObj != null && promptObj.activeSelf != canShowPrompt)
        {
            promptObj.SetActive(canShowPrompt);
        }

        if (canShowPrompt && Time.time - spawnTime >= 0.35f)
        {
            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                TryPickUp();
            }
        }
    }

    private void TryPickUp()
    {
        if (InventoryUI.Instance != null && InventoryUI.Instance.TryAddItem(weaponInfo, iconSprite))
        {
            if (ActiveInventory.Instance != null && ActiveInventory.Instance.GetActiveWeaponInfo() == null)
            {
                ActiveInventory.Instance.EquipWeaponInActiveSlot(weaponInfo, iconSprite);
            }
            OnWeaponPickedUp?.Invoke(weaponInfo);
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
            playerInRange = false;
    }
}
