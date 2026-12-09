using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 총알, 좀비, 이펙트 등 반복되는거 재사용하는 곳
/// </summary>
public class CObjectPool<T> where T : Component
{
	#region Fields
	private readonly T _prefab;
	private readonly Transform _parent;
	private readonly Stack<T> _pool;
	private readonly HashSet<T> _activeItems;
	private readonly List<T> _returnBuffer;
	#endregion

	#region Properties
	public int ActiveCount => _activeItems.Count;
	#endregion

	public CObjectPool(T prefab, int initialCapacity, Transform parent = null)
	{
		_prefab = prefab;
		_parent = parent;
		_pool = new Stack<T>(initialCapacity);
		_activeItems = new HashSet<T>();
		_returnBuffer = new List<T>(initialCapacity);

		Prewarm(initialCapacity);
	}

	public T Get(Vector3 position, Quaternion rotation)
	{
		T instance = _pool.Count > 0 ? _pool.Pop() : CreateInstance();
		instance.transform.SetPositionAndRotation(position, rotation);
		instance.gameObject.SetActive(true);
		_activeItems.Add(instance);

		if (instance is IPoolable poolable)
		{
			poolable.OnSpawnedFromPool();
		}

		return instance;
	}

	public void Return(T instance)
	{
		if (instance == null || !instance.gameObject.activeSelf)
		{
			return;
		}

		if (instance is IPoolable poolable)
		{
			poolable.OnReturnedToPool();
		}

		instance.gameObject.SetActive(false);
		if(_parent != null)
		{
			instance.transform.SetParent(_parent);
		}

		_pool.Push(instance);
	}

	public void ReturnAllActive()
	{
		if (_activeItems.Count == 0)
		{
			return;
		}

		_returnBuffer.Clear();
		foreach (T item in _activeItems)
		{
			_returnBuffer.Add(item);
		}

		for (int i = 0; i < _returnBuffer.Count; i++)
		{
			Return(_returnBuffer[i]);
		}

		_returnBuffer.Clear();
	}

	private void Prewarm(int count)
	{
		for (int i = 0; i < count; i++)
		{
			T instance = CreateInstance();
			instance.gameObject.SetActive(false);
			_pool.Push(instance);
		}
	}

	private T CreateInstance()
	{
		return Object.Instantiate(_prefab, _parent);
	}
}
