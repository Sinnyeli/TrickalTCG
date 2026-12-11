using UnityEngine;

// One card type for every creature on the board (Apostles and Monsters were merged).
[CreateAssetMenu(fileName = "NewUnit", menuName = "TCG/Cards/Unit")]
public class UnitData : MinionData
{
    [SerializeField]
    private DayaPlayRuleEffect playRule;
    public DayaPlayRuleEffect PlayRule => playRule;

    [Header("Unit Visual")]
    [SerializeField]
    private Sprite typeIcon;
    public Sprite TypeIcon => typeIcon;

    [Header("Equipment")]
    [Min(0)]
    [SerializeField]
    private int maxEquipment = 3;
    public int MaxEquipment => maxEquipment;
}
