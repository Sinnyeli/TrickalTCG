using UnityEngine;

// Every creature card is a Monster (the old Apostle type was merged into it).
[CreateAssetMenu(fileName = "NewMonster", menuName = "TCG/Cards/Monster")]
public class MonsterData : MinionData
{
    [SerializeField]
    private DayaPlayRuleEffect playRule;
    public DayaPlayRuleEffect PlayRule => playRule;

    [Header("Monster Visual")]
    [SerializeField]
    private Sprite typeIcon;
    public Sprite TypeIcon => typeIcon;

    [Header("Equipment")]
    [Min(0)]
    [SerializeField]
    private int maxEquipment = 3;
    public int MaxEquipment => maxEquipment;
}
