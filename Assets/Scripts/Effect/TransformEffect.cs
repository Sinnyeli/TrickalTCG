using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TransformEffect", menuName = "Card Effects/Transform")]
public class TransformEffect : CardEffect
{
    [Header("Transform")]
    [SerializeField]
    private MinionData transformInto;

    [Tooltip("ON: stat bonuses the unit gave itself (e.g. Shuro's +2/+2 per kill) carry over to the new form.")]
    [SerializeField]
    private bool keepSelfBuffs;

    public override void Resolve(RuntimeCard source, List<RuntimeCard> targets)
    {
        if (source == null || transformInto == null || targets == null)
            return;

        List<RuntimeCard> targetCopy = new List<RuntimeCard>(targets);

        foreach (RuntimeCard target in targetCopy)
        {
            if (target == null)
                continue;

            if (target.Zone != CardZone.Field)
                continue;

            BattlefieldManager battlefield = GameManager.Instance.GetBattlefield(target.Owner);

            if (battlefield == null)
                continue;

            Vector2Int kept = keepSelfBuffs ? target.SelfGrantedStats() : Vector2Int.zero;

            if (battlefield.TransformCard(target, transformInto) && kept != Vector2Int.zero)
            {
                target.CarryOverStats(kept);
                battlefield.RefreshMinionView(target);
            }
        }
    }
}
