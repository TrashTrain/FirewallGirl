using TMPro;
using UnityEngine;

public class HealthBar : MonoBehaviour
{
    public TextMeshProUGUI hpText;
    [SerializeField] private GameObject[] healthBlocks;

    public void Start()
    {
        PlayerManager.instance.hpBar = this;
        // 첫 턴의 갱신이 이 막대보다 먼저 끝나는 씬이 있다. 프리팹에 적힌 견본 수치가 남지 않게 바로 채운다.
        PlayerManager.instance.UpdateUI();
    }

    public void UpdateHPBar(int current, int max)
    {
        hpText.text = $"{current}/{max}";
        // 조금이라도 남아 있으면 한 칸은 보인다.
        int on = max <= 0 ? 0 : Mathf.CeilToInt((float)current / max * healthBlocks.Length);
        for (int i = 0; i < healthBlocks.Length; i++) healthBlocks[i].SetActive(i < on);
    }
}
