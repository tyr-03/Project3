using System;
using UnityEngine;

#region 상세 설명
/*
목록 카드, 편성 슬롯, 능력치 창, 소환 화면이 같은 그림을 쓰도록 한곳에 모았다.
그림을 바꿀 때는 이 에셋의 칸만 바꾸면 모든 화면에 반영된다. 배열 순서는 enum 순서와 같다.

[총기 그림과 아이콘]
- 카드의 큰 그림은 이 에셋의 종류, 등급별 그림 (_gunPictures). 튜토리얼 권총은 _revolverPicture
- 이름 옆의 하얀색 아이콘은 총기 데이터(CEquipmentData)의 icon. 없으면 이 에셋의 종류별 아이콘 (_gunIcons)

[스킬 그림을 고르는 순서]
1. 스킬 데이터(StarUnlock)의 icon. 오퍼레이터는 쓰지 않는다
2. 이 에셋의 효과별 그림 (_skillIcons)
편성 슬롯과 전투 스킬 칸에서 오퍼레이터는 _operatorSkillIcon 하나만 쓴다.
*/
#endregion
/// <summary>
/// 여러 화면이 같이 쓰는 그림 모음 (등급 배경과 총기 그림, 역할, 총기, 능력치, 스킬 아이콘)
/// 사용 방법
///  - Assets/Features/UI/Data/UIArtData.asset 하나를 만들어 두고, 그림이 필요한 컴포넌트의 _art에 연결한다.
///  - GetGradeBackground(등급)처럼 불러 그림을 받는다.
/// </summary>
[CreateAssetMenu(menuName = "ScriptableObjects/UI/Art", fileName = "UIArtData")]
public class CUIArtData : ScriptableObject
{
    #region 인스펙터
    [Serializable]
    private class GunGradePictures
    {
        [Tooltip("Grade 순서 (C, R, SR, SSR)")]
        public Sprite[] pictures;
    }

    [Tooltip("Grade 순서 (C, R, SR, SSR)")]
    [SerializeField] private Sprite[] _gradeBackgrounds;
    [Tooltip("CompanionType 순서 (힐러, 에스퍼, 딜러, 오퍼레이터)")]
    [SerializeField] private Sprite[] _roleIcons;
    [Tooltip("EStatKind 순서")]
    [SerializeField] private Sprite[] _statIcons;
    [Tooltip("SkillEffectType 순서. 오퍼레이터의 스킬과, 스킬 데이터에 그림이 없는 스킬에 쓴다")]
    [SerializeField] private Sprite[] _skillIcons;
    [Tooltip("오퍼레이터의 편성 슬롯과 전투 스킬 칸에 쓰는 아이콘")]
    [SerializeField] private Sprite _operatorSkillIcon;

    [Header("총기 (GunType 순서: 권총, 돌격소총, 산탄총, 저격총)")]
    [SerializeField] private Sprite[] _gunIcons;
    [Tooltip("총기 종류마다 등급별 그림을 한 묶음씩 넣는다")]
    [SerializeField] private GunGradePictures[] _gunPictures;
    [Tooltip("튜토리얼 권총")]
    [SerializeField] private Sprite _revolverIcon;
    [SerializeField] private Sprite _revolverPicture;
    #endregion

    #region 프로퍼티
    // 총기를 들지 않은 동료가 쓰는 기본 총기 그림
    public Sprite DefaultGunPicture => _revolverPicture;
    // 총기를 들지 않은 동료가 쓰는 기본 총기의 하얀색 아이콘
    public Sprite DefaultGunIcon => _revolverIcon;
    #endregion

    #region 이벤트 함수
    // 에디터에서 에셋을 고칠 때 빠진 칸을 알려 준다
    private void OnValidate()
    {
        CheckLength(_gradeBackgrounds, typeof(Grade), nameof(_gradeBackgrounds));
        CheckLength(_roleIcons, typeof(CompanionType), nameof(_roleIcons));
        CheckLength(_statIcons, typeof(EStatKind), nameof(_statIcons));
        CheckLength(_skillIcons, typeof(SkillEffectType), nameof(_skillIcons));
        CheckLength(_gunIcons, typeof(GunType), nameof(_gunIcons));
        CheckGunPictures();
    }
    #endregion

