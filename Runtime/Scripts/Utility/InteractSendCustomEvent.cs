
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;


namespace Kurotori.UdonNPC
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class InteractSendCustomEvent : UdonSharpBehaviour
    {
        [SerializeField]
        UdonBehaviour m_udon;
        [SerializeField]
        string m_eventName;
        public override void Interact()
        {
            m_udon.SendCustomEvent(m_eventName);
        }
    }
}