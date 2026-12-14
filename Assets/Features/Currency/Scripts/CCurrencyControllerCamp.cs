using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CCurrencyControllerCamp : MonoBehaviour
{
    [SerializeField] CSaveLoadControllerCurrencyCamp _save;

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
