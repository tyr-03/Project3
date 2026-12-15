 using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CInventoryUIEq : CInventoryUI
{ 
    [SerializeField] private CEquipmentSlot _eqPrefab;
     
    private List<OwnedEquipment> _eqList;
    private List<CEquipmentSlot> _eqInventory = new();

    private int _type = 4;
    private int _default = 4;
     
    protected override void Awake()
    {
        base.Awake();

        if (_eqPrefab == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        } 
    }
    private void Start()
    {
        if(CEquipmentManager.Instance == null)
        {
            Debug.Log("CEquipmentManager가 없다");
            return;
        }
        _eqList = CEquipmentManager.Instance.Inventory.owned;

        CreateEqSlotPool(_slotCount);
    }

    private void OnEnable()
    {
        _gacha.OnWeaponGacha += AddEquip;
    }
    private void OnDisable()
    {
        _gacha.OnWeaponGacha -= AddEquip;
    }
     
    public void CreateEqSlotPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            CEquipmentSlot slot = Instantiate(_eqPrefab, _layout.transform);

            _eqInventory.Add(slot);
        }
    }

    public void GetAllEquipment()
    {
         
        if (_eqList.Count > _eqInventory.Count)
        {
            int addSlot = _eqList.Count - _eqInventory.Count;
            CreateEqSlotPool(addSlot);
        }

        for (int i = 0; i < _eqInventory.Count; i++)
        {
            _eqInventory[i].GetEquipment(_eqList[i]);

            if (i == _eqList.Count-1)
            {
                return;
            }
            
        }
    }

    public void Acending()
    {
        IsAscend();
 
        if (_isSortedStar)
        {
            SortEqStar();
        }

        if (_isSortedLevel)
        {
            SortEqLevel();
        }

        if (_isTypeDefault)
        {
            SortEqGunType();
        }
    }

    private void AddEquip()
    {  
        GetAllEquipment();

        if (_isSortedStar)
        {
            SortEqStar();
        }
        
        if (_isSortedLevel)
        {
            SortEqLevel();
        }
        
        if(_isTypeDefault)
        {
            SortEqGunType();
        }

    }

    public void SortEqStar()
    {
        _isSortedStar = !_isSortedStar;

        if (_isSortedStar)
        {
            List<OwnedEquipment> sortList =
            _isAscend ? _eqList.OrderBy(x => x.Star).ToList() : _eqList.OrderByDescending(x => x.Star).ToList();

            ApplyEqSort(sortList);
        }
         
    }

    public void SortEqLevel()
    {
        _isSortedLevel = !_isSortedLevel;

        if (_isSortedLevel)
        {
            List<OwnedEquipment> sortList =
            _isAscend ? _eqList.OrderBy(x => x.Level).ToList() : _eqList.OrderByDescending(x => x.Level).ToList();

            ApplyEqSort(sortList);
        } 
    }

    //4가 default
    public void SortEqGunType()
    {
        for (int i = 0; i < _eqInventory.Count; i++)
        { 
            if (_type == _default)
            {
                _eqInventory[i].gameObject.SetActive(true);
                continue;
            }

            if (_eqInventory[i].GunType == (GunType)_type)
            {
                _eqInventory[i].gameObject.SetActive(true);
            }
            else
            {
                _eqInventory[i].gameObject.SetActive(false);
            }
        }

        if (_type == _default)
        {
            _isTypeDefault = true;
        }
        else
        {
            _isTypeDefault = false;
        }

        _type++;

        if(_type > _default)
        {
            _type = 0;
        }
    }
    private void ApplyEqSort(List<OwnedEquipment> sortList)
    {
        for (int i = 0; i < sortList.Count; i++)
        {
            _eqInventory[i].GetEquipment(null);
        }


        for (int i = 0; i < sortList.Count; i++)
        {
            if (_eqInventory[i] == null)
            {
                continue;
            }

            _eqInventory[i].GetEquipment(sortList[i]);
        }
    }
}
