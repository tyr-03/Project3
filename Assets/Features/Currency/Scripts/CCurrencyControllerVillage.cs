using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CCurrencyControllerVillage : MonoBehaviour
{
    [SerializeField] CSaveLoadControllerCurrencyVillage _save;

    private void Awake()
    {
        if (_save == null)
        {
            Debug.Log("인스펙터 확인");
        }
    }

    private void OnApplicationQuit()
    {
        CCurrencyManager.Instance.TimeSave();
        _save.SaveCurrency.Invoke();
    }
}
