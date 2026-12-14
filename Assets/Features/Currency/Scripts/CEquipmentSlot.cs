using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CEquipmentSlot : MonoBehaviour
{ 
    [SerializeField] private Image _image; 
    [SerializeField] private OwnedEquipment _equipment;
    [SerializeField] private GunType _gunType;

    public OwnedEquipment Equipment => _equipment;
    public GunType GunType => _gunType;
     
    public void GetEquipment(OwnedEquipment equipment)
    { 
        if (equipment == null)
        { 
            return;
        }

        _equipment = equipment;
        GetElement(equipment);
    }
     
    private void GetElement(OwnedEquipment equipment)
    {
        CEquipmentData data = CGameDatabase.Instance.GetEquipment(equipment.equipmentId);

        _image.sprite = data.icon;
        _gunType = data.gunType; 
    }


}
