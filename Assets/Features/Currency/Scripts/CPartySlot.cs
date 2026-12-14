using UnityEngine;
using UnityEngine.UI;
 
public class CPartySlot : MonoBehaviour
{
    [SerializeField] private Image _image;
    [SerializeField] private OwnedCompanion _companion;
    [SerializeField] private CompanionType _type;

    public OwnedCompanion Companion => _companion;
    public CompanionType Type => _type;

    public void GetCompanion(OwnedCompanion companion)
    {
        if(companion == null)
        { 
            return;
        }

        _companion = companion;
        GetElement(companion);
    }

    private void GetElement(OwnedCompanion companion)
    {  
        foreach (var data in CGameDatabase.Instance.AllCompanions)
        {
            if (_companion.companionId == data.Id)
            {
                _image.sprite = data.icon;
                _type = data.type;
                return;
            }

        }
    }


}