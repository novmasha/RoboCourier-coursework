using UnityEngine;

public class WeatherAndDayNightController : MonoBehaviour
{
    [Header("Particle Systems")]
    public ParticleSystem rainParticles;
    public ParticleSystem snowParticles;
    public AudioClip snow;
    public AudioClip rain;
    private AudioSource audioSource;


    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        StopAllEffects();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha4)) 
        {
            ToggleRain();
        }
        if (Input.GetKeyDown(KeyCode.Alpha5)) 
        {
            ToggleSnow();
        }

    }

    void ToggleRain()
    {
        if (rainParticles != null)
        {
            if (rainParticles.isPlaying)
            {
                rainParticles.Stop();
                audioSource.Stop();
            }
            else
            {
                StopSnow();
                rainParticles.Play();
                audioSource.PlayOneShot(rain, 1.0f);
            }
        }
        else
        {
            Debug.LogWarning("Rain Particles не назначены!");
        }
    }

    void ToggleSnow()
    {
        if (snowParticles != null)
        {
            if (snowParticles.isPlaying)
            {
                snowParticles.Stop();
                audioSource.Stop();
            }
            else
            {
                StopRain();
                snowParticles.Play();
                audioSource.PlayOneShot(snow, 1.0f);
            }
        }
        else
        {
            Debug.LogWarning("Snow Particles не назначены!");
        }
    }

    void StopRain()
    {
        if (rainParticles != null && rainParticles.isPlaying)
        {
            rainParticles.Stop();
            audioSource.Stop();
        }
    }

    void StopSnow()
    {
        if (snowParticles != null && snowParticles.isPlaying)
        {
            snowParticles.Stop();
            audioSource.Stop();
        }
    }

    void StopAllEffects()
    {
        StopRain();
        StopSnow();
    }

}