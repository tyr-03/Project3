using UnityEngine;
using UnityEngine.Audio; 
 
public class CSoundManager : MonoBehaviour
{ 
    [SerializeField] private AudioMixer _mixer;
 
    public static CSoundManager Instance {get; private set;}

    public AudioMixer Mixer => _mixer;

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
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


   
}
