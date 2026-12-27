using UnityEngine;

/// <summary>
/// SPE_002 긴급 정리(EMERGENCY CLEANUP): 손에 있는 카드를 모두 버리고 3장을 새로 뽑는다. 방어력을 내준다.
/// </summary>
[CreateAssetMenu(fileName = "SPE_002", menuName = "Create Card Data/Special Card Data/Emergency Cleanup")]
public class EmergencyCleanupCardObject : CardObject, ISpecialCardEffect
{
    public override string PositiveName => Loc.T("새로 뽑기");

    public void ApplyEffect(PlayerManager player)
    {
        player.DiscardHandAndRedraw(positiveStatValue);
    }
}
