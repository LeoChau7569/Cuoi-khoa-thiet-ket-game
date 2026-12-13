using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [Header("Máu Gốc (Chỉnh trên Inspector)")]
    [SerializeField] private float maxHp = 100f;
    [SerializeField] private Image hpFillBar;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private GameObject gameOverPanel;

    private float baseMaxHp;
    private float currentHp;
    private float invulnerableTimer;
    [Tooltip("Thời gian bất tử sau khi trúng đòn (trước đây 0.3s: bị cả bầy quái rút máu quá nhanh)")]
    [SerializeField] private float invulnerabilityDuration = 0.6f;
    private bool hasEndedRun = false;

    public float CurrentHp => currentHp;
    public float MaxHp => maxHp;
    public float BaseMaxHp => baseMaxHp;

    private void Awake()
    {
        Instance = this;
        baseMaxHp = maxHp;
        hasEndedRun = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        // Nguồn duy nhất cộng Max HP mua bằng vàng (không cộng trùng ở chỗ khác)
        float upgradedBonusHp = PlayerProgressStore.UpgradeHpLevel * PlayerProgressStore.HpPerLevel;
        maxHp = baseMaxHp + upgradedBonusHp + CharacterCatalog.Selected.bonusHp;
        currentHp = maxHp;

        UpdateHealthUI();
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        if (invulnerableTimer > 0f)
            invulnerableTimer -= Time.deltaTime;
    }

    public void Heal(float amount)
    {
        if (amount > 0f)
        {
            currentHp = Mathf.Min(maxHp, currentHp + amount);
            AudioManager.Instance?.PlayPlayerHeal();
            if (amount >= 5f) GameFeel.OnHeal(transform.position);
        }
        UpdateHealthUI();
    }

    /// <summary>Hồi máu không phát âm thanh (dùng cho hồi phục theo thời gian).</summary>
    public void HealSilent(float amount)
    {
        if (amount <= 0f || hasEndedRun || currentHp <= 0f) return;
        currentHp = Mathf.Min(maxHp, currentHp + amount);
        UpdateHealthUI();
    }

    /// <summary>Giảm Máu tối đa (thẻ Pháo Thủy Tinh). Không bao giờ thấp hơn minMaxHp.</summary>
    public void ReduceMaxHp(float amount, float minMaxHp = 40f)
    {
        if (amount <= 0f) return;
        maxHp = Mathf.Max(minMaxHp, maxHp - amount);
        currentHp = Mathf.Min(currentHp, maxHp);
        UpdateHealthUI();
    }

    public void AddMaxHp(float amount, bool healAddedAmount = true)
    {
        if (amount <= 0f) return;
        maxHp += amount;
        if (healAddedAmount)
            currentHp = Mathf.Min(maxHp, currentHp + amount);
        else
            currentHp = Mathf.Min(maxHp, currentHp);
        UpdateHealthUI();
    }

    public void TakeDamage(float amount)
    {
        if (invulnerableTimer > 0f || hasEndedRun) return;

        if (PlayerStats.Instance != null) amount *= PlayerStats.Instance.damageTakenMultiplier;
        currentHp -= amount;
        AudioManager.Instance?.PlayPlayerHurt();
        invulnerableTimer = invulnerabilityDuration;
        GameFeel.OnPlayerHit(transform, invulnerabilityDuration, amount);
        UpdateHealthUI();

        if (currentHp <= 0f)
        {
            currentHp = 0f;
            Die();
        }
    }

    /// <summary>Ẩn thanh máu cũ ở góc dưới (HUD mới đã có thanh máu góc trên trái).</summary>
    public void HideLegacyHealthBar()
    {
        if (hpFillBar != null)
        {
            Transform bg = hpFillBar.transform.parent;
            if (bg != null && bg.GetComponent<Canvas>() == null) bg.gameObject.SetActive(false);
            else hpFillBar.gameObject.SetActive(false);
        }
        if (hpText != null) hpText.gameObject.SetActive(false);
    }

    private void UpdateHealthUI()
    {
        if (hpFillBar != null)
            hpFillBar.fillAmount = currentHp / Mathf.Max(1f, maxHp);

        if (hpText != null)
            hpText.text = $"{Mathf.CeilToInt(currentHp)} / {Mathf.CeilToInt(maxHp)}";
    }

    public void TriggerVictory()
    {
        if (hasEndedRun) return;
        hasEndedRun = true;

        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.RequestPause(PauseReason.Victory);
        else
            Time.timeScale = 0f;

        AudioManager.Instance?.PlayVictory();
        ShowPixelEndScreen(true);
    }

    private void Die()
    {
        if (hasEndedRun) return;
        hasEndedRun = true;

        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.RequestPause(PauseReason.GameOver);
        else
            Time.timeScale = 0f;

        AudioManager.Instance?.PlayGameOver();
        ShowPixelEndScreen(false);
    }

    private void ShowPixelEndScreen(bool isVictory)
    {
        var es = UnityEngine.EventSystems.EventSystem.current ?? FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es != null) es.enabled = true;

        int reachedLv = LevelSystem.Instance != null ? LevelSystem.Instance.CurrentLevel : 1;
        int chestItems = ChestSystem.Instance != null ? ChestSystem.Instance.collectedChestCounts.Count : 0;

        int selectedMins = PlayerProgressStore.SelectedRunDurationMinutes;
        float progress = GameTimer.Instance != null ? Mathf.Clamp01(GameTimer.Instance.Progress) : 1f;
        float survivedMinutes = isVictory ? selectedMins : (selectedMins * progress);

        float rawGold = (survivedMinutes * 45f) + (reachedLv * 15f) + (chestItems * 30f) + (isVictory ? 250f : 30f);
        float timeBonusMult = 1f + (selectedMins - 3) * 0.08f;
        int baseGold = Mathf.RoundToInt(rawGold * timeBonusMult);

        string eqArcana = PlayerProgressStore.EquippedArcanaId;
        bool noArcanaBonus = string.IsNullOrEmpty(eqArcana) || !PlayerProgressStore.IsArcanaUnlocked(eqArcana);
        int finalGoldEarned = noArcanaBonus ? Mathf.RoundToInt(baseGold * 1.3f) : baseGold;
        PlayerProgressStore.Gold += finalGoldEarned;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // Tạo Canvas độc lập với sortingOrder = 5000 để luôn nhận click chuột, không bao giờ bị HUD hay Fade che
        GameObject endOverlay = new GameObject("PixelEndRun_Overlay", typeof(RectTransform));
        Canvas topCanvas = endOverlay.AddComponent<Canvas>();
        topCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        topCanvas.overrideSorting = true;
        topCanvas.sortingOrder = 5000;

        CanvasScaler scaler = endOverlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = endOverlay.AddComponent<GraphicRaycaster>();
        raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

        RectTransform oRt = endOverlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.offsetMin = Vector2.zero;
        oRt.offsetMax = Vector2.zero;

        Image bgRay = endOverlay.AddComponent<Image>();
        bgRay.color = new Color(0.02f, 0.03f, 0.06f, 0.86f);
        bgRay.raycastTarget = true;

        GameObject card = new GameObject("EndRun_Window", typeof(RectTransform));
        card.transform.SetParent(endOverlay.transform, false);
        card.transform.localScale = Vector3.one;
        card.GetComponent<RectTransform>().sizeDelta = new Vector2(600f, 600f);
        PixelArtUITheme.ApplyPanelFrame(card.AddComponent<Image>(), true);

        CreateEndText(card.transform, "Title", isVictory ? "VICTORY!" : "GAME OVER", 44f, FontStyles.Bold,
            isVictory ? PixelArtUITheme.GoldHighlight : new Color32(238, 66, 72, 255),
            new Vector2(0f, 245f), new Vector2(500f, 56f));

        GameObject statBox = new GameObject("SummaryBox", typeof(RectTransform));
        statBox.transform.SetParent(card.transform, false);
        RectTransform sbRt = statBox.GetComponent<RectTransform>();
        sbRt.anchoredPosition = new Vector2(0f, 120f);
        sbRt.sizeDelta = new Vector2(530f, 150f);
        PixelArtUITheme.ApplyPanelFrame(statBox.AddComponent<Image>(), false);

        string bonusTag = noArcanaBonus ? "  <color=#52E092>(+30% No-Arcana!)</color>" : "";
        string summary =
            $"Mốc thời gian:  <color=#FAC63A>{selectedMins} Phút (x{timeBonusMult:0.00} Vàng)</color>\n" +
            $"Cấp độ đạt được:  <color=#FAC63A>LV {reachedLv}</color>  •  Rương: <color=#3AD0FC>{chestItems}</color>\n" +
            $"Vàng nhận được:  <color=#FAC63A>+{finalGoldEarned:N0} G</color>{bonusTag}\n" +
            $"Tổng Vàng hiện có:  <color=#FFFFFF>{PlayerProgressStore.Gold:N0} G</color>";

        CreateEndText(statBox.transform, "Stats", summary, 16f, FontStyles.Bold,
            PixelArtUITheme.TextCream, Vector2.zero, new Vector2(500f, 140f));

        BuildRunReport(card.transform);

        Button retryBtn = CreateEndButton(card.transform, "RetryBtn", "CHƠI LẠI", PixelButtonStyle.EmeraldSuccess,
            new Vector2(-128f, -250f), new Vector2(226f, 54f), 20f);
        retryBtn.onClick.RemoveAllListeners();
        retryBtn.onClick.AddListener(() =>
        {
            Destroy(endOverlay);
            RestartGame();
        });

        Button menuBtn = CreateEndButton(card.transform, "MainMenuBtn", "VỀ MENU", PixelButtonStyle.GoldPrimary,
            new Vector2(128f, -250f), new Vector2(226f, 54f), 20f);
        menuBtn.onClick.RemoveAllListeners();
        menuBtn.onClick.AddListener(() =>
        {
            Destroy(endOverlay);
            ReturnToMainMenu();
        });
    }

    /// <summary>Bảng tổng kết trận: quái đã hạ, tổng sát thương, trùm, tiến hóa + dàn vũ khí cuối trận.</summary>
    private void BuildRunReport(Transform card)
    {
        GameObject box = new GameObject("RunReport", typeof(RectTransform));
        box.transform.SetParent(card, false);
        RectTransform rt = box.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, -70f);
        rt.sizeDelta = new Vector2(530f, 220f);
        PixelArtUITheme.ApplyPanelFrame(box.AddComponent<Image>(), false);

        string dmg = RunStats.Damage >= 1000000f ? $"{RunStats.Damage / 1000000f:0.0}M"
                   : RunStats.Damage >= 1000f ? $"{RunStats.Damage / 1000f:0.0}K" : $"{RunStats.Damage:0}";
        string txt =
            $"<color=#FAC63A>TRẬN ĐẤU</color>\n" +
            $"Quái đã hạ: <color=#FFFFFF>{RunStats.Kills:N0}</color>   •   Tổng sát thương: <color=#FF8A5C>{dmg}</color>\n" +
            $"Tinh anh: <color=#D58BFF>{RunStats.EliteKills}</color>   •   Trùm giữa trận: <color=#FF5C6A>{RunStats.MidBossKills}</color>   •   Tiến hóa: <color=#FFE066>{RunStats.Evolutions}</color>";
        CreateEndText(box.transform, "ReportText", txt, 15f, FontStyles.Bold, PixelArtUITheme.TextCream,
            new Vector2(0f, 52f), new Vector2(510f, 100f));

        // Dàn vũ khí cuối trận
        var icons = new System.Collections.Generic.List<(Sprite icon, string label, Color frame)>();
        if (WeaponManager.Instance != null)
            foreach (var w in WeaponManager.Instance.equippedWeapons)
                if (w != null && w.data != null)
                    icons.Add((ArtLookup.Try("Weapons", w.data.weaponId), "Lv" + w.currentLevel, new Color(1f, 0.85f, 0.4f)));
        if (SpecialWeaponManager.Instance != null)
            foreach (var a in SpecialWeaponManager.Instance.equipped)
                if (a != null && a.data != null)
                {
                    bool evo = SpecialWeaponManager.Instance.IsEvolved(a.data);
                    icons.Add((a.data.icon != null ? a.data.icon : ArtLookup.Try("SpecialWeapons", a.data.kind.ToString()),
                        evo ? "EVO" : "Lv" + a.level, evo ? new Color(1f, 0.84f, 0.3f) : a.data.color));
                }
        float slot = 58f, gap = 8f;
        float startX = -(icons.Count * slot + (icons.Count - 1) * gap) * 0.5f + slot * 0.5f;
        for (int i = 0; i < icons.Count; i++)
        {
            GameObject s = new GameObject("Weapon" + i, typeof(RectTransform));
            s.transform.SetParent(box.transform, false);
            RectTransform srt = s.GetComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(startX + i * (slot + gap), -40f);
            srt.sizeDelta = new Vector2(slot, slot);
            Image frame = s.AddComponent<Image>();
            frame.color = icons[i].frame;
            GameObject ic = new GameObject("Icon", typeof(RectTransform));
            ic.transform.SetParent(s.transform, false);
            RectTransform irt = ic.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3f, 3f); irt.offsetMax = new Vector2(-3f, -3f);
            Image bg = ic.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.13f, 1f);
            if (icons[i].icon != null)
            {
                GameObject spr = new GameObject("Sprite", typeof(RectTransform));
                spr.transform.SetParent(ic.transform, false);
                RectTransform sr = spr.GetComponent<RectTransform>();
                sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one;
                sr.offsetMin = new Vector2(4f, 4f); sr.offsetMax = new Vector2(-4f, -4f);
                Image im = spr.AddComponent<Image>();
                im.sprite = icons[i].icon; im.preserveAspect = true; im.raycastTarget = false;
            }
            CreateEndText(s.transform, "Lv", icons[i].label, 13f, FontStyles.Bold, Color.white,
                new Vector2(0f, -slot * 0.5f - 10f), new Vector2(slot + 10f, 18f));
        }
    }

    private TextMeshProUGUI CreateEndText(Transform parent, string name, string content, float size, FontStyles style, Color color, Vector2 pos, Vector2 boxSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = content;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false; // Không cho chữ chặn tia click của nút
        tmp.outlineWidth = 0.24f;
        tmp.outlineColor = Color.black;
        return tmp;
    }

    private Button CreateEndButton(Transform parent, string name, string label, PixelButtonStyle style, Vector2 pos, Vector2 size, float fontSize)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.raycastTarget = true;

        Button btn = btnObj.AddComponent<Button>();
        btn.interactable = true;
        CreateEndText(btnObj.transform, "Label", label, fontSize, FontStyles.Bold, Color.white, Vector2.zero, size);
        PixelArtUITheme.ApplyPixelButton(btn, style, fontSize);
        return btn;
    }

    private void PrepareSceneExitCleanly()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (GamePauseManager.Instance != null)
            GamePauseManager.Instance.ClearAllPauses();
        EnemyController.ResetStaticState();
    }

    public void ReturnToMainMenu()
    {
        PrepareSceneExitCleanly();
        AudioManager.Instance?.PlayConfirm();
        // LoadScene trực tiếp để không bao giờ bị kẹt coroutine Fade của SceneTransitionManager
        SafeSceneLoader.Load("MainMenu");
    }

    public void RestartGame()
    {
        PrepareSceneExitCleanly();
        AudioManager.Instance?.PlayConfirm();
        SafeSceneLoader.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}