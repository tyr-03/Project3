using Cysharp.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSoundPool<T> where T : Component
{

    #region Fields
    private readonly T _prefab;
    private readonly Transform _parent;
    
    private readonly Stack<T> _pool;
    private readonly List<T> _activeItems; 
    #endregion

    #region Properties
    public int ActiveCount => _activeItems.Count;
    #endregion
   
    public CSoundPool(T prefab, int initialCapacity, Transform parent = null)
    { 
        _prefab = prefab;
        _parent = parent;
        _pool = new Stack<T>(initialCapacity);
        _activeItems = new List<T>(initialCapacity);
        
        Prewarm(initialCapacity);
    }

    
    public float GetActiveNum()
    {
        return (float)_activeItems.Count;
    }

    public List<T> GetActiveList()
    {
        return _activeItems;
    }
    /// <summary>
    /// 초기화는 풀을 쓰는 쪽에서 담당한다
    /// </summary>  
    public T Get(Vector3 position, Quaternion rotation)
    { 
        if(_pool.Count == 0)
        {
            ReturnFirst();
        }

        T item = _pool.Pop();
        item.transform.SetPositionAndRotation(position, rotation);
        item.gameObject.SetActive(true);
  
        _activeItems.Add(item);

        return item;
    }
  
    public void Return(T item)
    {
        if (item == null)
        { 
            return;
        }
         
        if(_activeItems.Remove(item))
        {
            item.gameObject.SetActive(false);
             
            _pool.Push(item);
        }
        
    }
    
    public void ReturnFirst()
    {
        if(_activeItems.Count == 0)
        {
            return;
        }

        T item = _activeItems[0];
         
        item.gameObject.SetActive(false);

        _activeItems.RemoveAt(0);

        _pool.Push(item); 
    }
     
    public void ReturnAllActive()
    {
        if (_activeItems.Count == 0)
        {
            return;
        }

        for(int i = _activeItems.Count-1; i >= 0; i--)
        {
            T item = _activeItems[i];

            item.gameObject.SetActive(false);

            _pool.Push(item); 
        }

        _activeItems.Clear(); 
    }

    private void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            T item = CreateItem();
            item.gameObject.SetActive(false);
            _pool.Push(item);
        }
    }

    private T CreateItem()
    {
        return Object.Instantiate(_prefab, _parent);
    }
}
