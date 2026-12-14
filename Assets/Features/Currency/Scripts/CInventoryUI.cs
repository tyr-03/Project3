 
using System.Collections.Generic;
using System.Linq; 
using UnityEngine;
using UnityEngine.UI; 

public class CInventoryUI : MonoBehaviour
{
    [SerializeField] protected GridLayoutGroup _layout;
    [SerializeField] protected CGachaManager _gacha;

    [SerializeField] protected int _slotCount = 20;

    #region 내부 변수 
    protected bool _isAscend;
    protected bool _isSortedStar;
    protected bool _isSortedLevel;
    protected bool _isTypeDefault;
    #endregion

    protected virtual void Awake()
    {
        if(_layout == null || _gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }
    }
    public void IsAscend()
    {
        _isAscend = !_isAscend;
    }
    
}


