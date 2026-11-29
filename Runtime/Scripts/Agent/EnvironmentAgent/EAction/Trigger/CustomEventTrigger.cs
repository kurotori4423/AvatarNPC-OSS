
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{

    /// <summary>
    /// SendCustomEventで呼べるトリガー
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class CustomEventTrigger : IEActionTrigger
    {
        [SerializeField, Tooltip("トリガー成立時に実行するアクション")]
        private IEAction m_action;

        [SerializeField, Tooltip("トリガーを押したプレイヤーを通知しておくアクション")]
        private IEAction[] m_noticePlayerActions;

        private VRCPlayerApi m_invokePlayer = null;

        public void OnInvoke()
        {
            Debug.Log("CustomEventTrigger:OnInvoke");

            Networking.SetOwner(Networking.LocalPlayer, gameObject);

            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(InvokeGlobal));
        }

        public void InvokeGlobal()
        {
            Debug.Log("CustomEventTrigger:InvokeGlobal");

            // マネージャのオーナーの場合
            if (Networking.IsOwner(m_manager.gameObject))
            {
                m_invokePlayer = Networking.GetOwner(gameObject);
                var invokableAgents = OnTriggerFire();

                if(invokableAgents != null)
                {
                    // １つのエージェントに対して実行する場合
                    // ランダムに一人選択
                    var index = Random.Range(0, invokableAgents.Length);

                    foreach(var action in m_noticePlayerActions)
                    {
                        action.SetTargetPlayer(m_invokePlayer);
                    }

                    if (m_action != null) m_action.SetTargetPlayer(m_invokePlayer);
                    invokableAgents[index].AcceptTriggerAction(m_action);

                }
            }
        }

        public override IEAction GetNextAction(int agentID)
        {
            return m_action;
        }
    }
}