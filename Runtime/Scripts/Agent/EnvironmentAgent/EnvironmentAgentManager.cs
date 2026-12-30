
using TMPro;
using UdonSharp;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// 環境型エージェントに環境情報を提供するマネージャクラス
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EnvironmentAgentManager : UdonSharpBehaviour
    {
        [SerializeField, Tooltip("登録アクション")]
        public IEAction[] m_registerdActions;
        [SerializeField, Tooltip("登録全体アクション")]
        public ActionBroadcaster[] m_registerdActionBroadcaster;

        [SerializeField]
        public IEActionTrigger[] m_actionTriggers;

        [SerializeField]
        public EnvironmentAgent[] m_agents;

        [SerializeField]
        LocomotionsManager m_locomotionManager;
        [SerializeField]
        public PlayerAdvancedTrackingDataProvider PlayerTrackingDataProvider;

        [SerializeField, Tooltip("エージェントの衝突判定で無視するコライダーのリスト")]
        public Collider[] IgnoreColliders;

        [SerializeField]
        TextMeshProUGUI m_versionView;
        [SerializeField]
        TextAsset m_versionText;

        IEAction[] m_allActions;

        ILocomotion[] locomotions;

        /// <summary>
        /// デバッグ表示のオンオフ
        /// </summary>
        private bool m_debugDisplayEnabled = false;

        private void Start()
        {
            if(m_versionView != null && m_versionText != null) 
            {
                m_versionView.text = $"ver.{m_versionText.text}";
            }

            locomotions = new ILocomotion[m_agents.Length];

            for(int i = 0; i < m_agents.Length; i++)
            {
                locomotions[i] = m_agents[i].GetLocomotion();
                locomotions[i].SetAgentManager(this);
            }

            m_locomotionManager.Setup(locomotions);

            

            // 全体化アクションのセットアップ処理
            for (int i = 0; i < m_registerdActionBroadcaster.Length; i++)
            {
                m_registerdActionBroadcaster[i].Setup(m_agents);
            }

            var broadcastActionNum = 0;
            foreach(var broadCast in m_registerdActionBroadcaster)
            {
                broadcastActionNum += broadCast.GetAllActions().Length;
            }

            // 全てのアクションを格納できるサイズで配列を作る
            var allActionNum = m_registerdActions.Length + broadcastActionNum;
            m_allActions = new IEAction[allActionNum];

           
            // 全てのアクションを登録していく
            int index = 0;

            foreach(var action in m_registerdActions)
            {
                m_allActions[index] = action;

                m_allActions[index].ActionID = index;
                m_allActions[index].SetAgentManager(this);
                m_allActions[index].Initialize();
                ++index;
            }

            foreach(var actionBroadcaster in m_registerdActionBroadcaster)
            {
                var actions = actionBroadcaster.GetAllActions();
                foreach(var action in actions)
                {
                    m_allActions[index] = action;
                    m_allActions[index].ActionID = index;
                    m_allActions[index].SetAgentManager(this);
                    m_allActions[index].Initialize();
                    ++index;
                }
            }

            for (int i = 0; i < m_actionTriggers.Length; i++)
            {
                m_actionTriggers[i].SetupTrigger(this, i);
            }

            for (int i = 0; i < m_agents.Length; i++)
            {
                m_agents[i].Setup(i,this);
            }

            // デバッグ表示の状態を更新
            foreach (var locomotion in locomotions)
            {
                locomotion.ChangeDebugDisplay(m_debugDisplayEnabled);
            }

            foreach (var agent in m_agents)
            {
                agent.ChangeDebugDisplay(m_debugDisplayEnabled);
            }
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if(player.isLocal)
            {
                // 最初の行動を設定する
                for(int i = 0; i < m_agents.Length;i++)
                {
                    // あらかじめ決められた初回アクションがある場合、先に処理して使用状態にする。
                    m_agents[i].StartFirstAction();
                }

                for(int i = 0; i < m_agents.Length;i++)
                {
                    // その後初回アクションがないエージェントは、ランダムで選択する。
                    m_agents[i].SelectFirstAction();
                }
            }
        }

        /// <summary>
        /// トリガーが実行可能なエージェントをリストアップする
        /// </summary>
        /// <param name="trigger">トリガー</param>
        /// <returns>トリガーが実行可能なエージェントのリスト。いない場合はnullが返却されます。</returns>
        public EnvironmentAgent[] GetTriggerInvokableAgent(IEActionTrigger trigger)
        {

            EnvironmentAgent[] invokableAgents = new EnvironmentAgent[m_agents.Length];
            var invokableAgentNum = 0;

            for(int i = 0; i < m_agents.Length; i++)
            {
                if(trigger.TriggerAgent == null || trigger.TriggerAgent.Equals(m_agents[i]))
                {
                    if (m_agents[i].CheckTriggerActionInvokable(trigger))
                    {
                        invokableAgents[invokableAgentNum] = m_agents[i];
                        invokableAgentNum++;
                    }
                }
            }

            if(invokableAgentNum == 0)
            {
                return null;
            }
            else
            {
                EnvironmentAgent[] returnList = new EnvironmentAgent[invokableAgentNum];

                for(int i = 0; i <  returnList.Length; i++)
                {
                    returnList[i] = invokableAgents[i];
                }

                return returnList;
            }
        }


        /// <summary>
        /// どれかのエージェントのアクションIDが変化したとき
        /// </summary>
        public void OnChangeActionID()
        {
            // アクションの使用状況の変化をトリガーに通知する
            var usedActionList = GetCurrentUsingAction();

            for(int i = 0; i < m_actionTriggers.Length;  i++)
            {
                m_actionTriggers[i].OnChangeActionUseState(usedActionList);
            }
        }

        /// <summary>
        /// IDからアクションを取得
        /// </summary>
        /// <param name="actionID"></param>
        /// <returns>対応するアクション。IDが範囲外の場合はnullが返却されます。</returns>
        public IEAction GetActionFromID(int actionID)
        {
            if(actionID < 0)
            {
                return null;
            }

            if (m_allActions == null || actionID >= m_allActions.Length)
            {
                Debug.LogWarning($"EnvironmentAgentManager:[{this.name}] GetActionFromID ActionID [{actionID}] is out of range.");
                return null;
            }

            return m_allActions[actionID];
        }

        public int GetAgentNum()
        {
            return m_agents.Length;
        }

        public EnvironmentAgent[] GetEnvironmentAgent()
        {
            return m_agents;
        }

        /// <summary>
        /// 現在利用可能な環境アクションを取得する
        /// </summary>
        /// <param name="agent"></param>
        /// <returns></returns>
        public IEAction[] GetUsableEnvronmentActions(EnvironmentAgent agent)
        {
            int usableActionNum = 0;

            var usedActionList = GetCurrentUsingAction();

            foreach(var action in m_allActions)
            {
                // アクションが利用可能で、環境アクション
                // かつ使用可能エージェントが指定されていないか、同じな場合は利用可能
                if(ActionUsable(agent, action, usedActionList) && action.IsEnvironmentAction)
                {
                    usableActionNum++;
                }
            }

            if(usableActionNum == 0)
            {
                return null;
            }

            IEAction[] m_usableActions = new IEAction[usableActionNum];

            int index = 0;
            foreach (var action in m_allActions)
            {
                // アクションが利用可能で、環境アクション
                // かつ使用可能エージェントが指定されていないか、同じな場合は利用可能
                if (ActionUsable(agent, action, usedActionList) && action.IsEnvironmentAction)
                {
                    m_usableActions[index] = action;
                    index++;
                }
            }

            return m_usableActions;
        }

        /// <summary>
        /// 使用中アクションIDリストからアクションが使用可能かチェックする
        /// </summary>
        /// <param name="agent">使用しようとしているエージェント</param>
        /// <param name="action">使用可能かチェックするアクション</param>
        /// <param name="usedActionIDList">使用中アクションIDリスト</param>
        /// <returns></returns>
        public bool ActionUsable( EnvironmentAgent agent, IEAction action, int[] usedActionIDList)
        {
            // actionがnullなら使用不可
            if (action == null) return false;

            var actionID = action.ActionID;

            if (!action.IsUsable(agent))
            {
                return false;
            }

            if (agent != null)
            {
                // 使用中エージェントが使用しようとしているエージェントと同じだった場合は利用可能
                if (usedActionIDList[agent.GetAgentID()] == actionID) return true;
            }

            for(int i = 0; i < usedActionIDList.Length; i++)
            {
                if(actionID == usedActionIDList[i])
                {
                    // 現在使用中だった場合
                    Debug.Log("EnvAgent: ActionIsUsed");
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 現在利用中のアクションのIDリストを取得する
        /// </summary>
        /// <returns>使用中のアクションIDリスト、エージェントのID順になっている</returns>
        public int[] GetCurrentUsingAction()
        {
            int[] usedActionList = new int[m_agents.Length];

            // エージェントから現在使用しているアクションのIDを収集
            for(int i = 0; i < m_agents.Length; i++)
            {
                usedActionList[i] = m_agents[i].CurrentActionID;
            }

            return usedActionList;
        }

        /// <summary>
        /// 現在予約されているアクションのIDリストを取得する
        /// </summary>
        /// <returns>予約中のアクションIDリスト、エージェントのID順になっている</returns>
        public int[] GetCurrentReservedAction()
        {
            int[] reservedActionList = new int[m_agents.Length];

            for(int i = 0; i < m_agents.Length; i++)
            {
                reservedActionList[i] = m_agents[i].NextReservedActionID;
            }

            return reservedActionList;
        }

        public void ToggleDebugDisplay()
        {
            m_debugDisplayEnabled = !m_debugDisplayEnabled;
            foreach (var locomotion in locomotions)
            {
                locomotion.ChangeDebugDisplay(m_debugDisplayEnabled);
                
            }

            foreach(var agent in m_agents)
            {
                agent.ChangeDebugDisplay(m_debugDisplayEnabled);
                agent.m_syncer.ChangeDebugDisplay(m_debugDisplayEnabled);
            }
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            foreach(var action in m_allActions)
            {
                action.OnManagerOwnerChanged(player);
            }
        }
    }
}