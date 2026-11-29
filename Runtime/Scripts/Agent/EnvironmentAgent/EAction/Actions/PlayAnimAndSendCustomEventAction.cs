using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// アニメーションを実行するアクション＋起動時にSendCustomEventを発火する
    /// </summary>
    public class PlayAnimAndSendCustomEventAction : PlayAnimAction
    {

        [SerializeField, Tooltip("発火対象のUdon")]
        private UdonBehaviour m_targetUdon;
        [SerializeField, Tooltip("関数名")]
        private string m_eventName;

        [SerializeField, Tooltip("発動遅延時間[s]")]
        private float m_delay = 0;

        [SerializeField, Tooltip("オーナーでだけ実行するかどうか")]
        private bool m_isOnlyOwner;

        private float m_fireTime = 0;

        private bool m_isFired = false;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if (Mathf.Approximately(m_delay, 0))
            {
                if (m_isOnlyOwner)
                {
                    if (Networking.IsOwner(agent.gameObject))
                    {
                        m_targetUdon.SendCustomEvent(m_eventName);
                    }
                }
                else
                {
                    m_targetUdon.SendCustomEvent(m_eventName);
                }
                m_isFired = true;
            }
            else
            {
                m_fireTime = Time.time + m_delay;
                m_isFired = false;
            }


        }

        public override void OwnerUpdate()
        {
            base.OwnerUpdate();

            if (m_fireTime < Time.time && !m_isFired)
            {
                m_targetUdon.SendCustomEvent(m_eventName);
                m_isFired = true;
            }
        }

        public override void ClientUpdate()
        {
            base.ClientUpdate();

            if (m_isOnlyOwner) return;

            if (m_fireTime < Time.time && !m_isFired)
            {
                m_targetUdon.SendCustomEvent(m_eventName);
                m_isFired = true;
            }
        }
    }
}