using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Rain : MonoBehaviour
{
    private ParticleSystem _ps;
    private bool _isRain = false;
    public AudioSource rainSource;
    public AudioClip rain;

    void Start()
    {
        _ps = GetComponent<ParticleSystem>();
        StartCoroutine(Weather());
    }

    IEnumerator Weather()
    {
        while (true)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(10f, 15f));

            if (_isRain)
            {
                _ps.Stop();
                rainSource.Stop();
            }
            else
            {
                _ps.Play();
                rainSource.clip = rain;
                rainSource.loop = true;
                rainSource.Play();
            }

            _isRain = !_isRain;
        }
    }
}