    // 배열 순서가 enum 순서와 같으므로 칸 수도 같아야 한다
    private void CheckLength(Sprite[] sprites, Type enumType, string fieldName)
    {
        int count = Enum.GetNames(enumType).Length;

        if (sprites == null || sprites.Length != count)
        {
            Debug.LogWarning("[UIArtData] " + fieldName + "의 칸 수는 " + enumType.Name + "와 같은 " + count + "개여야 합니다.", this);
            return;
        }

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null)
            {
                Debug.LogWarning("[UIArtData] " + fieldName + "의 " + i + "번 칸에 그림이 없습니다.", this);
            }
        }
    }

    // 총기 그림은 종류마다 등급별 묶음이 있어, 묶음 수와 묶음 안의 칸 수를 따로 본다
    private void CheckGunPictures()
    {
        int count = Enum.GetNames(typeof(GunType)).Length;

        if (_gunPictures == null || _gunPictures.Length != count)
        {
            Debug.LogWarning("[UIArtData] _gunPictures의 묶음 수는 GunType과 같은 " + count + "개여야 합니다.", this);
            return;
        }

        for (int i = 0; i < _gunPictures.Length; i++)
        {
            CheckLength(_gunPictures[i].pictures, typeof(Grade), nameof(_gunPictures) + " " + (GunType)i);
        }
    }

    public Sprite GetGradeBackground(Grade grade)
    {
        return _gradeBackgrounds[(int)grade];
    }

    public Sprite GetRoleIcon(CompanionType type)
    {
        return _roleIcons[(int)type];
    }

    public Sprite GetStatIcon(EStatKind kind)
    {
        return _statIcons[(int)kind];
    }

    /// <summary>
    /// 스킬 하나의 아이콘. 스킬 데이터의 그림을 쓰고, 오퍼레이터이거나 데이터에 그림이 없으면 이 에셋의 효과별 그림을 준다.
    /// </summary>
    /// <param name="type">스킬을 가진 동료의 직군</param>
    /// <param name="unlock">성급 하나에 열리는 스킬</param>
    public Sprite GetSkillIcon(CompanionType type, StarUnlock unlock)
    {
        if (type != CompanionType.Operator && unlock.icon != null)
        {
            return unlock.icon;
        }

        return _skillIcons[(int)unlock.effect];
    }

    /// <summary>
    /// 편성 슬롯과 전투 스킬 칸의 아이콘. 지금 쓰는 스킬의 그림이고, 오퍼레이터는 효과와 상관없이 전용 아이콘 하나를 쓴다.
    /// </summary>
    /// <param name="star">동료의 지금 성급</param>
    /// <param name="selectedStar">스킬 변경에서 고른 성급. 고르지 않았으면 0</param>
    /// <returns>쓸 수 있는 스킬이 없으면 null</returns>
    public Sprite GetSlotSkillIcon(CompanionType type, CSkillData skill, int star, int selectedStar)
    {
        if (type == CompanionType.Operator)
        {
            return _operatorSkillIcon;
        }

        StarUnlock unlock;
        return skill.TryGetSelectedUnlock(star, selectedStar, out unlock) ? GetSkillIcon(type, unlock) : null;
    }

    /// <summary>
    /// 이름 옆에 쓰는 하얀색 총기 아이콘
    /// </summary>
    /// <param name="icon">총기 데이터의 아이콘. 없으면 종류에 맞는 아이콘을 준다</param>
    public Sprite GetGunIcon(Sprite icon, GunType type, bool isTutorial)
    {
        if (icon != null)
        {
            return icon;
        }

        return isTutorial ? _revolverIcon : _gunIcons[(int)type];
    }

    /// <summary>
    /// 카드와 슬롯에 크게 보이는 총기 그림. 종류와 등급에 맞는 그림을 준다.
    /// </summary>
    public Sprite GetGunPicture(GunType type, Grade grade, bool isTutorial)
    {
        return isTutorial ? _revolverPicture : _gunPictures[(int)type].pictures[(int)grade];
    }
}
