using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHPControl : MonoBehaviour
{
    public TextMeshProUGUI hpText;
    [SerializeField] private Image fill;

    public void UpdateHPBar(int current, int max)
    {
        hpText.text = $"{current} / {max}";
        // 조금이라도 남아 있으면 바가 보이게 한다.
        fill.fillAmount = max <= 0 || current <= 0 ? 0 : Mathf.Max(.02f, (float)current / max);
    }
}
