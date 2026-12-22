using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CCurrencyControllerCamp : MonoBehaviour
{  
    [Header("시간(분)당 배율")]
    [Tooltip("1배율이면 분당 1의 자원을 얻는다")]
    [SerializeField] float _multiCore;
    [SerializeField] float _multiMaterial;

    private static bool _isAFKReward;
     
    private void Start()
    {
        GetAFKReward();
    }

    private void GetAFKReward() 
    { 
        if(!_isAFKReward)
        { 
            int time = CCurrencyManager.Instance.TimeSpan();
            int rewardCore = Mathf.CeilToInt(time * _multiCore);
            int rewardMaterial = Mathf.CeilToInt(time * _multiMaterial);

            CCurrencyManager.Instance.AddCore(rewardCore);
            CCurrencyManager.Instance.AddMaterial(rewardMaterial);

            _isAFKReward = true;
        } 
    }
}
