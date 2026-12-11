using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class CInventoryUI : MonoBehaviour
{
    [SerializeField] GridLayoutGroup _layout; 
    [SerializeField] CEquipmentSlot _prefab; 

    List<OwnedEquipment> _equipmentList;
     
    List<CEquipmentSlot> _eqInventory = new(); 

    [SerializeField] private int _slotCount = 20;

    private void Start()
    { 
        _equipmentList = CEquipmentManager.Instance.Inventory.owned;

        CreateInventorySlotPool(_slotCount);
    }

    private void CreateInventorySlotPool(int count)
    {
        for(int i = 0; i< count; i++)
        {
            CEquipmentSlot slot = Instantiate(_prefab, _layout.transform);

            _eqInventory.Add(slot);
        } 
    }
     
    private void GetAllEquipment()
    {
        if(_equipmentList.Count > _eqInventory.Count)
        {
            int addSlot = _equipmentList.Count - _eqInventory.Count;
            CreateInventorySlotPool(addSlot);
        }

        for (int i = 0; i < _equipmentList.Count; i++)
        {
            if(_eqInventory[i] == null)
            {
                continue;
            }

            _eqInventory[i].GetEquipment(_equipmentList[i]);
        }
    }
     
    private void SortOver(int num)
    {
        for(int i = 0; i < _eqInventory.Count; i++)
        {
            if(_eqInventory[i].Equipment.Star > num)
            {
                _eqInventory[i].gameObject.SetActive(false);
            }
        }
       
    }

    private void SortStar()
    {  
        List<OwnedEquipment> sortList = _equipmentList.OrderBy(x => x.Star).ToList(); 
        ApplySort(sortList);
    }

    private void ApplySort(List<OwnedEquipment> sortList)
    { 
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


