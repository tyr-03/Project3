 
using System.Collections.Generic;
using System.Linq; 
using UnityEngine;
using UnityEngine.UI; 

public class CInventoryUI : MonoBehaviour
{
    [SerializeField] private GridLayoutGroup _eqLayout; 
    [SerializeField] private GridLayoutGroup _partyLayout;

    [SerializeField] private CEquipmentSlot _eqPrefab; 
    [SerializeField] private CPartySlot _partyPrefab; 

    List<OwnedEquipment> _eqList;
    List<OwnedCompanion> _partyList;

    List<CEquipmentSlot> _eqInventory = new(); 
    List<CPartySlot> _partyInventory = new(); 

    [SerializeField] private int _slotCount = 20;

    private bool isAscend;
    private void Start()
    {
        _eqList = CEquipmentManager.Instance.Inventory.owned;
        //_eqList = new List<OwnedEquipment>(CEquipmentManager.Instance.Inventory.owned);
        _partyList = CPartyManager.Instance.Inventory.owned;
         
        CreateEqSlotPool(_slotCount);
        
       
       // CreatePartySlotPool(_slotCount);
    }

    
    public void CreateEqSlotPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            CEquipmentSlot slot = Instantiate(_eqPrefab, _eqLayout.transform);

            _eqInventory.Add(slot);
        }
    }
    public void CreatePartySlotPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            CPartySlot slot = Instantiate(_partyPrefab, _partyLayout.transform);

            _partyInventory.Add(slot);
        }
    }

    public void GetAllEquipment()
    {
         
        if (_eqList.Count > _eqInventory.Count)
        {
            int addSlot = _eqList.Count - _eqInventory.Count;
            CreateEqSlotPool(addSlot);
        }
         
        for (int i = 0; i < _eqList.Count; i++)
        {
            
            if (_eqInventory[i] == null)
            {
                continue;
            }
             
            _eqInventory[i].GetEquipment(_eqList[i]);
        }
    }
    public void GetAllParty()
    {
        if (_partyList.Count > _partyInventory.Count)
        {
            int addSlot = _partyList.Count - _partyInventory.Count;
            CreatePartySlotPool(addSlot);
        }

        for (int i = 0; i < _partyList.Count; i++)
        {
            if (_partyInventory[i] == null)
            {
                continue;
            }

            _partyInventory[i].GetEquipment(_partyList[i]);
        }
    }
    public void SortOver(int num)
    {
        for(int i = 0; i < _eqInventory.Count; i++)
        {
            if(_eqInventory[i].Equipment.Star > num)
            {
                _eqInventory[i].gameObject.SetActive(false);
                
            }
        } 
    }

    
    public void SortEqStar()
    {
        List<OwnedEquipment> sortList = 
            isAscend ? _eqList.OrderBy(x => x.Star).ToList() : _eqList.OrderByDescending(x => x.Star).ToList();
         
        ApplyEqSort(sortList);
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


