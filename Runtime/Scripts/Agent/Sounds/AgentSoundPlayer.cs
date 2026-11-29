
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC
{
    /// <summary>
    /// エージェントの音声周り
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class AgentSoundPlayer : UdonSharpBehaviour
    {
        [SerializeField]
        private AudioSource m_audioSource;

        [SerializeField]
        private AudioClip[] m_audioClips;

        public void PlaySound(int m_clipID)
        {
            if(m_clipID > 0 && m_clipID < m_audioClips.Length)
            {
                m_audioSource.PlayOneShot(m_audioClips[m_clipID]);
            }
        }
    }
}