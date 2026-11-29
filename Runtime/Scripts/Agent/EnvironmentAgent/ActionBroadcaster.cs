
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// アクションを全てのエージェントで実行可能にするコンポーネント
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ActionBroadcaster : UdonSharpBehaviour
    {
        [SerializeField, Tooltip("全てのエージェントで利用可能にするアクション\nこのアクションの子供のアクションも複製されます。")]
        IEAction m_action;

        [SerializeField, Tooltip("ここに指定したエージェントには実行されないようになります")]
        EnvironmentAgent[] m_ignoreAgentList;


        IEAction[] m_actions;

        IEAction[][] m_sequenceActionsList;

        IEAction[] m_allActions;

        bool[] m_ignoreAgentFlagList;

        public void Setup(EnvironmentAgent[] m_allAgents)
        {
            m_actions = new IEAction[m_allAgents.Length];

            m_ignoreAgentFlagList = new bool[m_allAgents.Length];

            m_sequenceActionsList = new IEAction[m_allAgents.Length][];
            int sequneceActionNum = 0;

            for(int i = 0; i < m_allAgents.Length; i++)
            {
                var action = Instantiate(m_action.gameObject, transform).GetComponent<IEAction>();
                action.gameObject.name = $"{m_action.gameObject.name}_{i + 1}";

                m_actions[i] = action;

                var usableAgents = new EnvironmentAgent[1];
                usableAgents[0] = m_allAgents[i];

                m_actions[i].UsableAgents = usableAgents;

                var sequenceActions = GetComponentsInChildrenWithoutSelf(action.gameObject);
                m_sequenceActionsList[i] = sequenceActions;
                sequneceActionNum += sequenceActions.Length;

                m_ignoreAgentFlagList[i] = IsContainIgnoreList(m_allAgents[i]);

            }

            // Sequenceアクションも含めてすべてリストに入れる。
            m_allActions = new IEAction[m_actions.Length + sequneceActionNum];

            var index = 0;

            foreach (var action in m_actions)
            {
                m_allActions[index] = action;
                index++;
            }

            foreach (var seqActions in m_sequenceActionsList)
            {
                foreach(var seqAction in seqActions)
                {
                    m_allActions[index] = seqAction;
                    index++;
                }
            }
        }

        /// <summary>
        /// IEActionのオブジェクトから自分自身を除く子供のIEActionのリストを取得する
        /// </summary>
        /// <param name="action"></param>
        /// <returns></returns>
        private IEAction[] GetComponentsInChildrenWithoutSelf(GameObject action)
        {
            var selfAction = action.GetComponent<IEAction>();

            var tmp = action.GetComponentsInChildren<IEAction>();

            var withoutSelfList = new IEAction[tmp.Length - 1];

            var index = 0;
            for(int i = 0; i < tmp.Length;i++)
            {
                if (!tmp[i].Equals(selfAction))
                {
                    withoutSelfList[index] = tmp[i];
                    index++;
                }
            }

            return withoutSelfList;
        }

        /// <summary>
        /// 無視リストに含まれたエージェントかどうか
        /// </summary>
        /// <returns></returns>
        private bool IsContainIgnoreList(EnvironmentAgent agent)
        {
            foreach(var ignoreAgent in m_ignoreAgentList)
            {
                if (ignoreAgent == null) continue;

                if(ignoreAgent.Equals(agent)) return true;
            }

            return false;
        }

        public IEAction[] GetAllActions()
        {
            return m_allActions;
        }

        /// <summary>
        /// 指定のエージェントID用のアクションを取得します。（無視リストに追加されているエージェントの場合はnulllを返します。）
        /// </summary>
        /// <param name="agentID"></param>
        /// <returns></returns>
        public IEAction GetActionForAgent(int agentID)
        {
            if (!m_ignoreAgentFlagList[agentID])
            {
                return m_actions[agentID];
            }
            else
            {
                return null;
            }
        }

        public IEAction GetTemplateAction()
        {
            return m_action;
        }

        public IEAction[] GetSequenceActionsForAgent(int agentID)
        {
            if (!m_ignoreAgentFlagList[agentID])
            {
                return m_sequenceActionsList[agentID];
            }
            else
            {
                return null;
            }
        }
    }
}