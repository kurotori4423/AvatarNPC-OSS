using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
#endif

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// プレイヤーが視界内に入ったときに発生するトリガー
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class FindPlayerTrigger : IEActionTrigger
    {
        [SerializeField, Tooltip("トリガー成立時に実行するアクション")]
        private IEAction m_findPlayerAction;

        [SerializeField, Tooltip("トリガーを押したプレイヤーを通知しておくアクション")]
        private IEAction[] m_noticePlayerActions;

        [SerializeField]
        float m_fov = 90.0f;
        [SerializeField]
        float m_radius = 1.0f;
        [SerializeField]
        float m_coolTime = 10.0f;

        VRCPlayerApi m_prevFollowPlayer = null;

        bool m_locked = false;
        float m_prevFollowerEndTime = 0;

        VRCPlayerApi m_targetPlayer = null;

        public override void SetupTrigger(EnvironmentAgentManager manager, int triggerID)
        {
            base.SetupTrigger(manager, triggerID);

            var collider = GetComponent<SphereCollider>();

            if (collider != null)
            {
                collider.radius = m_radius;
            }

        }

        public override void OnChangeActionUseState(int[] usedActions)
        {
            var usedActionStr = "";
            foreach(var action in  usedActions)
            {
                usedActionStr += action.ToString() + ",";
            }

            

            bool lockerActionUsed = false;

            if(m_lockerActions != null)
            {
                foreach(var action in m_lockerActions)
                {
                    if (action.IsLock) continue;

                    var actionID = action.ActionID;

                    for (int i = 0; i < usedActions.Length; i++)
                    {
                        if(actionID == usedActions[i])
                        {
                            lockerActionUsed = true;
                            break;
                        }
                    }

                    if(lockerActionUsed) break;
                }
            }



            // トリガーが利用可能になったとき（ロック指定アクションが全て使用可能な時）
            if(!lockerActionUsed)
            {
                if (m_locked)
                {

                    Debug.Log("FindPlayerTrigger UpdateCoolTime");
                    // クールタイムを更新する
                    m_prevFollowerEndTime = Time.time;
                    m_locked = false;
                }
            }
        }


        public void PlayerEnterCircle(VRCPlayerApi player)
        {
            if (Networking.IsOwner(m_manager.gameObject))
            {
                // 反応する視界内にいない場合は反応しない
                if (!IsWithinSector(player.GetPosition(), transform.position, transform.forward, m_fov)) return;

                if (player.Equals(m_prevFollowPlayer))
                {
                    // 前と同一プレイヤーの場合はクールタイムをクリアしているかチェック
                    if (Time.time - m_prevFollowerEndTime < m_coolTime) return;
                }

                // OnTriggerFireないでStartActionが呼ばれるのでそれより先にプレイヤーをセットする。
                m_targetPlayer = player;


                var invokableAgents = OnTriggerFire();

                if (invokableAgents != null)
                {
                    // １つのエージェントに対して実行する場合
                    // ランダムに一人選択
                    var index = Random.Range(0, invokableAgents.Length);

                    foreach(var action in m_noticePlayerActions)
                    {
                        action.SetTargetPlayer(m_targetPlayer);
                    }
                    
                    invokableAgents[index].AcceptTriggerAction(m_findPlayerAction);

                    m_prevFollowPlayer = m_targetPlayer;
                    m_locked = true;
                }
            }
        }

        private void Update()
        {
            if (m_manager == null) return;
            if (!Networking.IsOwner(m_manager.gameObject)) return;

            // ロック指定アクションが使用中の場合は判定を行わない。
            var usedAction = m_manager.GetCurrentUsingAction();

            for (int i = 0; i < m_lockerActions.Length; i++)
            {
                // エージェント部分は自分を含めたくないのでnullにしている
                if (!m_manager.ActionUsable(null, m_lockerActions[i], usedAction))
                {
                    return;
                }
            }

            var players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
            VRCPlayerApi.GetPlayers(players);

            // 範囲内で最も近いユーザーを探索する
            var minDistance = m_radius * m_radius;
            VRCPlayerApi nearestPlayer = null; 
            for(int i = 0; i < players.Length; i++)
            {
                if (Utilities.IsValid(players[i]))
                {
                    var distanceSqr = (players[i].GetPosition() - transform.position).sqrMagnitude;
                    
                    if (distanceSqr < minDistance)
                    {
                        minDistance = distanceSqr;
                        nearestPlayer = players[i];
                    }
                }
            }

            if (nearestPlayer != null)
            {
                // 無視対象のプレイヤーかどうかチェック
                if (!m_manager.PlayerTrackingDataProvider.IsIgnorePlayer(nearestPlayer.playerId))
                {
                    PlayerEnterCircle(nearestPlayer);
                }
            }
        }

        /// <summary>
        /// Y軸を無視した扇状の範囲内にオブジェクトが存在するかを判定する関数
        /// </summary>
        /// <param name="pointA">ターゲット</param>
        /// <param name="pointB">中心オブジェクト</param>
        /// <param name="forwardB">正面方向</param>
        /// <param name="p">角度</param>
        /// <returns></returns>
        private bool IsWithinSector(Vector3 pointA, Vector3 pointB, Vector3 forwardB, float p)
        {
            // Y座標を無視して距離を計算
            pointA.y = 0;
            pointB.y = 0;

            // BからAへのベクトルを計算
            Vector3 toA = (pointA - pointB).normalized;

            // 角度を計算
            float angleBetween = Vector3.Angle(forwardB, toA);

            return angleBetween <= p * 0.5f;
        }

        public override IEAction GetNextAction(int agentID)
        {
            return m_findPlayerAction;
        }
#if !COMPILER_UDONSHARP && UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            var color = Color.yellow;
            color.a = 0.2f;

            var forward = transform.forward;

            Handles.color = color;
            Handles.DrawSolidArc(transform.position, Vector3.up,  Quaternion.Euler(0,-m_fov/2,0) * forward, m_fov, m_radius);
        }
#endif
    }
}