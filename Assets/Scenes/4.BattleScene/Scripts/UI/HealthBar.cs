using TMPro;
using UnityEngine;

public class HealthBar : MonoBehaviour
{
    public TextMeshProUGUI hpText;
    [SerializeField] private GameObject[] healthBlocks;

    public void Start()
    {
        PlayerManager.instance.hpBar = this;
    }

    public void UpdateHPBar(int current, int max)
    {
        hpText.text = $"{current}/{max}";
        // 조금이라도 남아 있으면 한 칸은 보인다.
        int on = max <= 0 ? 0 : Mathf.CeilToInt((float)current / max * healthBlocks.Length);
        for (int i = 0; i < healthBlocks.Length; i++) healthBlocks[i].SetActive(i < on);
    }
}
