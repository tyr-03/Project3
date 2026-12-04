using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISaveData<T> where T : class  
{
    public void ApplyData(T data);

}
