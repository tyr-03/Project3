using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CSlot : MonoBehaviour
{ 
    [SerializeField] private Image _image; 
    public OwnedEquipment _equipment;

    public void GetEquipment(OwnedEquipment equipment, List<CEquipmentData> idData)
    {
        _equipment = equipment;
        GetSprite(equipment, idData);
    }


    private void GetSprite(OwnedEquipment equipment, List<CEquipmentData> idData)
    {
        if (idData == null)
        {
            return;
        }

        for (int i = 0; i < idData.Count; i++)
        {
            if (idData[i] == null)
            {
                continue;
            }

            if (idData[i].Id == equipment.equipmentId)
            {
                _image.sprite = idData[i].icon;
                return;
            }
        }
    }


}
