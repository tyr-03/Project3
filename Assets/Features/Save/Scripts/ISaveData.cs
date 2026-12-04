using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISaveData<TSaveData> where TSaveData : class  
{
    public void ApplyData(TSaveData data);

}
