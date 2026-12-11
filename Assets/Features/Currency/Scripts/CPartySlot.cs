using UnityEngine;
using UnityEngine.UI;
 
public class CPartySlot : MonoBehaviour
{
    [SerializeField] private Image _image;
    [SerializeField] private OwnedCompanion _companion;

    public OwnedCompanion Companion => _companion;
    public void GetEquipment(OwnedCompanion companion)
    {
        _companion = companion;
        GetSprite(companion);
    }

    private void GetSprite(OwnedCompanion companion)
    {
        foreach (var data in CGameDatabase.Instance.AllEquipments)
        {
            if (_companion.companionId == data.Id)
            {
                _image.sprite = data.icon;
                return;
            }

        }
    }


}