using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class CInventory : MonoBehaviour
{
    [SerializeField] GridLayoutGroup _layout; 
    [SerializeField] CSlot _prefab;
    [SerializeField] private List<CEquipmentData> _idData;

    private void GetAllEquipment()
    {
        for(int i = 0; i< CEquipmentManager.Instance.Inventory.owned.Count; i++)
        {  
           Instantiate(_prefab, _layout.transform); 
        }
        
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.A))
        {
            GetAllEquipment();
        }
    }

}


