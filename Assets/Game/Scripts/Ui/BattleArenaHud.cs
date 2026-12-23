using UnityEngine;
using UnityEngine.UI;

/// <summary>Prototype Battle Arena HUD. Shared match information sits above the role-specific ability readout.</summary>
public sealed class BattleArenaHud : MonoBehaviour
{
    private enum LocalRole { Auto, PC, VR }
    [SerializeField] private LocalRole localRole = LocalRole.Auto;
    [SerializeField, Min(1)] private int itemSlotsPerPlayer = 5;

    private PCHealth pcHealth;
    private VRCombatTester vrCombat;
    private PCPlayerController pcController;
    private Image pcFill;
    private Image vrFill;
    private Image dashFill;
    private Image attackFill;
    private Text pcHealthText;
    private Text vrHealthText;
    private Text scoreText;
    private Text abilityText;
    private RectTransform pcItems;
    private RectTransform vrItems;
    private bool showPc;
    private GameObject canvasObject;

    public void Configure(bool pc, Camera eye)
    {
        if (canvasObject) Destroy(canvasObject);
        showPc = pc;
        BuildCanvas(eye);
    }

    public void SetVisible(bool visible)
    {
        if (canvasObject) canvasObject.SetActive(visible);
    }

    private void OnDestroy()
    {
        if (canvasObject) Destroy(canvasObject);
    }

    private void Awake()
    {
        pcHealth = FindAnyObjectByType<PCHealth>();
        pcController = FindAnyObjectByType<PCPlayerController>();
        vrCombat = FindAnyObjectByType<VRCombatTester>();
        showPc = ResolveRole();
        BuildCanvas();
    }

    private bool ResolveRole()
    {
        if (localRole == LocalRole.PC) return true;
        if (localRole == LocalRole.VR) return false;
        return !UnityEngine.XR.XRSettings.isDeviceActive;
    }

    private void Update()
    {
        if (pcHealth != null && pcFill != null && pcHealthText != null)
        {
            float ratio = pcHealth.MaxHealth > 0f ? pcHealth.CurrentHealth / pcHealth.MaxHealth : 0f;
            pcFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            pcHealthText.text = $"{Mathf.CeilToInt(pcHealth.CurrentHealth)}";
        }
        if (vrHealthText != null) vrHealthText.text = "100";

        float dashRatio = pcController != null ? pcController.DashCooldownReady : 1f;
        float attackRatio = vrCombat != null ? vrCombat.AttackCooldownReady : 1f;
        if (dashFill != null) dashFill.rectTransform.anchorMax = new Vector2(dashRatio, 1f);
        if (attackFill != null) attackFill.rectTransform.anchorMax = new Vector2(attackRatio, 1f);
        if (abilityText != null)
            abilityText.text = showPc ? $"SHIFT  DASH   {(dashRatio >= .999f ? "READY" : $"{(pcController != null ? pcController.DashCooldownRemaining : 0f):0.0}s")}" :
                $"RIGHT INDEX   {(attackRatio >= .999f ? "READY" : $"{(vrCombat != null ? vrCombat.AttackCooldownRemaining : 0f):0.0}s")}   ·   1.5× ATTACK";
        if (dashFill != null) dashFill.transform.parent.parent.gameObject.SetActive(showPc);
        if (attackFill != null) attackFill.transform.parent.parent.gameObject.SetActive(!showPc);
    }

    private void BuildCanvas(Camera eye = null)
    {
        canvasObject = new GameObject("Battle Arena HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();
        if (!showPc && eye)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eye;
            root.SetParent(eye.transform, false);
            root.sizeDelta = new Vector2(1920f, 1080f);
            root.localPosition = Vector3.forward * 1.25f;
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one * .00075f;
        }
        Panel(root, "HUD Backplate", new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -76f), new Vector2(1120f, 112f), new Color(.025f, .055f, .07f, .88f));
        pcFill = HealthBar(root, "PC Health", new Vector2(-300f, -52f), new Vector2(440f, 34f), new Color(.92f, .24f, .2f));
        vrFill = HealthBar(root, "VR Health", new Vector2(300f, -52f), new Vector2(440f, 34f), new Color(.08f, .72f, .62f));
        pcHealthText = CenteredLabel(root, "PC HP", "100", new Vector2(-300f, -52f), new Vector2(440f, 34f), 20, new Color(.98f, .98f, .95f));
        vrHealthText = CenteredLabel(root, "VR HP", "100", new Vector2(300f, -52f), new Vector2(440f, 34f), 20, new Color(.98f, .98f, .95f));
        CenteredLabel(root, "PC Name", "PC PLAYER", new Vector2(-500f, -24f), new Vector2(200f, 24f), 16, new Color(.95f, .96f, .93f));
        CenteredLabel(root, "VR Name", "VR PLAYER", new Vector2(500f, -24f), new Vector2(200f, 24f), 16, new Color(.95f, .96f, .93f));

