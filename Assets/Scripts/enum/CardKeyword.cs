using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CardKeyword
{
    Rush,
    Taunt,
    Bypass,
    Stealth,
    Endure,
    Shock,
    FirstStrike,

    // 2회 공격: can attack twice each turn. Append new keywords below; serialized by value.
    DoubleAttack,
}
