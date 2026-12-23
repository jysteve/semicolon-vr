using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.XR;
using Semicolon.Games.BattleArena;
using Semicolon.Core;
using Keyboard = UnityEngine.InputSystem.Keyboard;
using Mouse = UnityEngine.InputSystem.Mouse;

public enum BattleItemId
{
    PcShockPad, PcExoskeleton, PcDashPack, PcInertiaBoots, PcLowStance, PcTacticalStep, PcWarningSensor,
    PcEmergencyShield, PcReactiveCore, PcDrownPlate,
    VrPressureLauncher, VrLightProjectile, VrExpandedWarhead, VrRapidFire, VrSteadyGrip, VrShield, VrGuidance,
    VrOvercharge, VrQuickReload, VrBreakerShot
}

public sealed class BattleItemDefinition
{
    public BattleItemId id; public string title; public string description; public bool special;
    public BattleItemDefinition(BattleItemId id, string title, string description, bool special = false)
    { this.id = id; this.title = title; this.description = description; this.special = special; }
}

public static class BattleItemCatalog
{
    public static readonly BattleItemDefinition[] Pc = {
        new(BattleItemId.PcShockPad,"충격 흡수 패드","투사체 피해 3 감소"), new(BattleItemId.PcExoskeleton,"강화 외골격","최대 체력 +15"),
        new(BattleItemId.PcDashPack,"긴급 대쉬 팩","대쉬 쿨타임 2.5초"), new(BattleItemId.PcInertiaBoots,"관성 부츠","대쉬 지속시간 +0.25초"),
        new(BattleItemId.PcLowStance,"저자세 훈련","웅크린 이동 속도 +1m/s"), new(BattleItemId.PcTacticalStep,"전술 스텝","이동 속도 +1m/s"),
        new(BattleItemId.PcWarningSensor,"충돌 경고기","투사체 접근 방향 표시"), new(BattleItemId.PcEmergencyShield,"비상 보호막","라운드마다 투사체 2발 피해 무시",true),
        new(BattleItemId.PcReactiveCore,"반응형 대쉬 코어","대쉬 쿨타임 1.5초",true), new(BattleItemId.PcDrownPlate,"물귀신 전투판","라운드 첫 피격 시 VR 체력 -30",true)
    };
    public static readonly BattleItemDefinition[] Vr = {
        new(BattleItemId.VrPressureLauncher,"고압 발사기","투사체 피해 +10"), new(BattleItemId.VrLightProjectile,"경량 탄체","투사체 속도 +20%"),
        new(BattleItemId.VrExpandedWarhead,"확장 탄두","판정 크기 +20%, 벽 판정 유지"), new(BattleItemId.VrRapidFire,"연사 보정기","발사 간격 -0.15초"),
        new(BattleItemId.VrSteadyGrip,"안정화 그립","발사 간격 +0.15초, 탄속 +40%"), new(BattleItemId.VrShield,"보호막","빗나간 피해 -1"),
        new(BattleItemId.VrGuidance,"궤적 가이드","PC와 6m 이내에서 유도"), new(BattleItemId.VrOvercharge,"과충전 탄두","피해 +25, 빗나가면 추가 피해 10",true),
        new(BattleItemId.VrQuickReload,"퀵 리로드 코어","발사 간격 -0.25초, 빗나간 피해 -3",true), new(BattleItemId.VrBreakerShot,"브레이커 샷","피해 +25, 속도 +15%, 쿨타임 +0.5초",true)
    };

    public static BattleItemDefinition Find(BattleItemId id)
    {
        foreach (BattleItemDefinition item in Pc) if (item.id == id) return item;
        foreach (BattleItemDefinition item in Vr) if (item.id == id) return item;
        return null;
    }
}

/// <summary>Battle Arena HUD. Shared match information sits above the role-specific ability readout.</summary>
public sealed class BattleArenaHud : MonoBehaviour
{
    private enum LocalRole { Auto, PC, VR }
    [SerializeField] private LocalRole localRole = LocalRole.Auto;
    [SerializeField, Range(1, 2)] private int itemSlotsPerPlayer = 2;

    private PCHealth pcHealth;
    private VRCombatTester vrCombat;
    private PCPlayerController pcController;
    private VRHealth vrHealth;
    private BattleArenaNetworkSession networkSession;
    private BattleArenaAudio audioEffects;
    private Image pcFill;
    private Image vrFill;
    private Image pcLagFill;
    private Image vrLagFill;
    private Image dashFill;
    private Image attackFill;
    private Text pcHealthText;
    private Text vrHealthText;
    private Text scoreText;
    private Text abilityText;
    private Text pcAbilityLabel;
    private Text vrAbilityLabel;
    private Image[] pcRoundPips = new Image[3];
    private Image[] vrRoundPips = new Image[3];
    private int completedRounds;
    private int pcRounds;
    private int vrRounds;
    private bool roundEnded;
    private float roundSeconds = BattleArenaNetworkSession.RoundDuration;
    private Text roundClock;
    private bool matchComplete;
    private float nextRoundAt;
    private Vector3 pcSpawn;
    private Vector3 vrSpawn;
    private bool showPc;
    private readonly List<BattleItemId> pcOwnedItems = new List<BattleItemId>();
    private readonly List<BattleItemId> vrOwnedItems = new List<BattleItemId>();
    private readonly List<BattleItemDefinition> itemChoices = new List<BattleItemDefinition>();
    private bool itemChoicePending;
    private bool loserIsPc;
    private bool itemWasChosen;
    private float itemChoiceDeadline;
    private string lastItemChoice = "";
    private int lastNetworkItemSeen = -1;
    private int vrChoiceIndex;
    private float nextVrChoiceStep;
    private bool vrSelectWasPressed;
    private int observedRoundGeneration;
    private Material vrHudMaterial;
    public bool IsChoosingItem => roundEnded;
    public void SetVisible(bool visible) { if (root) root.gameObject.SetActive(visible); }

