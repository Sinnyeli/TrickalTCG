using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모듈 · 카운터: 이 효과가 발동할 때마다 카운터를 1 올리고, 기준치에 도달하면 하위 효과를 실행합니다.
/// 어느 슬롯(턴 종료, 공명, 공격 시 …)에도 넣을 수 있습니다. 카운터는 카드 개체마다 따로 셉니다.
/// 하위 효과는 각자의 Targeting 설정대로 EffectManager를 거쳐 실행됩니다.
/// </summary>
[CreateAssetMenu(fileName = "CounterEffect", menuName = "Card Effects/Modules/Counter")]
public class CounterEffect : CardEffect
{
    public enum Mode
    {
        // N번마다 반복 (3, 6, 9 …)
        EveryN,

        // N번째에 한 번만 (각 개체당 한 번)
        OnceAtN,
    }

    [Header("Counter")]
    [Min(1), SerializeField]
    private int threshold = 3;

    [SerializeField]
    private Mode mode = Mode.EveryN;

    [Tooltip("EveryN에서 최대 실행 횟수 (0 = 무제한). 예: 풍선갑옷은 체력 보너스 4만큼만 줄어듦.")]
    [Min(0), SerializeField]
    private int maxFires;

    [Tooltip("ON이면 주인의 턴에만 카운트합니다.")]
    [SerializeField]
    private bool onlyOnOwnersTurn;

    [Header("Effects")]
    [SerializeField]
    private List<CardEffect> effects = new List<CardEffect>();

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (
            source == null
            || source.IsSilenced
            || source.Zone != CardZone.Field
            || GameManager.Instance == null
        )
            return;

        if (
            onlyOnOwnersTurn
            && GameManager.Instance.TurnManager != null
            && GameManager.Instance.TurnManager.CurrentSide != source.Owner
        )
            return;

        int count = source.AdvanceAbilityCounter(this);
        int n = Mathf.Max(1, threshold);

        bool fire =
            mode == Mode.EveryN ? count % n == 0 : count == n && source.TryCompleteAbility(this);
        if (fire && mode == Mode.EveryN && maxFires > 0 && count / n > maxFires)
            fire = false;

        if (!fire)
            return;

        foreach (CardEffect effect in effects)
        {
            if (effect == null || effect == this)
                continue;

            GameManager.Instance.EffectManager.ResolveCardEffect(source, effect);
        }
    }
}
