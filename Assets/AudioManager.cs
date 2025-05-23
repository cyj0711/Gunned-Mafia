using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : Singleton<AudioManager>
{
    [SerializeField]
    AudioSource m_vAudioSource;

    [SerializeField]
    AudioClip m_vRoundStartClip;
    [SerializeField]
    AudioClip m_vRoundOverClip;

    public void PlayRoundStart()
    {
        m_vAudioSource.PlayOneShot(m_vRoundStartClip);
    }

    public void PlayRoundOver()
    {
        m_vAudioSource.PlayOneShot(m_vRoundOverClip);
    }
}
