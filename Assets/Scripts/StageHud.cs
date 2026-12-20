using UnityEngine;
using UnityEngine.UI;

public class StageHud : MonoBehaviour
{
    [SerializeField] private Text timeLabel;
    [SerializeField] private Text sizeLabel;
    [SerializeField] private Text objectiveLabel;
    [SerializeField] private Text formLabel;
    [SerializeField] private Text controlsLabel;
    [SerializeField] private Text messageLabel;

    private Font koreanFont;
    private const string Controls = "WASD / 방향키 이동     Space 점프 (-2)     F 공격     R 재시작";

    private void Awake()
    {
        koreanFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial Unicode MS", "Arial" }, 22);
        if (koreanFont == null)
            return;

        foreach (Text label in GetComponentsInChildren<Text>(true))
            label.font = koreanFont;
    }

    public void Refresh(float remaining, Player player, bool hasObjective, int collectedStars, int requiredStars,
        bool started, string result)
    {
        timeLabel.text = $"남은 시간  {Mathf.CeilToInt(remaining)}초";
        sizeLabel.text = $"현재 크기  {player.Size}";
        RefreshObjective(hasObjective, collectedStars, requiredStars);
        formLabel.text = player.IsSnowball ? "현재 형태  눈덩이" : "현재 형태  돌";
        controlsLabel.text = player.IsInvulnerable && result == null ? Controls + "     무적" : Controls;
        messageLabel.text = result != null ? $"{result}\nR 키로 다시 시작" : "조작을 시작하면 시간이 흐릅니다";
        messageLabel.transform.parent.gameObject.SetActive(!started || result != null);
    }

    public void RefreshObjective(bool hasObjective, int collectedStars, int requiredStars)
    {
        if (objectiveLabel != null)
            objectiveLabel.text = hasObjective ? $"별 획득  {collectedStars}/{requiredStars}" : "";
    }

    private void OnDestroy()
    {
        if (koreanFont != null)
            Destroy(koreanFont);
    }
}