        Panel(root, "Round Score Plate", new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -55f), new Vector2(132f, 42f), new Color(.08f, .13f, .15f, .98f));
        scoreText = CenteredLabel(root, "Round Score", "0  :  0", new Vector2(0f, -55f), new Vector2(132f, 42f), 24, new Color(1f, .83f, .34f));
        CenteredLabel(root, "Round Label", "ROUNDS", new Vector2(0f, -80f), new Vector2(120f, 18f), 12, new Color(.7f, .82f, .82f));
        pcItems = ItemRow(root, "PC Items", new Vector2(-300f, -91f), itemSlotsPerPlayer);
        vrItems = ItemRow(root, "VR Items", new Vector2(300f, -91f), itemSlotsPerPlayer);
        BuildAbility(root, "PC Dash Cooldown", new Vector2(0f, 0f), new Vector2(24f, 24f), new Color(.93f, .31f, .2f), out dashFill, out Text dashLabel);
        BuildAbility(root, "VR Attack Cooldown", new Vector2(1f, 0f), new Vector2(-24f, 24f), new Color(.12f, .83f, .7f), out attackFill, out Text attackLabel);
        abilityText = showPc ? dashLabel : attackLabel;
    }

    private static Image HealthBar(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        Image back = Panel(parent, name + " Frame", new Vector2(.5f, 1f), new Vector2(.5f, 1f), position, size, new Color(.1f, .13f, .14f));
        back.rectTransform.pivot = new Vector2(.5f, .5f);
        Image fill = Panel(back.rectTransform, name + " Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        return fill;
    }

    private static RectTransform ItemRow(RectTransform parent, string name, Vector2 position, int count)
    {
        var rowObject = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform row = rowObject.GetComponent<RectTransform>();
        row.SetParent(parent, false);
        row.anchorMin = row.anchorMax = new Vector2(.5f, 1f);
        row.pivot = new Vector2(.5f, .5f);
        row.anchoredPosition = position;
        row.sizeDelta = new Vector2(235f, 31f);
        var layout = rowObject.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 9f; layout.childAlignment = TextAnchor.MiddleCenter;
        for (int i = 0; i < count; i++)
        {
            Image slot = Panel(row, "Empty Item Slot " + (i + 1), Vector2.zero, Vector2.one, Vector2.zero, new Vector2(28f, 28f), new Color(.72f, .8f, .79f, .25f));
            slot.type = Image.Type.Sliced;
        }
        return row;
    }

    private static Text CenteredLabel(RectTransform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        var text = Label(parent, name, value, new Vector2(.5f, 1f), new Vector2(.5f, 1f), fontSize, TextAnchor.MiddleCenter, color);
        RectTransform rect = text.rectTransform;
        rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        return text;
    }

    private static void BuildAbility(RectTransform parent, string name, Vector2 anchor, Vector2 position, Color color, out Image fill, out Text label)
    {
        Image cardImage = Panel(parent, name + " Card", anchor, anchor, position, new Vector2(370f, 68f), new Color(.025f, .055f, .07f, .85f));
        RectTransform card = cardImage.rectTransform;
        card.pivot = anchor;
        Image bar = Panel(card, "Cooldown Bar", new Vector2(.06f, .18f), new Vector2(.94f, .33f), Vector2.zero, Vector2.zero, new Color(.16f, .22f, .23f));
        fill = Panel(bar.rectTransform, "Cooldown Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
        label = Label(card, "Ability Label", name == "PC Dash Cooldown" ? "SHIFT  DASH  ·  READY" : "RIGHT INDEX  ·  1.5× ATTACK", new Vector2(.06f, .42f), new Vector2(.94f, .94f), 16, TextAnchor.MiddleCenter, Color.white);
    }

    private static Image Panel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPosition; rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return image;
    }

    private static Text Label(RectTransform parent, string name, string value, Vector2 anchorMin, Vector2 anchorMax, int size, TextAnchor alignment, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        Text text = obj.GetComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.alignment = alignment; text.color = color; text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }
}
