using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class RunResultUI : MonoBehaviour
{
    [Header("場景中的結算 UI")]
    public GameObject resultPanel;
    public TMP_Text titleText;
    public TMP_Text reasonText;

    [Header("結算文字")]
    [Tooltip("勝利時顯示的標題。")]
    public string victoryTitle = "挑戰成功";
    [Tooltip("勝利時顯示的說明。")]
    public string victoryMessage = "成功擊敗 Boss";
    [Tooltip("失敗時顯示的標題。")]
    public string defeatTitle = "挑戰失敗";
    [Tooltip("玩家死亡時顯示的失敗原因。")]
    public string playerDeathMessage = "失敗原因：角色死亡";
    [Tooltip("限時擊殺關倒數結束時顯示的失敗原因。")]
    public string killStageTimeoutMessage = "失敗原因：限時擊殺超時";
    [Tooltip("Boss 關倒數結束時顯示的失敗原因。")]
    public string bossTimeoutMessage = "失敗原因：Boss 討伐超時";

    private void Awake()
    {
        // 遊戲開始時隱藏結算面板。
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    // 保留 GameManager 原本呼叫的入口。
    public static void Show(DefeatReason reason)
    {
        RunResultUI ui =
            Object.FindAnyObjectByType<RunResultUI>();

        if (ui == null)
        {
            Debug.LogError(
                "找不到 RunResultUI，請將腳本掛在啟用中的 Canvas_RunResult。"
            );
            return;
        }

        ui.ShowResult(reason);
    }

    public static void ShowVictory()
    {
        RunResultUI ui = Object.FindAnyObjectByType<RunResultUI>();
        if (ui == null) { Debug.LogError("RunResultUI missing."); return; }
        ui.ShowResult(DefeatReason.None);
        if (ui.titleText != null) ui.titleText.text = ui.victoryTitle;
        if (ui.reasonText != null) ui.reasonText.text = ui.victoryMessage;
    }
    private void ShowResult(DefeatReason reason)
    {
        if (resultPanel == null)
        {
            Debug.LogError("RunResultUI 尚未指定 Result Panel。");
            return;
        }

        // 關閉可能遮住結算畫面的其他面板。
        foreach (UpgradeManager manager in
            Object.FindObjectsByType<UpgradeManager>())
        {
            if (manager.upgradePanel != null)
            {
                manager.upgradePanel.SetActive(false);
            }
        }

        foreach (PauseManager manager in
            Object.FindObjectsByType<PauseManager>())
        {
            if (manager.pausePanel != null)
            {
                manager.pausePanel.SetActive(false);
            }
        }

        foreach (PlayerStatsPanel controller in
            Object.FindObjectsByType<PlayerStatsPanel>())
        {
            controller.ClosePanel();
        }

        if (titleText != null)
        {
            titleText.text = defeatTitle;
        }

        if (reasonText != null)
        {
            reasonText.text =
                reason == DefeatReason.KillStageTimeout ? killStageTimeoutMessage :
                reason == DefeatReason.PlayerDeath
                ? playerDeathMessage
                : bossTimeoutMessage;
        }

        resultPanel.SetActive(true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    // 給「重新開始」按鈕呼叫。
    public void OnRestartClicked()
    {
        GameManager.RestartCurrentScene();
    }

    // 給「回到主畫面」按鈕呼叫。
    public void OnMainMenuClicked()
    {
        GameManager.GoToMainMenu();
    }
}
