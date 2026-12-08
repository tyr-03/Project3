using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CCurrencyRepositoryVillage : CCurrencyRepositoryBase
{
     
    protected override void Awake()
    {
        //구독
    }

    private void OnDestroy()
    {
        //구독 해제
    }

    public bool UpdateComFrag(Grade grade, float Frag)
    {
        switch (grade)
        {
            case Grade.C:

                if (Container.ComCFrag + Frag < 0)
                {
                    return false;
                }

                Container.ComCFrag += Frag;

                break;
            case Grade.R:

                if (Container.ComRFrag + Frag < 0)
                {
                    return false;
                }

                Container.ComRFrag += Frag;

                break;
            case Grade.SR:

                if (Container.ComSRFrag + Frag < 0)
                {
                    return false;
                }

                Container.ComSRFrag += Frag;

                break;
            case Grade.SSR:

                if (Container.ComSSRFrag + Frag < 0)
                {
                    return false;
                }

                Container.ComSSRFrag += Frag;

                break;
            default:
                break;
        }

        return true;
    }

    public bool UpdateWeaponFrag(Grade grade, float Frag)
    {
        switch (grade)
        {
            case Grade.C:

                if (Container.WeaponCFrag + Frag < 0)
                {
                    return false;
                }

                Container.WeaponCFrag += Frag;

                break;
            case Grade.R:
                
                if (Container.WeaponRFrag + Frag < 0)
                {
                    return false;
                }

                Container.WeaponRFrag += Frag;

                break;
            case Grade.SR:

                if (Container.WeaponSRFrag + Frag < 0)
                {
                    return false;
                }

                Container.WeaponSRFrag += Frag;

                break;
            case Grade.SSR:

                if (Container.WeaponSSRFrag + Frag < 0)
                {
                    return false;
                }

                Container.WeaponSSRFrag += Frag;

                break;
            default:
                break;
        }

        return true;
    }
     
     
}
