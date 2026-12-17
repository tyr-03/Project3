using System.Collections.Generic; 
using UnityEngine;

[CreateAssetMenu(menuName = "SoundSO/SoundClipSO",fileName = "SoundClipSO")]
public class CSoundClipSO : ScriptableObject
{ 
    [SerializeField] protected List<AudioClip> _audioSource;
    [SerializeField] protected List<string> _name;

    protected Dictionary<string, AudioClip> _clips = new();

    public Dictionary<string, AudioClip> Clips => _clips;
     
    public void InitDi()
    {
        if (_clips == null || _audioSource == null || _name == null)
        {
            Debug.Log("필드 확인");
            return;

        }
        //공백이 있으면 제거 
        for (int i = _name.Count - 1; i >= 0; i--)
        {
            if (string.IsNullOrWhiteSpace(_name[i]))
            {
                _name.RemoveAt(i);
            }
        }

        if (_audioSource.Count != _name.Count)
        {
            Debug.Log("오디오 소스와 이름의 갯수가 다름");
            return;
        }

        _clips.Clear();

        for (int i = 0; i < _audioSource.Count; i++)
        {
            if (_clips.ContainsKey(_name[i]) || _clips.ContainsValue(_audioSource[i]))
            {
                Debug.Log("이름이나 오디오가 중복되었다");
                return;
            }

            _clips.Add(_name[i], _audioSource[i]);
        }
    }
 
}
    
   
