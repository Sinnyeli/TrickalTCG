using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Every creature card is a Monster; the old Apostle type was merged into it. Effects saved before the
// merge may store 1 (was Apostle), which also means Monster, so the numbers stay as they are.
public enum CardType
{
    Monster = 0,

    [InspectorName("Monster (legacy Apostle)")]
    LegacyApostle = 1,
    Spell = 2,
    Artifact = 3,
}
