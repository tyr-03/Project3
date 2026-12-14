using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CInventoryUIParty : CInventoryUI
{
    [SerializeField] private CPartySlot _partyPrefab;
      
    private List<OwnedCompanion> _partyList; 
    private List<CPartySlot> _partyInventory = new();

    private int _type = 4;
    private int _default = 4;

    protected override void Awake()
    {
        base.Awake();

        if(_partyPrefab == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        }
         
    }
    void Start()
    {
        if (CPartyManager.Instance == null)
        {
            Debug.Log("CPartyManager가 없다");
            return;
        }

        _partyList = CPartyManager.Instance.Inventory.owned;

        CreatePartySlotPool(_slotCount);
    }

    private void OnEnable()
    {
        _gacha.OnCompanionGacha += AddParty;
    }
    private void OnDisable()
    {
        _gacha.OnCompanionGacha -= AddParty;
    }

    public void CreatePartySlotPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            CPartySlot slot = Instantiate(_partyPrefab, _layout.transform);

            _partyInventory.Add(slot);
        }
    }

    public void Acending()
    {
        IsAscend();
         
        if (_isSortedStar)
        {
            SortPartyStar();
        }

        if (_isSortedLevel)
        {
            SortPartyLevel();
        }

        if (_isTypeDefault)
        {
            SortPartyType();
        }
    }


    private void AddParty()
    {
        GetAllParty();

        if (_isSortedStar)
        {
            SortPartyStar();
        }
        
        if (_isSortedLevel)
        {
            SortPartyLevel();
        }
        
        if (_isTypeDefault)
        {
            SortPartyType();
        }

    }
     
    public void GetAllParty()
    {
        if (_partyList.Count > _partyInventory.Count)
        {
            int addSlot = _partyList.Count - _partyInventory.Count;
            CreatePartySlotPool(addSlot);
        }

        for (int i = 0; i < _partyInventory.Count; i++)
        { 
            _partyInventory[i].GetCompanion(_partyList[i]);

            if (i == _partyList.Count - 1)
            {
                return;
            }
        }
    }

    public void SortPartyStar()
    {
        _isSortedStar = !_isSortedStar;

        if (_isSortedStar)
        {
            List<OwnedCompanion> sortList =
                        _isAscend ? _partyList.OrderBy(x => x.Star).ToList() : _partyList.OrderByDescending(x => x.Star).ToList();

            ApplyPartySort(sortList);
        } 
    }

    public void SortPartyLevel()
    {
        _isSortedLevel = !_isSortedLevel;

        if (_isSortedLevel)
        {
            List<OwnedCompanion> sortList =
            _isAscend ? _partyList.OrderBy(x => x.Level).ToList() : _partyList.OrderByDescending(x => x.Level).ToList();

            ApplyPartySort(sortList);
        }
        
    }
    
    //4가 default
    public void SortPartyType()
    {
        for (int i = 0; i < _partyInventory.Count; i++)
        {
            if (_type == _default)
            {
                _partyInventory[i].gameObject.SetActive(true);
                continue;
            }

            if (_partyInventory[i].Type == (CompanionType)_type)
            {
                _partyInventory[i].gameObject.SetActive(true);
            }
            else
            {
                _partyInventory[i].gameObject.SetActive(false);
            }
        }

        if(_type == _default)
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
    private void ApplyPartySort(List<OwnedCompanion> sortList)
    {
        for (int i = 0; i < sortList.Count; i++)
        {
            _partyInventory[i].GetCompanion(null);
        }


        for (int i = 0; i < sortList.Count; i++)
        {
            if (_partyInventory[i] == null)
            {
                continue;
            }

            _partyInventory[i].GetCompanion(sortList[i]);
        }
    }
}
