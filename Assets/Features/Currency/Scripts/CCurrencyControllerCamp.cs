using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CCurrencyControllerCamp : MonoBehaviour
{  
    [Header("배율")]
    [SerializeField] float _multiCore;
    [SerializeField] float _multiMaterial;

    private static bool _isAFKReward;
     
    private void Start()
    {
        GetAFKReward();
    }

    private void GetAFKReward() 
    { 
        if(_isAFKReward)
        {
            int time = CCurrencyManager.Instance.TimeSpan();
            int rewardCore = Mathf.CeilToInt(time * _multiCore);
            int rewardMaterial = Mathf.CeilToInt(time * _multiMaterial);

            CCurrencyManager.Instance.AddCore(rewardCore);
            CCurrencyManager.Instance.AddMaterial(rewardMaterial);
        } 
    }
}