    public void ConfigureNetworkView(bool pc, Camera view)
    {
        showPc = pc;
        viewingPc = null;
        eye = view;
        observedRoundGeneration = networkSession.RoundGeneration;
        if (!root) return;
        var canvas = root.GetComponent<Canvas>();
        if (!pc && view && QuestConnectionPanel.Instance)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            root.SetParent(view.transform, false);
            root.sizeDelta = new Vector2(1600, 900);
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one * .00108f;
            root.localPosition = Vector3.forward * 1.23f;
            var shader = Resources.Load<Shader>("BattleHudOverlay");
            if (shader)
            {
                vrHudMaterial = new Material(shader);
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                    graphic.material = vrHudMaterial;
            }
        }
        else
        {
            root.SetParent(null, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (!scaler) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }
        ViewRole();
    }

    private void Awake()
    {
        pcHealth = FindAnyObjectByType<PCHealth>();
        pcController = FindAnyObjectByType<PCPlayerController>();
        vrCombat = FindAnyObjectByType<VRCombatTester>();
        vrHealth = FindAnyObjectByType<VRHealth>();
        networkSession = FindAnyObjectByType<BattleArenaNetworkSession>();
        audioEffects = FindAnyObjectByType<BattleArenaAudio>();
        showPc = ResolveRole();
        Transform pcSpawnPoint = GameObject.Find("PCSpawnPoint")?.transform;
        Transform vrSpawnPoint = GameObject.Find("VRSpawnPoint")?.transform;
        pcSpawn = pcSpawnPoint != null ? pcSpawnPoint.position : new Vector3(-14f, 1f, 0f);
        // VR rig starts one metre lower than the marker because tracked head height is local to the rig root.
        Transform vrPlayer = GameObject.Find("VRPlayer")?.transform;
        vrSpawn = vrPlayer != null ? vrPlayer.position : (vrSpawnPoint != null ? vrSpawnPoint.position + Vector3.down : new Vector3(14f, 0f, 0f));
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
        if (networkSession != null && networkSession.IsNetworkLive)
        {
            showPc = networkSession.IsServer;
            abilityText = showPc ? pcAbilityLabel : vrAbilityLabel;
            pcRounds = networkSession.PcRoundWins;
            vrRounds = networkSession.VrRoundWins;
            scoreText.text = $"{pcRounds} : {vrRounds}";
            RefreshRoundPips();
            if (roundEnded && !matchComplete && itemChoices.Count == 0)
            {
                int[] ids = networkSession.CurrentOffer;
                if (ids[0] >= 0 && ids[1] >= 0 && ids[2] >= 0)
                    foreach (int id in ids) itemChoices.Add(BattleItemCatalog.Find((BattleItemId)id));
            }
            if (networkSession.LastSelectedItem.HasValue && lastNetworkItemSeen != (int)networkSession.LastSelectedItem.Value)
            {
                BattleItemId networkItem = networkSession.LastSelectedItem.Value;
                List<BattleItemId> ownerItems = (int)networkItem < (int)BattleItemId.VrPressureLauncher ? pcOwnedItems : vrOwnedItems;
                if (!ownerItems.Contains(networkItem))
                {
                    ownerItems.Add(networkItem);
                    if (!networkSession.IsServer && (int)networkItem >= (int)BattleItemId.VrPressureLauncher)
                        vrCombat?.ApplyItem(networkItem);
                }
                lastNetworkItemSeen = (int)networkItem;
                RefreshOwnedItemSlots();
                audioEffects?.PlayItemChoice();
            }
            if (!itemWasChosen && itemChoicePending && networkSession.LastSelectedItem.HasValue)
            {
                lastItemChoice = BattleItemCatalog.Find(networkSession.LastSelectedItem.Value)?.title ?? "아이템";
                itemWasChosen = true;
                nextRoundAt = Time.time + 3f;
            }
            if (!networkSession.IsServer && networkSession.RoundGeneration != observedRoundGeneration)
            {
                observedRoundGeneration = networkSession.RoundGeneration;
                BeginNextRound();
            }
        }
        if ((networkSession == null || !networkSession.IsNetworkLive) && localRole == LocalRole.Auto && !UnityEngine.XR.XRSettings.isDeviceActive && (Keyboard.current?.f1Key.wasPressedThisFrame == true))
        { showPc = !showPc; abilityText = showPc ? pcAbilityLabel : vrAbilityLabel; }
        if (!roundEnded && (!networkSession || !networkSession.IsNetworkLive || networkSession.IsServer))
        {
            if (pcHealth != null && IsOutsideArena(pcHealth.transform.position)) pcHealth.DefeatByLeavingArena();
            if (vrHealth != null && IsOutsideArena(vrHealth.transform.position)) vrHealth.DefeatByLeavingArena();
        }
        if (pcHealth != null && pcFill != null && pcHealthText != null)
        {
            float ratio = pcHealth.MaxHealth > 0f ? pcHealth.CurrentHealth / pcHealth.MaxHealth : 0f;
            SetAnimatedBar(pcFill, ratio, 11f);
            if (pcLagFill != null) SetAnimatedBar(pcLagFill, ratio, .22f);
            pcHealthText.text = $"{Mathf.CeilToInt(pcHealth.CurrentHealth)}";
        }
        if (vrHealth == null) vrHealth = FindAnyObjectByType<VRHealth>();
        if (vrHealth != null && vrFill != null && vrHealthText != null)
        {
            float ratio = vrHealth.MaxHealth > 0f ? vrHealth.CurrentHealth / vrHealth.MaxHealth : 0f;
            SetAnimatedBar(vrFill, ratio, 11f);
            if (vrLagFill != null) SetAnimatedBar(vrLagFill, ratio, .22f);
            vrHealthText.text = $"{Mathf.CeilToInt(vrHealth.CurrentHealth)}";
        }

        float dashRatio = pcController != null ? pcController.DashCooldownReady : 1f;
        float attackRatio = vrCombat != null ? vrCombat.AttackCooldownReady : 1f;
        if (dashFill != null) SetAnimatedBar(dashFill, dashRatio, 7f);
        if (attackFill != null) SetAnimatedBar(attackFill, attackRatio, 7f);
        if (abilityText != null)
            abilityText.text = showPc ? $"DASH   {(dashRatio >= .999f ? "READY" : $"{(pcController != null ? pcController.DashCooldownRemaining : 0f):0.0}s")}" :
                $"{(attackRatio >= .999f ? "READY" : $"{(vrCombat != null ? vrCombat.AttackCooldownRemaining : 0f):0.0}s")}   ·   1.5x ATTACK";

        if (networkSession && networkSession.IsNetworkLive)
            roundSeconds = networkSession.RoundSecondsRemaining;
        else if (!roundEnded && pcHealth != null && vrHealth != null && pcHealth.CurrentHealth > 0f && vrHealth.CurrentHealth > 0f)
        {
            roundSeconds = Mathf.Max(0f, roundSeconds - Time.deltaTime);
            if (roundSeconds <= 0f) vrHealth.DefeatByTimeout();
        }
        int seconds = Mathf.CeilToInt(roundSeconds);
        roundClock.text = $"{seconds / 60:00}:{seconds % 60:00}";
        roundClock.color = seconds <= 20 ? Fire : Color.white;

        if (!roundEnded && (!networkSession || !networkSession.IsNetworkLive || pcRounds + vrRounds > completedRounds) && ((pcHealth != null && pcHealth.CurrentHealth <= 0f) || (vrHealth != null && vrHealth.CurrentHealth <= 0f)))
            EndRound(pcHealth == null || pcHealth.CurrentHealth > 0f);
        bool authoritative = !networkSession || !networkSession.IsNetworkLive || networkSession.IsServer;
        if (itemChoicePending && itemChoices.Count > 0 && !itemWasChosen && authoritative && Time.time >= itemChoiceDeadline)
        {
            var item = itemChoices[Random.Range(0, itemChoices.Count)];
            if (networkSession && networkSession.IsNetworkLive && !loserIsPc)
                networkSession.ReportSelectedItem(item.id);
            else ChooseItem(item);
        }
        if (roundEnded && !matchComplete && itemWasChosen && authoritative && Time.time >= nextRoundAt) BeginNextRound();
        if (Time.time - endedAt >= 1.35f) HandleVrItemSelection();
        Present();
    }

