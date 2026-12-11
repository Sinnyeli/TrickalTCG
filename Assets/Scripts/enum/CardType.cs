using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Monsters and Apostles are one type: Unit. Effects saved before the merge store 0 (was Monster)
// or 1 (was Apostle); both mean "unit", so keep the numbers and pick Unit for new effects.
public enum CardType
{
    [InspectorName("Unit (legacy Monster)")]
    LegacyMonster = 0,
    Unit = 1,
    Spell = 2,
    Artifact = 3,
}
