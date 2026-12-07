using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

/// <summary>
/// 필요한 씬마다 생성하여 사용
/// </summary>
public class CCurrencyRepositoryBase : MonoBehaviour, ISaveData<CCurrencySaveData>
{ 
    protected static float _repliMaterial;
    protected static float _repliCore;

    public float RepliMaterial => _repliMaterial;
    public float RepliCore => _repliCore;
     
    protected virtual void Awake()
    {
        // TODO
        // 연결
 
        /*
        1. Material

        획득
        적 처치
        afk 보상

        사용
        장비 레벨업
        동료 레벨업

        2. Core

        획득

        스테이지 클리어
        특수 적 처치 시 확률 드롭
        높은 시간의 afk 보상
        (구현 시 : 상점에서 시간당 구매 가능 갯수를 제한하여 구매)
        (구현 시 : 퀘스트 보상으로 획득)
        
        소모
        
        뽑기를 할 때 사용
        시간 보상을 당겨 받기 위해 사용
        */  

    }

    // 다른 곳에 구독하여 사용 
    public bool UpdateMaterial(float Material)
    {
        if(_repliMaterial + Material < 0f)
        {
            return false;
        }

        _repliMaterial += Material; 

        return true;
    }
    
    public bool UpdateCore(float Core)
    {
        if (_repliCore + Core < 0f)
        {
            return false;
        }

        _repliCore += Core;

        return true;
    }

    public void ApplyData(CCurrencySaveData data)
    {
        _repliMaterial = data.RepliMaterial;
        _repliCore = data.RepliCore;
    }

}
