using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CEquipmentSlot : MonoBehaviour
{ 
    [SerializeField] private Image _image; 
    [SerializeField] private OwnedEquipment _equipment;

    public OwnedEquipment Equipment => _equipment;
    public void GetEquipment(OwnedEquipment equipment)
    { 
        _equipment = equipment;
        GetSprite(equipment);
    }
     
    private void GetSprite(OwnedEquipment equipment)
    {
        foreach(var data in CGameDatabase.Instance.AllEquipments)
        {
            if(_equipment.equipmentId == data.Id)
            {
                _image.sprite = data.icon;
                return;
            }
            
        } 
    }


}
