using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 턴 건너뛰기: 상대(또는 자신)의 다음 턴을 건너뜁니다.
/// 상대 턴을 건너뛰면 내 턴이 끝난 뒤 곧바로 내 턴이 한 번 더 옵니다.
/// </summary>
[CreateAssetMenu(fileName = "SkipTurnEffect", menuName = "Card Effects/Modules/Skip Turn")]
public class SkipTurnEffect : CardEffect
{
    [SerializeField]
    private bool skipOpponent = true;

    [Min(1), SerializeField]
    private int turns = 1;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source == null || GameManager.Instance == null || GameManager.Instance.TurnManager == null)
            return;

        PlayerSide side = skipOpponent
            ? (source.Owner == PlayerSide.Player ? PlayerSide.Opponent : PlayerSide.Player)
            : source.Owner;

        for (int i = 0; i < Mathf.Max(1, turns); i++)
            GameManager.Instance.TurnManager.SkipNextTurn(side);
    }
}