    private void HandleVrItemSelection()
    {
        if (!itemChoicePending || itemWasChosen || loserIsPc || showPc || itemChoices.Count != 3) return;
        var quest = QuestConnectionPanel.Instance;
        if (quest && quest.IsGameMenuOpen) { vrSelectWasPressed = true; return; }
        if (quest && eye && QuestHandInput.TryGetAim(false, out Pose aim, out bool pinch))
        {
            Transform tracking = eye.transform.parent;
            Ray ray = new Ray(tracking.TransformPoint(aim.position), tracking.rotation * aim.rotation * Vector3.forward);
            for (int i = 0; i < itemChoices.Count; i++)
            {
                RectTransform card = frames[i].rectTransform;
                if (!new Plane(card.forward, card.position).Raycast(ray, out float distance)) continue;
                Vector3 point = card.InverseTransformPoint(ray.GetPoint(distance));
                if (!card.rect.Contains(new Vector2(point.x, point.y))) continue;
                vrChoiceIndex = i;
                if (pinch && !vrSelectWasPressed) ChooseItem(itemChoices[i]);
                break;
            }
            vrSelectWasPressed = pinch;
            return;
        }
        InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        bool selectPressed = false;
        if (rightHand.isValid)
        {
            if (rightHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis) && Time.time >= nextVrChoiceStep)
            {
                if (axis.x > .65f) { vrChoiceIndex = (vrChoiceIndex + 1) % itemChoices.Count; nextVrChoiceStep = Time.time + .25f; }
                else if (axis.x < -.65f) { vrChoiceIndex = (vrChoiceIndex + itemChoices.Count - 1) % itemChoices.Count; nextVrChoiceStep = Time.time + .25f; }
            }
            selectPressed = rightHand.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
        }
        else
        {
            if ((Keyboard.current?.rightArrowKey.wasPressedThisFrame == true) || (Keyboard.current?.dKey.wasPressedThisFrame == true)) vrChoiceIndex = (vrChoiceIndex + 1) % itemChoices.Count;
            if ((Keyboard.current?.leftArrowKey.wasPressedThisFrame == true) || (Keyboard.current?.aKey.wasPressedThisFrame == true)) vrChoiceIndex = (vrChoiceIndex + itemChoices.Count - 1) % itemChoices.Count;
            selectPressed = (Keyboard.current?.enterKey.wasPressedThisFrame == true) || (Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true);
        }
        if (selectPressed && !vrSelectWasPressed) ChooseItem(itemChoices[vrChoiceIndex]);
        vrSelectWasPressed = selectPressed;
    }

    private void RollItemChoices(bool pcLoser)
    {
        loserIsPc = pcLoser;
        vrChoiceIndex = 0;
        if (showPc == pcLoser || !networkSession || !networkSession.IsNetworkLive) pcController?.SetSelectionCursorFree();
        itemChoices.Clear();
        itemWasChosen = false;
        itemChoicePending = true;
        itemChoiceDeadline = endedAt + 31.35f;
        BattleItemDefinition[] pool = pcLoser ? BattleItemCatalog.Pc : BattleItemCatalog.Vr;
        List<BattleItemDefinition> available = new List<BattleItemDefinition>();
        List<BattleItemId> owned = pcLoser ? pcOwnedItems : vrOwnedItems;
        foreach (BattleItemDefinition item in pool) if (!owned.Contains(item.id)) available.Add(item);
        if (pcLoser)
        {
            if (owned.Contains(BattleItemId.PcDashPack) || owned.Contains(BattleItemId.PcReactiveCore))
            { available.RemoveAll(i => i.id == BattleItemId.PcDashPack || i.id == BattleItemId.PcReactiveCore); }
        }
        if (networkSession != null && networkSession.IsNetworkLive && !networkSession.IsServer)
        {
            itemChoices.Clear();
            return;
        }
        for (int i = 0; i < 3 && available.Count > 0; i++)
        {
            int index = Random.Range(0, available.Count); BattleItemDefinition selected = available[index]; itemChoices.Add(selected); available.RemoveAt(index);
            if (selected.id == BattleItemId.PcDashPack || selected.id == BattleItemId.PcReactiveCore)
                available.RemoveAll(candidate => candidate.id == BattleItemId.PcDashPack || candidate.id == BattleItemId.PcReactiveCore);
        }
        if (networkSession != null && networkSession.IsNetworkLive && networkSession.IsServer && itemChoices.Count == 3)
            networkSession.PublishItemOffer(new[] { (int)itemChoices[0].id, (int)itemChoices[1].id, (int)itemChoices[2].id });
        itemChoicePending = itemChoices.Count > 0;

    }

    private void ChooseItem(BattleItemDefinition item)
    {
        if (itemWasChosen || item == null) return;
        if (networkSession && networkSession.IsNetworkLive && !networkSession.IsServer)
        {
            networkSession.ReportSelectedItem(item.id);
            return;
        }
        (loserIsPc ? pcOwnedItems : vrOwnedItems).Add(item.id);
        lastItemChoice = item.title; itemWasChosen = true; nextRoundAt = Time.time + 3f;
        RefreshOwnedItemSlots();
        Debug.Log($"{(loserIsPc ? "PC" : "VR")} selected item: {item.title}", this);
        audioEffects?.PlayItemChoice();
        if (networkSession != null && networkSession.IsNetworkLive) lastNetworkItemSeen = (int)item.id;
        ApplyItem(item.id);
        networkSession?.ReportSelectedItem(item.id);
    }

    private void ApplyItem(BattleItemId id)
    {
        if (loserIsPc)
        {
            if (id == BattleItemId.PcExoskeleton) pcHealth?.IncreaseMaxHealth(15f);
            if (id == BattleItemId.PcShockPad) pcHealth?.AddDamageReduction(3f);
            if (id == BattleItemId.PcEmergencyShield) pcHealth?.GrantEmergencyShield(2);
            if (id == BattleItemId.PcDrownPlate) pcHealth?.EnableDrownPlate();
            if (id == BattleItemId.PcDashPack) pcController?.SetItemDashStats(2.5f, 0f);
            if (id == BattleItemId.PcInertiaBoots) pcController?.SetItemDashStats(0f, .25f);
            if (id == BattleItemId.PcLowStance) pcController?.SetCrouchSpeedBonus(1f);
            if (id == BattleItemId.PcTacticalStep) pcController?.SetMoveBonus(1f);
            if (id == BattleItemId.PcWarningSensor) vrCombat?.EnableWarningSensor();
            if (id == BattleItemId.PcReactiveCore) pcController?.SetItemDashStats(1.5f, 0f);
        }
        else vrCombat?.ApplyItem(id);
    }

    private static bool IsOutsideArena(Vector3 position) => Mathf.Abs(position.x) > 18f || Mathf.Abs(position.z) > 13f || position.y < -1f;


    void EndRound(bool pcWon)
    {
        roundEnded = true;
        endedAt = Time.time;
        bool localWin = pcWon == showPc;
        audioEffects?.PlayRoundResult(localWin);
        if (!networkSession || !networkSession.IsNetworkLive)
        {
            if (pcWon) pcRounds++; else vrRounds++;
        }
        matchComplete = pcRounds >= 3 || vrRounds >= 3;
        scoreText.text = $"{pcRounds} : {vrRounds}";
        resultLabel.text = localWin ? "VICTORY" : "DEFEAT";
        resultLabel.color = localWin ? Gold : Soft;
        resultHint.text = (matchComplete ? "FINAL SCORE" : "ROUND  " + (pcRounds + vrRounds).ToString("00")) + $"      {pcRounds}   :   {vrRounds}";
        if (pcWon && roundSeconds <= 0f)
            resultHint.text = "TIME UP   ·   PC WINS      " + resultHint.text;
        pcHealthText.gameObject.SetActive(false);
        vrHealthText.gameObject.SetActive(false);
        RefreshRoundPips();
        pcController.SetRoundControlEnabled(false);
        vrCombat.SetRoundControlEnabled(false);
        if (!matchComplete) RollItemChoices(!pcWon);
    }

    private void BeginNextRound()
    {
        bool authoritative = !networkSession || !networkSession.IsNetworkLive || networkSession.IsServer;
        if (authoritative)
        {
            pcHealth?.RestoreFullHealth();
            if (pcOwnedItems.Contains(BattleItemId.PcEmergencyShield)) pcHealth?.GrantEmergencyShield(2);
            if (pcOwnedItems.Contains(BattleItemId.PcDrownPlate)) pcHealth?.EnableDrownPlate();
            vrHealth?.RestoreFullHealth();
            pcController?.ResetForRound(pcSpawn);
        }
        pcController?.SetRoundControlEnabled(authoritative);
        if (vrCombat != null) { vrCombat.ResetForRound(vrSpawn); vrCombat.SetRoundControlEnabled(!networkSession || !networkSession.IsNetworkLive || !networkSession.IsServer); }
        result.gameObject.SetActive(false);
        selection.gameObject.SetActive(false);
        completedRounds = pcRounds + vrRounds;
        itemChoices.Clear();
        pcHealthText.gameObject.SetActive(true); vrHealthText.gameObject.SetActive(true);
        itemChoicePending = false;
        itemWasChosen = false;
        lastNetworkItemSeen = -1;
        networkSession?.ResetRound();
        roundEnded = false;
        roundSeconds = BattleArenaNetworkSession.RoundDuration;
        RefreshRoundPips();
    }

    static readonly Color Ice = new Color32(44, 234, 255, 255), Fire = new Color32(255, 132, 54, 255),
        Gold = new Color32(255, 208, 82, 255), Ink = new Color32(10, 16, 32, 246), Slate = new Color32(44, 59, 80, 255),
        Soft = new Color32(186, 206, 225, 255);
    readonly Image[,] slots = new Image[2, 2];
    readonly Image[] cards = new Image[3], frames = new Image[3], icons = new Image[3], buttons = new Image[3];
    readonly Text[] titles = new Text[3], descs = new Text[3], grades = new Text[3], actions = new Text[3];
    readonly Sprite[] gear = new Sprite[20];
    readonly List<Sprite> generated = new();
    RectTransform root, board, result, selection;
    Text resultLabel, resultHint, prompt, clock, warning, round;
    Image timer, damage, reticle;
    Sprite circle, cut, reverse;
    Texture2D shapes;
    Camera eye;
    bool? viewingPc;
    float endedAt, previousHp, hurt, previousCharge = 1, pulse;
    Font body;

    Sprite Slice(Texture2D tex, Rect rect)
    {
        var s = Sprite.Create(tex, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        generated.Add(s);
        return s;
    }

    void LoadArt()
    {
        body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var sheet = Resources.Load<Texture2D>("ApexArena/Gear");
        float w = sheet.width / 5f, h = sheet.height / 4f;
        for (int i = 0; i < 20; i++)
            gear[i] = Slice(sheet, new Rect(i % 5 * w + 2, (3 - i / 5) * h + 2, w - 4, h - 4));
        shapes = new Texture2D(384, 128, TextureFormat.RGBA32, false);
        for (int x = 0; x < 128; x++)
            for (int y = 0; y < 128; y++)
            {
                float a = Mathf.Clamp01(62.5f - Vector2.Distance(new(x, y), new(63.5f, 63.5f)));
                shapes.SetPixel(x, y, new Color(1, 1, 1, a));
                a = Mathf.Clamp01((x + y - 11) * .8f) * Mathf.Clamp01((243 - x - y) * .8f);
                shapes.SetPixel(128 + x, y, new Color(1, 1, 1, a));
                shapes.SetPixel(383 - x, y, new Color(1, 1, 1, a));
            }
        shapes.Apply();
        circle = Slice(shapes, new Rect(1, 1, 126, 126));
        cut = Slice(shapes, new Rect(129, 1, 126, 126));
        reverse = Slice(shapes, new Rect(257, 1, 126, 126));
    }

    static RectTransform Node(RectTransform parent, string id, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.sizeDelta = new(w, h); rect.anchoredPosition = new(x, y);
        return rect;
    }

    static Image Tile(RectTransform parent, string id, float x, float y, float w, float h, Color color, Sprite sprite = null)
    {
        var graphic = Node(parent, id, x, y, w, h).gameObject.AddComponent<Image>();
        graphic.color = color; graphic.sprite = sprite; graphic.raycastTarget = false;
        return graphic;
    }

    Text Type(RectTransform parent, string value, float x, float y, float width, int size, Color color, FontStyle style = FontStyle.Bold)
    {
        var label = Node(parent, "Label", x, y, width, size * 1.55f).gameObject.AddComponent<Text>();
        label.font = body; label.fontSize = size; label.color = color;
        label.alignment = TextAnchor.MiddleCenter; label.fontStyle = style;
        label.raycastTarget = false; label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = value;
        return label;
    }

    static Image Meter(RectTransform parent, Color c, bool mirror = false)
    {
        Image i = Tile(parent, "Level", 0, 0, 0, 0, c);
        var r = i.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.pivot = new(mirror ? 1 : 0, .5f);
        return i;
    }

    static void SetAnimatedBar(Image image, float target, float speed)
    {
        var r = image.rectTransform;
        target = Mathf.Clamp01(target);
        float old = r.pivot.x == 0 ? r.anchorMax.x : 1 - r.anchorMin.x;
        float value = Mathf.MoveTowards(old, target, Time.deltaTime * speed);
        if (r.pivot.x == 0) r.anchorMax = new(value, 1);
        else r.anchorMin = new(1 - value, 0);
    }

    void Wing(int side, Texture2D portraits, out Image fill, out Image lag, out Text hp)
    {
        bool pc = side == 0;
        float s = pc ? -1 : 1;
        Color team = pc ? Ice : Fire;
        Sprite shape = pc ? cut : reverse;
        var wing = Tile(board, "Wing", s * 377, 0, 560, 72, Ink, shape).rectTransform;
        var portrait = Slice(portraits, new Rect(side * portraits.width * .5f, 0, portraits.width * .5f, portraits.height));
        Tile(wing, "Contour", s * 267, -4, 96, 96, team, shape);
        Tile(wing, "Portrait", s * 267, -4, 90, 90, Color.white, portrait);
        Type(wing, pc ? "PC  /  VECTOR" : "VR  /  BASTION", s * 114, 16, 211, 22, Color.white, FontStyle.BoldAndItalic);
        hp = Type(wing, "100", -s * 196, 16, 80, 25, team);
        var track = Tile(wing, "HP", -s * 12, -13, 446, 20, Slate).rectTransform;
        lag = Meter(track, Gold, !pc);
        fill = Meter(track, team, !pc);
        Tile(track, "Gloss", 0, 7, 446, 4, new Color(1, 1, 1, .42f));
        for (int j = 1; j < 10; j++) Tile(track, "Notch", -223 + 44.6f * j, 0, 2, 20, new Color(.02f, .04f, .09f, .4f));
        for (int j = 0; j < 3; j++)
        {
            var pip = Tile(board, "Win", s * (89 + 24 * j), -54, 17, 17, Slate, circle);
            (pc ? pcRoundPips : vrRoundPips)[j] = pip;
        }
        for (int j = 0; j < itemSlotsPerPlayer; j++)
        {
            var ring = Tile(wing, "Loadout", s * (188 - 48 * j), -60, 42, 42, Ink, circle);
            Tile(ring.rectTransform, "Socket", 0, 0, 36, 36, Slate, circle);
            var mask = Tile(ring.rectTransform, "Round mask", 0, 0, 34, 34, Ink, circle);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            slots[side, j] = Tile(mask.rectTransform, "Gear", 0, 0, 31, 31, Color.clear);
        }
    }

    void BuildAbility(bool pc, out Image fill, out Text label)
    {
        Color team = pc ? Ice : Fire;
        var card = Tile(root, "Ability", 0, 68, 398, 62, Ink, cut).rectTransform;
        card.anchorMin = card.anchorMax = new(.5f, 0);
        Tile(card, "Key", -136, 4, 89, 30, team, cut);
        Type(card, pc ? "SHIFT" : "INDEX", -136, 4, 88, 17, Ink);
        label = Type(card, "", 44, 4, 258, 18, Color.white);
        var track = Tile(card, "Charge", 0, -21, 343, 5, Slate).rectTransform;
        fill = Meter(track, team);
    }
    void BuildCanvas()
    {
        LoadArt();
        eye = Camera.main;
        var canvas = new GameObject("Battle Arena HUD", typeof(Canvas)).GetComponent<Canvas>();
        root = (RectTransform)canvas.transform;
        if (XRSettings.isDeviceActive && eye)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eye;
            root.SetParent(eye.transform, false);
            root.sizeDelta = new(1600, 900);
            root.localScale = Vector3.one * .00108f;
            root.localPosition = Vector3.forward * 1.23f;
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }
        canvas.sortingOrder = 100;
        damage = Tile(root, "Hit", 0, 0, 0, 0, Color.clear);
        damage.rectTransform.anchorMin = Vector2.zero; damage.rectTransform.anchorMax = Vector2.one;
        board = Node(root, "Scoreboard", 0, -74, 1440, 120);
        board.anchorMin = board.anchorMax = new(.5f, 1);
        var portraits = Resources.Load<Texture2D>("ApexArena/Duel");
        Wing(0, portraits, out pcFill, out pcLagFill, out pcHealthText);
        Wing(1, portraits, out vrFill, out vrLagFill, out vrHealthText);
        Tile(board, "Score plate", 0, -5, 174, 82, Ink, cut);
        round = Type(board, "ROUND  01", 0, 17, 166, 15, Gold);
        scoreText = Type(board, "0 : 0", 0, -13, 156, 34, Color.white, FontStyle.BoldAndItalic);
        var clockPlate = Tile(board, "Round timer", 0, -72, 144, 44, Ink, cut);
        roundClock = Type(clockPlate.rectTransform, "02:00", 0, 0, 136, 30, Color.white, FontStyle.Bold);
        BuildAbility(true, out dashFill, out pcAbilityLabel);
        BuildAbility(false, out attackFill, out vrAbilityLabel);
        abilityText = showPc ? pcAbilityLabel : vrAbilityLabel;
        reticle = Tile(root, "Sight", 0, 0, 8, 8, Ink, circle);
        Tile(reticle.rectTransform, "Dot", 0, 0, 4, 4, Color.white, circle);
        for (int s = -1; s <= 1; s += 2)
            Tile(reticle.rectTransform, "Sight wing", s * 13, 0, 7, 2, Ink);
        warning = Type(Tile(root, "Warning", 0, -224, 308, 46, Ink, cut).rectTransform, "", 0, 0, 290, 20, Gold);
        warning.transform.parent.gameObject.SetActive(false);
        result = Tile(root, "Round end", 0, 0, 690, 190, Ink, cut).rectTransform;
        Tile(result, "Ribbon", 0, 87, 514, 4, Gold);
        resultLabel = Type(result, "", 0, 12, 642, 87, Gold, FontStyle.BoldAndItalic);
        resultHint = Type(result, "", 0, -57, 573, 21, Soft);
        result.gameObject.SetActive(false);
        selection = Tile(root, "Draft", 0, -44, 1120, 542, Ink, cut).rectTransform;
        prompt = Type(selection, "", 0, 213, 912, 29, Color.white);
        clock = Type(selection, "", 0, 166, 1040, 21, Soft);
        timer = Meter(Tile(selection, "Countdown", 0, 135, 962, 4, Slate).rectTransform, Gold);
        for (int i = 0; i < 3; i++)
        {
            frames[i] = Tile(selection, "Offer", (i - 1) * 334, -66, 315, 349, Slate, cut);
            cards[i] = Tile(frames[i].rectTransform, "Card", 0, 0, 309, 343, new Color32(10, 15, 30, 255), cut);
            var card = cards[i].rectTransform;
            grades[i] = Type(card, "", 0, 143, 270, 15, Soft);
            icons[i] = Tile(card, "Illustration", 0, 54, 138, 138, Color.white);
            titles[i] = Type(card, "", 0, -41, 290, 23, Color.white);
            descs[i] = Type(card, "", 0, -86, 276, 17, Soft, FontStyle.Normal);
            buttons[i] = Tile(card, "Select", 0, -137, 260, 37, Slate, cut);
            actions[i] = Type(buttons[i].rectTransform, "", 0, 0, 250, 18, Ink);
        }
        selection.gameObject.SetActive(false);
    }

    void Start() => ViewRole();

    void ViewRole()
    {
        if (viewingPc == showPc) return;
        viewingPc = showPc;
        pcController?.GetComponent<ArenaCharacterFactory>()?.SetFirstPerson(showPc);
        vrCombat?.GetComponent<ArenaCharacterFactory>()?.SetFirstPerson(!showPc, QuestConnectionPanel.Instance != null);
        if (networkSession && networkSession.IsNetworkLive) return;
        if (!eye || !pcController || !vrCombat) return;
        eye.nearClipPlane = .065f;
        if (!showPc)
        {
            eye.transform.SetParent(vrCombat.transform, false);
            eye.transform.SetLocalPositionAndRotation(new Vector3(0, 1.65f, 0), Quaternion.identity);
        }
        else
        {
            eye.transform.SetParent(pcController.transform, false);
            eye.transform.SetLocalPositionAndRotation(new Vector3(0, .785f, 0), Quaternion.identity);
        }
    }

    void LateUpdate()
    {
        if ((!networkSession || !networkSession.IsNetworkLive) && !showPc && eye && vrCombat && XRSettings.isDeviceActive)
        {
            Transform head = vrCombat.transform.Find("Head");
            if (head) eye.transform.SetLocalPositionAndRotation(head.localPosition, head.localRotation);
        }
    }

    void RefreshOwnedItemSlots()
    {
        for (int side = 0; side < 2; side++)
        {
            var list = side == 0 ? pcOwnedItems : vrOwnedItems;
            for (int i = 0; i < Mathf.Min(itemSlotsPerPlayer, list.Count); i++)
            {
                var icon = slots[side, i];
                icon.sprite = gear[(int)list[i]];
                icon.color = Color.white;
                icon.transform.parent.parent.GetComponent<Image>().color = BattleItemCatalog.Find(list[i]).special ? Gold : side == 0 ? Ice : Fire;
            }
        }
    }

    void RefreshRoundPips()
    {
        for (int i = 0; i < 3; i++)
        {
            pcRoundPips[i].color = i < pcRounds ? Ice : Slate;
            vrRoundPips[i].color = i < vrRounds ? Fire : Slate;
        }
        round.text = "ROUND  " + Mathf.Clamp(pcRounds + vrRounds + (roundEnded ? 0 : 1), 1, 5).ToString("00");
    }

    void Present()
    {
        ViewRole();
        float hp = showPc ? pcHealth.CurrentHealth : vrHealth.CurrentHealth;
        if (hp < previousHp) hurt = .106f;
        previousHp = hp;
        hurt = Mathf.MoveTowards(hurt, 0, Time.deltaTime * .46f);
        damage.color = new Color(1, .28f, .06f, hurt);
        float charge = showPc ? pcController.DashCooldownReady : vrCombat.AttackCooldownReady;
        if (charge < previousCharge - .25f) pulse = 1;
        pulse = Mathf.MoveTowards(pulse, 0, Time.deltaTime * 4.5f);
        previousCharge = charge;
        reticle.rectTransform.localScale = Vector3.one * (1 + pulse * .68f);
        var ability = showPc ? dashFill : attackFill;
        ability.color = Color.Lerp(showPc ? Ice : Fire, Color.white, pulse);
        reticle.gameObject.SetActive(!roundEnded);
        dashFill.transform.parent.parent.gameObject.SetActive(!roundEnded && showPc);
        attackFill.transform.parent.parent.gameObject.SetActive(!roundEnded && !showPc);
        var dir = networkSession && networkSession.IsNetworkLive ? networkSession.WarningDirection : vrCombat.WarningDirection;
        bool warn = !roundEnded && showPc && pcOwnedItems.Contains(BattleItemId.PcWarningSensor) && !string.IsNullOrEmpty(dir);
        warning.transform.parent.gameObject.SetActive(warn);
        if (warn) warning.text = "투사체 접근   /   " + dir;
        if (!roundEnded) return;
        float age = Time.time - endedAt;
        bool draft = !matchComplete && itemChoicePending && age >= 1.35f;
        result.gameObject.SetActive(!draft);
        selection.gameObject.SetActive(draft);
        if (!draft)
        {
            result.localScale = Vector3.one * Mathf.Lerp(1.15f, 1, Mathf.SmoothStep(0, 1, age / .26f));
            return;
        }
        bool mine = showPc == loserIsPc;
        selection.localScale = Vector3.one * Mathf.Lerp(.96f, 1, Mathf.SmoothStep(0, 1, (age - 1.35f) / .23f));
        float left = Mathf.Max(0, itemChoiceDeadline - Time.time);
        prompt.text = itemWasChosen ? (mine ? "선택 완료   /   " : "상대 선택   /   ") + lastItemChoice :
            (loserIsPc ? "VECTOR" : "BASTION") + (mine ? "   /   강화 선택" : "   /   상대가 선택 중");
        string hint = mine ? (showPc ? "카드를 클릭해 선택" : "카드를 가리켜 핀치 / 스틱과 트리거") :
            (!networkSession || !networkSession.IsNetworkLive) && !XRSettings.isDeviceActive ? "F1 키로 선택할 플레이어 시점 전환" : "상대의 선택을 기다리는 중";
        clock.text = itemWasChosen ? $"다음 라운드까지   {Mathf.Max(0, nextRoundAt - Time.time):0.0}초" : hint + $"     {left:0.0}초";
        timer.rectTransform.anchorMax = new(itemWasChosen ? 0 : left / 30, 1);
        for (int i = 0; i < 3; i++)
        {
            frames[i].gameObject.SetActive(i < itemChoices.Count);
            if (i >= itemChoices.Count) continue;
            var item = itemChoices[i];
            bool hover = mine && showPc && Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(frames[i].rectTransform, Mouse.current.position.ReadValue());
            bool chosen = itemWasChosen && lastItemChoice == item.title;
            bool focus = itemWasChosen ? chosen : mine && (hover || (!showPc && vrChoiceIndex == i));
            Color accent = item.special ? Gold : loserIsPc ? Ice : Fire;
            frames[i].color = focus ? accent : Slate;
            frames[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(frames[i].rectTransform.localScale.x, focus ? 1.035f : 1, Time.deltaTime * 16);
            grades[i].text = item.special ? "S P E C I A L" : "S T A N D A R D";
            grades[i].color = accent;
            icons[i].sprite = gear[(int)item.id];
            titles[i].text = item.title;
            descs[i].text = item.description;
            buttons[i].color = focus ? accent : Slate;
            actions[i].color = focus ? Ink : Soft;
            actions[i].text = chosen ? "선택 완료" : itemWasChosen ? "-" : mine ? "선택" : "후보  0" + (i + 1);
            if (hover && !itemWasChosen && Mouse.current.leftButton.wasPressedThisFrame) ChooseItem(item);
        }
    }

    void OnDestroy()
    {
        if (root) Destroy(root.gameObject);
        if (vrHudMaterial) Destroy(vrHudMaterial);
        foreach (var s in generated) Destroy(s);
        if (shapes) Destroy(shapes);
    }
}
