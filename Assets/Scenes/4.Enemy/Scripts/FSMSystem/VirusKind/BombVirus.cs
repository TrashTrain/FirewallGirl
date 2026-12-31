using System.Collections;
using UnityEngine;

public class BombVirus : Virus
{
    [Header("ÀÚÆø ¸ó½ºÅÍ ¼³Á¤")]
    public int explosionDamage = 50; // Æø¹ß ½Ã µ¥¹ÌÁö

    private int _turnCount = 0; // °æ°ú ÅÏ ¼ö

    // ºÎ¸ğÀÇ ·£´ı Çàµ¿ ·ÎÁ÷À» ¹«½ÃÇÏ°í °íÁ¤µÈ Ä«¿îÆ®´Ù¿î Àû¿ë
    protected override void RollNextAction()
    {
        if (_turnCount == 0)
        {
            // 1ÅÏÂ°: Æø¹ß ÁØºñ (¾Æ¹« Çàµ¿µµ ÇÏÁö ¾Ê°Å³ª, Àü¿ë 'ÁØºñ' ¾Ö´Ï¸ŞÀÌ¼Ç/UI Ç¥±â ±ÇÀå)
            NextAction = State.Ready;
        }
        else if (_turnCount == 1)
        {
            // 2ÅÏÂ°: Æø¹ß Ä«¿îÆ®´Ù¿î ÁøÇà Áß
            NextAction = State.Ready;
        }
        else if (_turnCount >= 3)
        {
            // 4ÅÏÂ°: ¸¶Ä§³» Æø¹ß
            NextAction = State.Bomb;
        }
    }

    // ºÎ¸ğÀÇ Çàµ¿ ½ÇÇà ·ÎÁ÷À» µ¤¾î½á¼­ ÀÚÆø Àü¿ë Èå¸§ Àû¿ë
    protected override IEnumerator CoRunStateAction(State s)
    {
        if (s == State.Bomb && _turnCount >= 2)
        {
            // Æø¹ß ÅÏÀÌ µÇ¸é ÀÚÆø ÄÚ·çÆ¾ ½ÇÇà
            yield return CoExplosion();
        }
        else
        {
            // Æø¹ß ÅÏÀÌ ¾Æ´Ò ¶§´Â °¡¸¸È÷ ´ë±âÇÏ¸ç ÅÏ ³Ñ±è
            Debug.Log($"[BombVirus] ÀÚÆø±îÁö ³²Àº ÅÏ: {2 - _turnCount}");
            yield return CoSpecial();
        }

        _turnCount++;
    }

    // ÀÚÆø Àü¿ë ·ÎÁ÷
    private IEnumerator CoExplosion()
    {
        Debug.Log("[BombVirus] Æø¹ßÇÕ´Ï´Ù!");

        // ¿õÅ©·È´Ù°¡ ºÎÇ®¾î ¿À¸¥ µÚ ÅÍÁø´Ù.
        if (Mob)
        {
            ShowPose(MobMotion.Pose.Windup);
            yield return CoShake(0.35f, 0.03f);
            ShowPose(MobMotion.Pose.Dash);
            yield return CoShake(0.35f, 0.08f);
            ShowPose(MobMotion.Pose.Strike);
        }

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.8f, 2.0f);
        }

        // 1. ÇÃ·¹ÀÌ¾î¿¡°Ô µ¥¹ÌÁö °¡ÇÔ
        if (PlayerManager.instance != null)
        {
            /* * ±âÈ¹¼­ÀÇ ´Ù¸¥ µ¥¹ÌÁö ¿É¼ÇÀ» »ç¿ëÇÏ·Á¸é ¾Æ·¡Ã³·³ º¯°æ °¡´ÉÇÕ´Ï´Ù.
             * ÇÃ·¹ÀÌ¾î ÇöÀç Ã¼·ÂÀÇ 1/2: PlayerManager.instance.curHp / 2
             * ÇÃ·¹ÀÌ¾î ÀüÃ¼ Ã¼·ÂÀÇ 1/2: PlayerManager.instance.maxHp / 2
             */
            PlayerManager.instance.TakeDamage(explosionDamage);
        }

        // Æø¹ß ÀÌÆåÆ®¸¦ º¸¿©ÁÙ ¿©À¯ ½Ã°£ ´ë±â
        yield return new WaitForSeconds(0.5f);

        // 2. µ¥¹ÌÁö¸¦ ÁØ ÈÄ ¸ó½ºÅÍ º»ÀÎ »ç¸Á Ã³¸®
        SkipFall(); // ì´ë¯¸ í„°ì¡Œë‹¤.
        ApplyDamage(9999);
    }
}