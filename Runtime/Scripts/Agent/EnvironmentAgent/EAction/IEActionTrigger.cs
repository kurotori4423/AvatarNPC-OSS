
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{

    public class IEActionTrigger : UdonSharpBehaviour
    {
        protected EnvironmentAgentManager m_manager;

        int m_triggerID = 0;

        [SerializeField, Tooltip("このトリガーが発動するエージェント(指定しない場合は全員に発動権がある)")]
        public EnvironmentAgent TriggerAgent;

        [SerializeField, Tooltip("ここに登録されているアクションが使用中の場合はトリガーの発動をロックします")]
        protected IEAction[] m_lockerActions;

        public virtual void SetupTrigger(EnvironmentAgentManager manager, int triggerID)
        {
            Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEActionTrigger Setup({triggerID})");

            m_triggerID = triggerID;
            m_manager = manager;
        }

        /// <summary>
        /// トリガーの条件が満たされたとき
        /// </summary>
        /// <returns>トリガーが発動できるエージェントのリスト</returns>
        public virtual EnvironmentAgent[] OnTriggerFire()
        {
            var usedActions = m_manager.GetCurrentUsingAction();
            var reservedActions = m_manager.GetCurrentReservedAction();

            if (m_lockerActions != null)
            {
                // 登録したアクションのうちどれかが使用中、もしくは予約中ならトリガーを発火しない
                foreach (var action in m_lockerActions)
                {
                    if(!m_manager.ActionUsable(null, action, usedActions))
                    {
                        return null;
                    }

                    if(!m_manager.ActionUsable(null, action, reservedActions))
                    {
                        return null;
                    }
                }
            }

            if(m_manager != null)
            {
                var invokableAgents = m_manager.GetTriggerInvokableAgent(this);

                return invokableAgents;
            }

            return null;
        }

        public virtual void OnChangeActionUseState(int[] usedActions)
        {

        }

        public virtual IEAction GetNextAction(int agentID)
        {
            Debug.LogError("トリガーのNextActionが指定されていません。必ずGetNextActionをオーバーライドしてください。");
            return null;
        }
    }
}