using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatIconManager : MonoBehaviour
{
    private static StatIconManager _instance;
    public static StatIconManager Instance => _instance ? _instance : _instance = FindObjectOfType<StatIconManager>();

    [Header("효과 스프라이트")]
    [SerializeField] private Sprite attackIcon;
    [SerializeField] private Sprite defenseIcon;
    [SerializeField] private Sprite costIcon;
    [SerializeField] private Sprite healthIcon;
    [SerializeField] private Sprite evasionIcon;

    // 전투 씬에서는 GameManager, EnemyTurnManager와 같은 오브젝트에 붙어 있다.
    // 씬을 넘겨 유지하면 그 관리자들까지 남아 적이 한 턴에 두 번 행동하므로, 씬마다 자기 것을 쓴다.
    private void Awake() => _instance = this;

    public Sprite GetIcon(StatType stat)
    {
        switch (stat)
        {
            case StatType.Attack:  return attackIcon;
            case StatType.Defense: return defenseIcon;
            case StatType.Cost:    return costIcon;
            case StatType.Health:  return healthIcon;
            case StatType.Evasion: return evasionIcon;
            default:
                Debug.LogWarning($"StatIconManager: Unknown StatType = {stat}");
                return null;
        }
    }
}
