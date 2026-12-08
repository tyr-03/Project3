using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// [테스트용] 플레이 중 키를 누르면 다른 테스트 씬으로 이동 (빌드 세팅에 씬을 추가하지 않아도 에디터에서 동작)
/// DontDestroyOnLoad 매니저(파티 / 장비 / DB)가 그대로 넘어가는지 확인하는 용도
/// </summary>
public class CTestSceneJump : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private string _scenePath = "Assets/Scenes/TestCombat.unity";
    [SerializeField] private KeyCode _key = KeyCode.F1;
    #endregion

    #region 이벤트 함수
    private void Update()
    {
        if (Input.GetKeyDown(_key))
        {
            Jump();
        }
    }
    #endregion

    #region 커스텀 (public)
    [ContextMenu("Jump")]
    public void Jump()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(_scenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(System.IO.Path.GetFileNameWithoutExtension(_scenePath));
#endif
    }
    #endregion
}
