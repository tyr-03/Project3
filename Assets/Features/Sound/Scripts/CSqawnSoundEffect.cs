using Cysharp.Threading.Tasks;
using System.Threading;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;

/// <summary>
/// 여기는 이펙트 스폰만 - 오브젝트 풀
/// </summary>
public class CSqawnSoundEffect : MonoBehaviour
{

    [SerializeField] private CSoundControllerEffect _prefab;
    [Header("Enemy 사운드풀")]
    [SerializeField] private int _soundCount;

    private static bool _isMute = false;

    private static CObjectPoolRestricted<CSoundControllerEffect> _enemyPool;
    private static CObjectPool<CSoundControllerEffect> _playerPool;

    //씬 넘어갈 때 비동기 작업 취소로 사용한다
    private static CancellationTokenSource _cts = new();

    private void Awake()
    {
        _enemyPool = new(_prefab, _soundCount, transform);
        _playerPool = new(_prefab, _soundCount, transform);
         
    }
    private void OnEnable()
    {
        CSoundManager.Instance.MuteAudio += MuteVolume;
    }

    private void OnDisable()
    {
        CSoundManager.Instance.MuteAudio -= MuteVolume;
    }
    
    private void OnDestroy()
    {
        TokenCancel(); 
    }

    private void TokenCancel()
    {
        _cts.Cancel();
        _cts.Dispose();
        _cts = null;
    }

    private void MuteVolume(bool mute)
    {
        mute = _isMute;  
    }

    public static async UniTask PlayerEffect(Transform transform,string name)
    { 
        CSoundControllerEffect effect = _playerPool.Get(transform.position,transform.rotation); 

        if(effect == null)
        {
            return;
        }
        effect.MuteVolume(_isMute);
        effect.PlayOneShot(name);

        while(effect.IsPlaying())
        {
          await UniTask.Yield(_cts.Token);
        }

        _playerPool.Return(effect);
    }

    public static async UniTask EnemyEffect(Transform transform,string name)
    { 
        CSoundControllerEffect effect = _enemyPool.Get(transform.position,transform.rotation); 

        if(effect == null)
        {
            return;
        }
        effect.MuteVolume(_isMute);
        effect.PlayOneShot(name);

        while(effect.IsPlaying())
        {
          await UniTask.Yield(_cts.Token);
        }

        _enemyPool.Return(effect);
    }
     
    public static void AllStop()
    {
        _playerPool.ReturnAllActive();
        _enemyPool.ReturnAllActive();
    }
     
}
