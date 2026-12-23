using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement; 
public enum ESceneName
{
    Title,
    Stage,
    Camp 
}
/// <summary>
/// CLoadScene 컴포넌트로 버튼 입력하여 사용
/// </summary>
public class CSceneManager : MonoBehaviour
{  
    [SerializeField] private CanvasGroup _panel;
    [SerializeField] private float _fadeInterval = 1f;

    public static CSceneManager Instance { get; private set; }
      
    #region 내부 변수 
    private float _time;
    private bool _isLoading = false; 
    #endregion

    #region 이벤트
    public event Action IsSceneChanged;
    public event Action IsSceneFadeOut;
    public event Action IsSceneFadeIn;
    #endregion

    #region 프로퍼티
    public float FadeInterval => _fadeInterval;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            IsSceneChanged?.Invoke();

            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject); 
    }
     
    private void OnDestroy()
    {
        if(Instance != null && Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    #region 퍼블릭 함수  
    public void LoadScene(ESceneName name)
    { 
        if (!_isLoading)
        {
            
            Loading(name).Forget(); 
        } 
    }
    #endregion
    
    #region 내부 함수 
    private async UniTask Loading(ESceneName name)
    {
        _isLoading = true;
        
        _panel.gameObject.SetActive(true);
         
        _panel.blocksRaycasts = true;
         
        IsSceneFadeOut?.Invoke();

        await FadeOut();

        Time.timeScale = 0;

        AsyncOperation async = SceneManager.LoadSceneAsync(name.ToString());
         
        async.allowSceneActivation = false;
        
        while (async.progress < 0.9f)
        {
            //애니메이션?  
            await UniTask.Yield();
        } 

        async.allowSceneActivation = true;

        await async.ToUniTask();

        Time.timeScale = 1f;

        IsSceneFadeIn?.Invoke();

        await FadeIn();

        Debug.Log("로딩끝");
         
        _panel.blocksRaycasts = false;

        _panel.gameObject.SetActive(false);

        _isLoading = false;
    }

    private async UniTask FadeOut()
    { 
        _time = 0;
         
        while (_time < _fadeInterval)
        {
            _time += Time.deltaTime;
            _panel.alpha = _time / _fadeInterval; 

            await UniTask.Yield();
        } 

        _time = 0;
        _panel.alpha = 1f;  
    }

    private async UniTask FadeIn()
    {  
        _time = _fadeInterval;

        while (_time > 0f)
        {
            _time -= Time.deltaTime;
            _panel.alpha = _time / _fadeInterval;

            await UniTask.Yield();
        }

        _time = 0;
        _panel.alpha = 0f; 
    }
    #endregion  
}
