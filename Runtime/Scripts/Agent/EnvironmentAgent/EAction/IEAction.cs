
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// 環境型エージェント用アクション
    /// </summary>
    public class IEAction : UdonSharpBehaviour
    {
        [HideInInspector]
        public int ActionID = 0;

        [SerializeField, Tooltip("環境アクションかどうか")]
        public bool IsEnvironmentAction = true;

        [SerializeField, Tooltip("このアクションを実行できるエージェント（指定がない場合は全員が実行可能）")]
        public EnvironmentAgent[] UsableAgents;


        [SerializeField,Tooltip("次に行うアクション")]
        protected IEAction m_nextAction;

        [SerializeField, Tooltip("キャンセル時に行うアクション")]
        protected IEAction m_cancelAction;

        [SerializeField, Tooltip("キャンセル可能かどうか")]
        public bool m_IsCancelable = true;

        [Space]

        /// <summary>
        /// アクションを使用中のエージェント
        /// </summary>
        [HideInInspector]
        public EnvironmentAgent m_userAgent = null;

        /// <summary>
        /// 使用不可にする
        /// </summary>
        [HideInInspector]
        public bool IsLock = false;

        /// <summary>
        /// ターゲットとなるプレイヤー情報
        /// </summary>
        protected VRCPlayerApi m_targetPlayer = null;

        /// <summary>
        /// エージェントマネージャ
        /// </summary>
        protected EnvironmentAgentManager m_environmentAgentManager;

        public void SetAgentManager(EnvironmentAgentManager environmentAgentManager)
        {
            m_environmentAgentManager = environmentAgentManager;
        }

        /// <summary>
        /// アクションの初期化処理
        /// </summary>
        public virtual void Initialize()
        {

        }

        /// <summary>
        /// キャンセル可能かどうか
        /// </summary>
        /// <returns></returns>
        public virtual bool IsCancelable()
        {
            return m_IsCancelable;
        }

        public virtual IEAction GetNextAction()
        {
            return m_nextAction;
        }
        public EnvironmentAgent GetUserAgent()
        {
            return m_userAgent;
        }

        /// <summary>
        /// 実行中のアクションをキャンセルする（オーナーでのみ実行）
        /// </summary>
        public virtual void CancelAction()
        {
            if (m_userAgent != null)
            {
                m_userAgent.OnCancelAction();
            }
        }

        /// <summary>
        /// アクションの開始処理（オーナー、クライアント両方で呼ばれる）
        /// </summary>
        /// <param name="agent"></param>
        public virtual void StartAction(EnvironmentAgent agent)
        {
            
            m_userAgent = agent;
        }

        /// <summary>
        /// アクションのアップデート処理（オーナー）
        /// </summary>
        public virtual void OwnerUpdate()
        {

        }

        /// <summary>
        /// アクションのアップデート処理（クライアント）
        /// </summary>
        public virtual void ClientUpdate()
        {

        }

        /// <summary>
        /// 目的地に到着したときに発火（ローカル発火）
        /// </summary>
        public virtual void OnArrived()
        {
            Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEAction[{this.name}] OnArrived Base");
        }

        /// <summary>
        /// アクションの終了処理（ローカルで処理される）
        /// </summary>
        public virtual void OnEndAction()
        {
            Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEAction[{this.name}] OnEndAction");

            if (m_userAgent != null)
            {
                m_userAgent.OnEndAction();
            }
        }

        public virtual void OnEndActionClient()
        {

        }

        /// <summary>
        /// 利用可能かどうか
        /// </summary>
        /// <param name="agent">利用しようとしているエージェント（null許容）</param>
        /// <returns></returns>
        public virtual bool IsUsable(EnvironmentAgent agent)
        {

            // 使用中のエージェントが不在か使用中のエージェントと利用しようとしているエージェントが同じの場合
            bool b1 = (m_userAgent == null || m_userAgent.Equals(agent));

            // 利用可能エージェントがNullまたは利用可能エージェント
            bool b2 = false;
            
            if (agent == null)
            {
                // 利用しようとしているエージェントがnullの場合は利用可能エージェントかどうか判定しない。
                b2 = true;
            }
            else
            {
                // 使用中しようとしているエージェントが利用可能エージェントか利用可能エージェントが存在しない場合

                b2 = IsUsableAgent(agent);
            }

            // 利用可能
            return b1 && b2 && !IsLock;
        }

        /// <summary>
        /// 利用可能なエージェントか調べる
        /// </summary>
        /// <param name="agent"></param>
        /// <returns></returns>
        public bool IsUsableAgent(EnvironmentAgent agent)
        {
            if(UsableAgents == null || UsableAgents.Length == 0)
            {
                // 設定されてなけば利用可能
                return true;
            }

            bool isNull = true;
            foreach(var usableAgent in UsableAgents)
            {
                if (usableAgent != null) 
                { 
                    isNull = false;
                    break;
                }
            }

            // 要素すべてがnullなら利用可能
            if(isNull)
            {
                return true;
            }

            // リストに指定されたエージェントが入っていれば利用可能
            foreach(var usableAgent in UsableAgents)
            {
                if(usableAgent != null && usableAgent.Equals(agent))
                {
                    return true;
                }
            }

            return false;
        }


        public virtual void OnChangeActionState(int actionState)
        {

        }

        public IEAction GetCancelAction()
        {
            return m_cancelAction;
        }

        public void SetTargetPlayer(VRCPlayerApi player)
        {
            m_targetPlayer = player;
        }

        /// <summary>
        /// AvatarNPCを管理するオーナーが変化したときの処理
        /// </summary>
        /// <param name="owner"></param>
        public virtual void OnManagerOwnerChanged(VRCPlayerApi owner)
        {

        }

        /// <summary>
        /// アクション指定のLookAtPointを取得する。
        /// </summary>
        /// <returns></returns>
        public virtual Vector3 GetActionLookAtPoint()
        {
            return Vector3.zero;
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        protected virtual void OnDrawGizmos()
        {
        }

        public virtual void AgentSetup(EnvironmentAgent agent)
        {
            
        }
#endif

    }

}
