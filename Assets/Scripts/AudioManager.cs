using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    public AudioSource musicSource;
    public AudioSource sfxSource;

    public AudioClip musicLoop;
    public AudioClip sfxSuccess;
    public AudioClip sfxFail;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource && musicLoop)
        {
            musicSource.clip = musicLoop;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    public void PlaySuccess()
    {
        if (sfxSource && sfxSuccess)
            sfxSource.PlayOneShot(sfxSuccess);
    }

    public void PlayFail()
    {
        if (sfxSource && sfxFail)
            sfxSource.PlayOneShot(sfxFail);
    }
}