using System;

[Flags]
public enum EDamageTag
{
    None = 0,
    CanCrit = 1 << 0,
    CanPierce = 1 << 1,
    IgnoreShield = 1 << 2,
    IgnoreDefense = 1 << 3
}