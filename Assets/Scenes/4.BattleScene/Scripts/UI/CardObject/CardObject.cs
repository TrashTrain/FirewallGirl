using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CardType
{
    None,
    Vaccine,
    Patch,
    Root,
    Special
}

[CreateAssetMenu(fileName = "CardData", menuName = "Create Card Data/CardData", order = int.MaxValue)]

public class CardObject : ScriptableObject
{
    public int cardIndex;
    public string cardName;
    public string cardNameEng;
    public Sprite cardImage;

    public StatType positiveStatType;
    public StatType negativeStatType;
    
    public CardType cardType = CardType.None; // 카드의 속성 (백신, 패치, 루트)
    public CardSkill skill; // 능력치 변화 말고 하는 일
    public AugmentRank rank; // 보상 등급. 커먼은 처음부터 가지고 있다.

    public int positiveStatValue;
    public int negativeStatValue;
    
    public int cost;
    public int coolTime = 0;
    
    [TextArea]
    public string summaryDescription;
    
    [TextArea]
    public string description;

    /// <summary>지금 언어로 보여 주는 이름과 설명.</summary>
    public string Name => Loc.T(cardName);
    public string Summary => Loc.T(summaryDescription);
    /// <summary>영문 이름을 함께 적는 상세 창의 제목.</summary>
    public string FullName => Loc.English ? Name : $"{cardNameEng}\n{Name}";

    /// <summary>조합하지 않고 누르는 즉시 발동하는 카드인가.</summary>
    public bool Instant => this is ISpecialCardEffect || skill >= CardSkill.Copy;

    /// <summary>오르는 수치의 이름. 능력치가 아닌 효과도 같은 칸에 적는다.</summary>
    public virtual string PositiveName => skill switch
    {
        CardSkill.Quarantine => Loc.T("검역"),
        CardSkill.QuarantineAll => Loc.T("전체 검역"),
        CardSkill.Detonate => Loc.T("검역 배율"),
        CardSkill.Traceback => Loc.T("반격"),
        CardSkill.PortBlock => Loc.T("적 약화"),
        CardSkill.Backdoor => Loc.T("다음 뽑기"),
        CardSkill.Copy => Loc.T("복제"),
        CardSkill.Undo => Loc.T("조합 횟수"),
        CardSkill.Convert => Loc.T("속성 변환"),
        CardSkill.Reserve => Loc.T("카드 보관"),
        CardSkill.Debug => Loc.T("디버프 제거"),
        CardSkill.PowerSave => Loc.T("코스트 이월"),
        _ => positiveStatType.ToKorean()
    };
    public virtual string NegativeName => negativeStatType.ToKorean();

    /// <summary>축복, 혼돈, 평등이 바꿀 수 있는가. 오르는 수치가 없는 카드는 부정 수치가 사라지지 않게 그대로 둔다.</summary>
    public bool Scalable => positiveStatValue != 0;

    /// <summary>상세 창의 능력치 한 줄. 수치가 없는 효과는 이름만 적는다.</summary>
    public static string StatLine(string name, int value, string shown, string color) =>
        value == 0 ? name : $"{name} <color={color}>{shown}</color>";

    /// <summary>상세 창의 설명. 능력치만으로 알 수 없는 카드는 하는 일을 먼저 적는다.</summary>
    public string DetailText
    {
        get
        {
            if (skill == CardSkill.None && !Instant) return Loc.T(description);
            // 마지막 줄이 부정 수치이면 상세 창에는 능력치 칸에 따로 나온다.
            string summary = Summary;
            int cut = summary.LastIndexOf('\n');
            string effect = cut < 0 || !summary[cut..].Contains("{1}") ? summary : summary[..cut];
            return $"{effect}\n<size=85%>{Loc.T(description)}</size>";
        }
    }
}
