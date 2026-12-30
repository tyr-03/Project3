 
using System.Collections.Generic; 
using UnityEngine;
/// <summary>
/// 일반 몬스터 공격, 데미지 입음, 죽음 출력
/// / 여러 소리 중 랜덤으로 하나를 골라서 재생
/// </summary>
public class CSpawnSoundEffectEnemy : CSpawnSoundEffect<CSpawnSoundEffectEnemy>
{
    #region 내부 변수
    private List<string> _damageList = new();
    private List<string> _attackList = new();
    private List<string> _deadList = new();

    private string _attack = "Attack";
    private string _dead = "Dead"; 
    private string _damaged = "Damaged";
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        AddDamagedKey();
        AddAttackKey();
        AddDeadKey();
    }
    #endregion

    #region 퍼블릭 함수 
    public void PlayDamaged(Transform tr)
    {
        int ranNum = Random.Range(0, _damageList.Count);

        Play(tr, _damageList[ranNum]);
    }
    public void PlayAttack(Transform tr)
    {
        int ranNum = Random.Range(0, _attackList.Count);

        Play(tr, _attackList[ranNum]);
    }
    public void PlayDead(Transform tr)
    {
        int ranNum = Random.Range(0, _deadList.Count);

        Play(tr, _deadList[ranNum]);
    }
    #endregion

    #region 내부 함수 
    private void AddDamagedKey()
    {
        foreach (var item in _prefab.SoundClip.Clips)
        {
            if (item.Key.Contains(_damaged))
            {
                _damageList.Add(item.Key);
            }
        }
    }
    private void AddAttackKey()
    {
        foreach (var item in _prefab.SoundClip.Clips)
        {
            if (item.Key.Contains(_attack))
            {
                _attackList.Add(item.Key);
            }
        }
    }
    private void AddDeadKey()
    {
        foreach (var item in _prefab.SoundClip.Clips)
        {
            if (item.Key.Contains(_dead))
            {
                _deadList.Add(item.Key);
            }
        }
    }
    #endregion

}
