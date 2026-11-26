using UnityEngine;

public class RifleAugments : MonoBehaviour
{
    [Header("雙線火力測試")]
    [Tooltip("是否啟用雙線火力；正常流程由關間獎勵選擇啟用。")]
    public bool dualFireEnabled = false;
    [Tooltip("雙線火力每顆子彈相對於基礎傷害的倍率。")]
    [Min(0f)] public float dualFireDamageMultiplier = 0.7f;
    [Tooltip("左右槍口的水平間距。")]
    [Min(0f)] public float dualFireSeparation = 0.5f;

    [Header("雙槍槍口與交錯時間")]
    [Tooltip("左側槍口位置；未指定時使用武器預設射擊點。")]
    public Transform leftFirePoint;
    [Tooltip("右側槍口位置；未指定時使用武器預設射擊點。")]
    public Transform rightFirePoint;
    [Tooltip("兩側槍口開火間隔相對於攻擊間隔的比例。")]
    [Range(0f, 0.95f)] public float dualFireDelayFraction = 0.2f;


    [Header("火力升溫測試")]
    [Tooltip("是否啟用連續射擊升溫效果；正常流程由關間獎勵選擇啟用。")]
    public bool heatEnabled = false;
    [Tooltip("未過熱時可獲得的最高攻擊速度加成。")]
    [Min(0f)] public float heatMaxAttackSpeedBonus = 0.4f;
    [Tooltip("持續射擊多久後會達到過熱。")]
    [Min(0.1f)] public float heatSecondsToOverheat = 8f;
    [Tooltip("過熱後完全冷卻所需時間。")]
    [Min(0f)] public float heatCooldownSeconds = 2f;
    [Tooltip("沒有目標時的自然降溫時間。")]
    [Min(0.1f)] public float heatIdleCooldownSeconds = 4f;
    [Tooltip("用來顯示升溫顏色的武器 Renderer；目前沒有武器模型時可留空。")]
    public Renderer heatRenderer;
    [Tooltip("完全冷卻時套用到武器 Renderer 的顏色。")]
    public Color heatColdColor = Color.white;
    [Tooltip("達到過熱時套用到武器 Renderer 的顏色。")]
    public Color heatHotColor = Color.red;
    [Tooltip("執行期間的即時熱度，0 為冷卻、1 為過熱。")]
    [Range(0f, 1f)] public float currentHeat;
    [Tooltip("執行期間的過熱狀態。")]
    public bool isOverheated;
    private float cooldownRemaining;
    private MaterialPropertyBlock heatProperties;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Header("獵殺超頻測試")]
    [Tooltip("是否啟用擊殺後短暫增加攻擊速度；正常流程由關間獎勵選擇啟用。")]
    public bool killOverdriveEnabled = false;
    [Tooltip("擊殺後增加的攻擊速度比例。")]
    [Min(0f)] public float killOverdriveAttackSpeedBonus = 0.3f;
    [Tooltip("擊殺後攻擊速度加成持續時間，單位為秒。")]
    [Min(0f)] public float killOverdriveDuration = 3f;
    private float overdriveRemaining;
    public float OverdriveBonus => killOverdriveEnabled && overdriveRemaining > 0f ? Mathf.Max(0f, killOverdriveAttackSpeedBonus) : 0f;

    [Header("追擊標記測試")]
    [Tooltip("是否啟用同一目標的連續命中增傷；正常流程由關間獎勵選擇啟用。")]
    public bool trackingMarkEnabled = false;
    [Tooltip("每次命中同一目標時，下一次攻擊增加的傷害比例。")]
    [Min(0f)] public float trackingMarkBonusPerHit = 0.05f;
    [Tooltip("連續命中同一目標可累積的最高傷害比例。")]
    [Min(0f)] public float trackingMarkMaxBonus = 0.3f;
    private EnemyHealth markedEnemy;
    private float trackingMarkBonus;

    public float RegisterMarkedHit(EnemyHealth enemy)
    {
        if (!trackingMarkEnabled || enemy == null) { markedEnemy = null; trackingMarkBonus = 0f; return 1f; }
        if (markedEnemy != enemy) { markedEnemy = enemy; trackingMarkBonus = 0f; }
        float multiplier = 1f + trackingMarkBonus;
        trackingMarkBonus = Mathf.Min(Mathf.Max(0f, trackingMarkMaxBonus), trackingMarkBonus + Mathf.Max(0f, trackingMarkBonusPerHit));
        return multiplier;
    }
    public void NotifyEnemyKilled()
    {
        if (killOverdriveEnabled && !GameManager.IsGameOver && !StageController.IsIntermission)
            overdriveRemaining = Mathf.Max(0f, killOverdriveDuration);
    }

    public void TickOverdrive()
    {
        if (!killOverdriveEnabled) overdriveRemaining = 0f;
        else overdriveRemaining = Mathf.Max(0f, overdriveRemaining - Time.deltaTime);
    }
    public void UpdateHeat(bool hasTarget)
    {
        if (!heatEnabled)
        {
            currentHeat = 0f;
            isOverheated = false;
            cooldownRemaining = 0f;
            UpdateHeatColor();
            return;
        }
        if (isOverheated)
        {
            cooldownRemaining -= Time.deltaTime;
            currentHeat = heatCooldownSeconds > 0f ? Mathf.Clamp01(cooldownRemaining / heatCooldownSeconds) : 0f;
            if (cooldownRemaining <= 0f)
            {
                isOverheated = false;
                currentHeat = 0f;
            }
        }
        else if (hasTarget)
        {
            currentHeat = Mathf.Clamp01(currentHeat + Time.deltaTime / Mathf.Max(0.1f, heatSecondsToOverheat));
            if (currentHeat >= 1f)
            {
                isOverheated = true;
                cooldownRemaining = Mathf.Max(0f, heatCooldownSeconds);

            }
        }
        else
        {
            currentHeat = Mathf.Clamp01(currentHeat - Time.deltaTime / Mathf.Max(0.1f, heatIdleCooldownSeconds));
        }
        UpdateHeatColor();
    }

    private void UpdateHeatColor()
    {
        if (heatRenderer == null) return;
        if (heatProperties == null) heatProperties = new MaterialPropertyBlock();
        heatRenderer.GetPropertyBlock(heatProperties);
        Color color = Color.Lerp(heatColdColor, heatHotColor, currentHeat);
        heatProperties.SetColor(BaseColorId, color);
        heatProperties.SetColor(ColorId, color);
        heatRenderer.SetPropertyBlock(heatProperties);
    }

}
