using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class PlayerStatsPanel : MonoBehaviour
{

    [Header("角色面板")]
    [Tooltip("Canvas_PlayerHUD 底下的 CharacterPanel")]
    public GameObject statsPanel;


    [Header("玩家資料")]
    [Tooltip("玩家物件上的 PlayerStats")]
    public PlayerStats playerStats;
    [Tooltip("玩家物件上的 PlayerLevel")]
    public PlayerLevel playerLevel;


    [Header("面板文字")]
    [Tooltip("CharacterPanel 底下的 LuckLevel")]
    public TMP_Text luckText;
    [Tooltip("CharacterPanel 底下的 Character Information 1")]
    public TMP_Text leftStatsText;
    [Tooltip("CharacterPanel 底下的 Character Information 2")]
    public TMP_Text rightStatsText;


    [Header("更新設定")]
    [Tooltip("角色面板開啟時，是否持續即時更新角色數值")]
    public bool updateWhileOpen = true;
    [Header("鍵盤查看設定")]
    [Tooltip("按住此按鍵時顯示角色面板，放開後關閉")]
    public KeyCode holdToShowKey = KeyCode.Tab;
    [Tooltip("是否啟用鍵盤按住查看")]
    public bool enableKeyboardHold = true;

    private bool panelOpen;
    private bool restorePause;
    private PauseManager pauseManager;
    private UpgradeManager upgradeManager;
    private GameObject backdrop;
    private GameObject panelOverlay;
    private RawImage backdropImage;
    private Texture2D capturedBackground;
    private Material blurMaterial;
    private Coroutine captureRoutine;

    //之後 PauseManager 可以使用這個屬性，
    //判斷角色面板目前是否開啟。
    public bool IsPanelOpen
    {
        get
        {
            return panelOpen;
        }
    }

    private void HandleKeyboardHold()
    {
        if (!enableKeyboardHold)
        {
            return;
        }

        //按下設定的按鍵時，開啟角色面板
        if (Input.GetKeyDown(holdToShowKey))
        {
            OpenPanel();
        }

        //放開設定的按鍵時，關閉角色面板
        if (Input.GetKeyUp(holdToShowKey))
        {
            ClosePanel();
        }
    }

    private void Start()
    {
        //遊戲開始時預設關閉角色面板
        if (statsPanel != null)
        {
            statsPanel.SetActive(false);
        }

        //先檢查必要欄位是否已設定
        ValidateReferences();
        pauseManager = Object.FindAnyObjectByType<PauseManager>();
        upgradeManager = Object.FindAnyObjectByType<UpgradeManager>();
        SetupOverlay();
    }


    private void Update()
    {
        if (GameManager.IsGameOver)
        {
            ClosePanel();
            return;
        }

        HandleKeyboardHold();

        //角色面板未開啟時，不需要刷新
        if (!IsPanelOpen)
        {
            return;
        }

        //允許即時更新時，持續刷新面板數值
        if (updateWhileOpen)
        {
            RefreshStatsUI();
        }
    }

    //給中央 Character Information Button 使用
    public void TogglePanel()
    {
        // 本局結束後，不再執行遊戲操作。
        if (GameManager.IsGameOver)
        {
            return;
        }

        if (statsPanel == null)
        {
            Debug.LogError(
                "PlayerStatsPanel 尚未指定 Stats Panel。"
            );

            return;
        }

        if (panelOpen) ClosePanel();
        else OpenPanel();
    }


    //給面板內關閉按鈕，或之後 PauseManager 使用
    public void ClosePanel()
    {
        if (!panelOpen) return;
        panelOpen = false;
        if (captureRoutine != null) { StopCoroutine(captureRoutine); captureRoutine = null; }
        if (statsPanel != null) statsPanel.SetActive(false);
        if (backdrop != null) backdrop.SetActive(false);
        if (backdropImage != null) backdropImage.texture = null;
        if (capturedBackground != null) { Destroy(capturedBackground); capturedBackground = null; }
        if (restorePause && pauseManager != null) pauseManager.RestorePauseAfterStats();
        restorePause = false;
    }


    //必要時可由其他系統直接開啟
    public void OpenPanel()
    {
        // 本局結束後，不再執行遊戲操作。
        if (GameManager.IsGameOver)
        {
            return;
        }

        if (statsPanel == null)
        {
            Debug.LogError(
                "PlayerStatsPanel 尚未指定 Stats Panel。"
            );

            return;
        }

        if (panelOpen) return;
        panelOpen = true;
        if (pauseManager == null) pauseManager = Object.FindAnyObjectByType<PauseManager>();
        if (upgradeManager == null) upgradeManager = Object.FindAnyObjectByType<UpgradeManager>();
        restorePause = pauseManager != null && pauseManager.HidePauseForStats();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        RefreshStatsUI();
        if (backdrop == null) SetupOverlay();
        if (backdropImage != null) { backdropImage.material = null; backdropImage.color = Color.clear; }
        if (backdrop != null) backdrop.SetActive(true);
        if (upgradeManager != null && upgradeManager.IsUpgradePanelOpen && backdropImage != null && blurMaterial != null)
            captureRoutine = StartCoroutine(CaptureBlurredBackground());
        else
            statsPanel.SetActive(true);
    }

    private void SetupOverlay()
    {
        if (statsPanel == null || backdrop != null) return;
        // 獨立的根 Canvas 確保角色面板位於全螢幕模糊遮罩之上。
        panelOverlay = new GameObject("Stats Panel Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas panelCanvas = panelOverlay.GetComponent<Canvas>();
        panelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        panelCanvas.sortingOrder = 100;
        CanvasScaler scaler = panelOverlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        // 底部資訊按鈕也放在遮罩上方，才能用同一個按鈕關閉面板。
        Transform infoButton = statsPanel.transform.parent != null ? statsPanel.transform.parent.Find("Character Information Button") : null;
        statsPanel.transform.SetParent(panelOverlay.transform, false);
        if (infoButton != null)
        {
            Canvas buttonCanvas = infoButton.GetComponent<Canvas>();
            if (buttonCanvas == null) buttonCanvas = infoButton.gameObject.AddComponent<Canvas>();
            buttonCanvas.overrideSorting = true;
            buttonCanvas.sortingOrder = 101;
            if (infoButton.GetComponent<GraphicRaycaster>() == null) infoButton.gameObject.AddComponent<GraphicRaycaster>();
        }

        backdrop = new GameObject("Stats Modal Backdrop", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(RawImage));
        Canvas canvas = backdrop.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99;
        RectTransform rect = backdrop.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        backdropImage = backdrop.GetComponent<RawImage>();
        backdropImage.color = Color.clear;
        backdropImage.raycastTarget = true;
        Shader shader = Resources.Load<Shader>("StatsBackgroundBlur");
        if (shader != null) blurMaterial = new Material(shader);
        else Debug.LogWarning("找不到角色面板背景模糊 Shader，將不顯示模糊效果。", this);
        backdrop.SetActive(false);
    }

    private IEnumerator CaptureBlurredBackground()
    {
        backdropImage.material = null;
        backdropImage.color = Color.clear;
        yield return new WaitForEndOfFrame();
        if (!panelOpen || GameManager.IsGameOver) { captureRoutine = null; yield break; }
        try
        {
            capturedBackground = ScreenCapture.CaptureScreenshotAsTexture();
            if (capturedBackground != null)
            {
                backdropImage.texture = capturedBackground;
                backdropImage.material = blurMaterial;
                backdropImage.color = Color.white;
            }
        }
        catch (System.Exception e) { Debug.LogWarning("背景模糊擷取失敗，仍顯示角色面板：" + e.Message, this); }
        statsPanel.SetActive(true);
        captureRoutine = null;
    }

    private void OnDestroy()
    {
        if (capturedBackground != null) Destroy(capturedBackground);
        if (blurMaterial != null) Destroy(blurMaterial);
        if (backdrop != null) Destroy(backdrop);
        if (panelOverlay != null) Destroy(panelOverlay);
    }
    public void RefreshStatsUI()
    {
        if (playerStats == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel 尚未指定 PlayerStats。"
            );

            return;
        }

        UpdateLuckText();
        UpdateLeftStatsText();
        UpdateRightStatsText();
    }

    //上方中央幸運資訊
    private void UpdateLuckText()
    {
        if (luckText == null)
        {
            return;
        }

        luckText.text =
            $"幸運等級：{playerStats.luckLevel}";
    }

    //左側角色資訊
    private void UpdateLeftStatsText()
    {
        if (leftStatsText == null)
        {
            return;
        }

        int currentLevel =
            playerLevel != null
            ? playerLevel.level
            : 1;

        leftStatsText.text =
            $"角色等級：Lv.{currentLevel}\n" +
            $"最大生命：{playerStats.FinalMaxHP}\n" +
            $"攻擊力：{playerStats.FinalDamage}\n" +
            $"攻擊速度：{playerStats.FinalAttackSpeed:0.00}\n" +
            $"攻擊距離：{playerStats.FinalAttackRange:0.00}";
    }

    //右側角色資訊
    private void UpdateRightStatsText()
    {
        if (rightStatsText == null)
        {
            return;
        }

        float finalArmor =
            Mathf.Max(
                playerStats.FinalArmor,
                0f
            );

        //與目前玩家受傷系統相同：
        //減傷率 = Armor / (50 + Armor)
        float damageReduction =
            finalArmor /
            (50f + finalArmor);

        rightStatsText.text =
            $"移動速度：{playerStats.FinalMoveSpeed:0.00}\n" +
            $"防禦：{finalArmor:0.##} (減傷 {damageReduction:P1})\n" +
            $"暴擊率：{playerStats.criticalRate:P1}\n" +
            $"暴擊傷害：{playerStats.FinalCriticalDamage:P0}\n" +
            $"吸血：{playerStats.lifeSteal:P1}";
    }


    private void ValidateReferences()
    {
        if (statsPanel == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel：尚未指定 CharacterPanel。"
            );
        }

        if (playerStats == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel：尚未指定 PlayerStats。"
            );
        }

        if (playerLevel == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel：尚未指定 PlayerLevel，" +
                "角色等級將暫時顯示為 Lv.1。"
            );
        }

        if (luckText == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel：尚未指定 LuckLevel 文字。"
            );
        }

        if (leftStatsText == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel：尚未指定左側角色資訊文字。"
            );
        }

        if (rightStatsText == null)
        {
            Debug.LogWarning(
                "PlayerStatsPanel：尚未指定右側角色資訊文字。"
            );
        }
    }
}
