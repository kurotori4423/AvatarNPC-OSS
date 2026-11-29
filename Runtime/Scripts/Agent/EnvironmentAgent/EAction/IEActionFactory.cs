
using Kurotori.UdonNPC;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{

    /// <summary>
    /// アクションを生成してエージェントに渡す
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class IEActionFactory : UdonSharpBehaviour
    {
        [SerializeField]
        IEAction m_action;

        [SerializeField, Tooltip("環境によって呼ばれるアクションかどうか？")]
        public bool IsEnvironmentAction = true;

        [SerializeField, Tooltip("このアクションを使えるのは同時に一人だけかどうか？")]
        bool m_IsSingleOnly = true;

        [HideInInspector]
        public int ActionID;

        IEAction[] m_actions;
        

        /// <summary>
        /// 現在有効になっているアクションの数
        /// </summary>
        private int m_enableActionCount = 0;

        public void Setup(int id, int agentNum)
        {
            Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEActionFactory Setup({id}, {agentNum})");

            ActionID = id;

            if(m_IsSingleOnly)
            {
            }
            else
            {
                // アクションを同時に全員使える

                // 人数分のアクションをあらかじめ生成

                m_actions = new IEAction[agentNum];

                for(int i =0; i < agentNum; i++)
                {
                    var action = Instantiate(m_action.gameObject, transform).GetComponent<IEAction>();
                    action.gameObject.name = $"{m_action.gameObject.name}_{i+1}";

                    m_actions[i] = action;
                }
            }
        }

        public bool IsSingleOnly()
        {
            return m_IsSingleOnly;
        }

        public IEAction GetAction(int agentID)
        {
            if(m_IsSingleOnly)
            {
                return m_action;
            }
            else
            {
                return m_actions[agentID];
            }
        }

        public void OnDestroyAction(IEAction action)
        {
            Destroy(action.gameObject);
            m_enableActionCount--;
        }

        //public bool CanUse()
        //{
        //    if(m_IsSingleOnly)
        //    {
        //        return m_action.CanUse();
        //    }
        //    else
        //    {
        //        return true;
        //    }
        //}

        
    }
}
