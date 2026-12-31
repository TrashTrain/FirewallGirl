using System.Collections.Generic;

/// <summary>먼저 공격하고 카드를 쓸 적. 고르지 않으면 앞쪽 적부터다.</summary>
public partial class PlayerManager
{
    private Virus target;

    /// <summary>고른 적. 쓰러지거나 때릴 수 없게 되면 없는 것으로 본다.</summary>
    public Virus Target => target && Foes().Contains(target) ? target : null;

    /// <summary>적을 고를 수 있는 때. 턴을 끝내고 공격하는 동안에는 바꾸지 않는다.</summary>
    public bool CanAim => GameManager.PlayerTurn && !_running && !Picking && currentHP > 0 && UnityEngine.Time.timeScale > 0
        && !StoryPlayer.Playing && !TutorialManager.instance && !(VirusSpawn.instance && VirusSpawn.instance.VictoryPending);

    /// <summary>적을 고른다. 이미 고른 적이면 취소한다.</summary>
    public void Aim(Virus foe)
    {
        if (!CanAim) return;
        target = foe == Target ? null : foe;
        GameAudio.Play("click");
    }

    /// <summary>이번 공격의 순서. 고른 적이 먼저이고, 남은 피해는 다시 앞쪽 적부터 받는다.</summary>
    private Virus[] AttackOrder()
    {
        var order = new List<Virus>(FindObjectsOfType<Virus>());
        order.Sort((a, b) => a.spawnNum.CompareTo(b.spawnNum));
        Virus first = Target;
        if (first && order.Remove(first)) order.Insert(0, first);
        return order.ToArray();
    }
}
