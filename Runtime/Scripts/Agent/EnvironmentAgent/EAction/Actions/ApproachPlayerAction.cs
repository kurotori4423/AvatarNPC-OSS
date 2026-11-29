
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// プレイヤーにアプローチを行うアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ApproachPlayerAction : IEAction
    {
        /// <summary>
        /// 近づくプレイヤー
        /// </summary>
        //private VRCPlayerApi m_targetPlayer;

        [SerializeField, Tooltip("アイコンタクト時に使用するヘッドボーン")]
        private Transform m_headTarget;

        [SerializeField, Tooltip("近づくのをやめる距離")]
        private float m_stopDistance = 1.0f;
        [SerializeField, Tooltip("はなれたときに再度追跡を開始する距離")]
        private float m_aproachDistance = 1.5f;
        [SerializeField, Tooltip("近づくときに走り出す距離")]
        private float m_runDistance = 5.0f;

        [SerializeField, Tooltip("興味を失う距離")]
        private float m_lostDistance = 10.0f;

        [SerializeField, Tooltip("近づいてから興味を失うまでの時間")]
        private float m_intarestingTime = 10.0f;

        [SerializeField, Tooltip("アイコンタクトが取れたときだけ追跡する")]
        private bool m_eyeContact = false;

        [SerializeField, Tooltip("アイコンタクトを確認する猶予時間")]
        private float m_eyeContactLimitTime = 10.0f;
        [SerializeField, Tooltip("アイコンタクトが成立するために見続ける時間")]
        private float m_eyeContactSuccessTime = 3.0f;
        [SerializeField, Tooltip("アイコンタクト判定角度")]
        private float m_eyeContactAngle = 30.0f;

        private float m_aproachStartTime = 0.0f;

        private float m_eyeContactCheckStartTime = 0.0f;

        private float m_eyeContactCounter = 0.0f;

        /// <summary>
        /// アイコンタクトが取れているかどうか
        /// </summary>
        private bool m_eyeContacted = false;

        /// <summary>
        /// 接近の完了が一回完了したかどうか
        /// </summary>
        private bool m_approachFirstComplete = false;

        private bool m_approachComplete = false;

        private PlayerAdvancedTrackingDataProvider m_playerDataProvider;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            Debug.Log($"StartAction: SetAgent: {agent != null}");

            m_playerDataProvider = m_userAgent.GetManager().PlayerTrackingDataProvider;

            m_approachFirstComplete = false;
            m_approachComplete = false;
            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.ActionState = 0;

                if (!Utilities.IsValid(m_targetPlayer))
                {
                    // 対象がいなかったら終了
                    SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
                }
                else
                {
                    if(m_eyeContact)
                    {
                        m_userAgent.ActionState = 0;

                        // いったん立ち止まる
                        m_userAgent.LocomotionStop = true;
                        m_userAgent.SetDestination(GetDestinationPlayer(m_targetPlayer.GetPosition(), m_userAgent.GetLocomotion().transform.position));
                        m_userAgent.LookAtTarget = m_targetPlayer.playerId;
                        m_userAgent.LookAtBlendRate = 1.0f;

                        // アイコンタクトチェックタイマーを開始
                        m_eyeContactCheckStartTime = Time.time;
                        m_eyeContactCounter = 0.0f;
                    }
                    else
                    {
                        // いきなり追跡フェーズから
                        m_userAgent.ActionState = 1;

                        m_userAgent.SetDestination(GetDestinationPlayer(m_targetPlayer.GetPosition(), m_userAgent.GetLocomotion().transform.position));
                        m_userAgent.LocomotionStop = false;
                        m_userAgent.ReturnIdleAnimState(0.25f, 0);

                        m_userAgent.LookAtTarget = m_targetPlayer.playerId;
                        m_userAgent.LookAtBlendRate = 1.0f;
                    }
                }
            }
        }

        public override void OwnerUpdate()
        {
            if(Utilities.IsValid(m_targetPlayer))
            {
                switch (m_userAgent.ActionState)
                {
                    case 0:
                        // アイコンタクトフェーズ
                        {
                            var targetPlayerPos = m_targetPlayer.GetPosition();
                            var locomoterTransform = m_userAgent.GetLocomotion().transform;
                            var agentPos = locomoterTransform.position;
                            var targetDistance = (targetPlayerPos - agentPos).sqrMagnitude;

                            // 興味を失う距離まで離れていたら終了
                            if (targetDistance > m_lostDistance * m_lostDistance)
                            {
                                EndAction();
                                return;
                            }

                            // 視界外にでたら終了
                            if(!IsWithinSector(targetPlayerPos, agentPos, locomoterTransform.forward, 270.0f))
                            {
                                EndAction();
                                return;
                            }

                            // プレイヤーがこちらを向いているかチェックする

                            var playerHeadDir = m_playerDataProvider.GetPlayerHeadDir(m_targetPlayer);

                            var agentHead = m_headTarget;

                            var toAgentDir = agentHead.position - m_targetPlayer.GetBonePosition(HumanBodyBones.Head);

                            var angle = Vector3.Angle(toAgentDir, playerHeadDir);

                            if (angle < m_eyeContactAngle)
                            {
                                m_userAgent.FacialState = (int)FacialType.Joy;

                                if (m_eyeContacted)
                                {
                                    m_eyeContactCounter += Time.deltaTime;

                                    if (m_eyeContactCounter > m_eyeContactSuccessTime)
                                    {
                                        // アイコンタクト成功、追跡フェーズに入る
                                        m_userAgent.ActionState = 1;
                                        m_userAgent.FacialState = (int)FacialType.Neutral;
                                    }
                                }

                                m_eyeContacted = true;

                            }
                            else
                            {
                                m_eyeContacted = false;

                                m_userAgent.FacialState = (int)FacialType.Neutral;

                                if (Time.time - m_eyeContactCheckStartTime > m_eyeContactLimitTime)
                                {
                                    // アイコンタクトのタイムリミットを過ぎた場合
                                    EndAction();
                                    return;
                                }
                            }
                        }
                        break;
                    case 1:
                        // 追跡フェーズ
                        {

                            var locomotion = m_userAgent.GetLocomotion();
                            var agentPos = locomotion.transform.position;
                            var playerPos = m_targetPlayer.GetPosition();
                            var currentDestination = locomotion.GetDestination();

                            var distance = (currentDestination - playerPos).magnitude;

                            var distance2 = (agentPos - playerPos).magnitude;

                            if(distance2 > m_lostDistance)
                            {
                                EndAction();
                                return;
                            }

                            if(distance2 > m_runDistance)
                            {
                                m_userAgent.MoveSpeed = m_userAgent.RunSpeed;
                            }
                            else
                            {
                                m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                            }

                            if (m_approachComplete)
                            {
                                if (distance > m_aproachDistance)
                                {
                                    // プレイヤーの近傍座標を取得する
                                    m_userAgent.SetDestination(GetDestinationPlayer(playerPos, agentPos));
                                    m_userAgent.LocomotionStop = false;
                                    m_approachComplete = false;
                                }
                            }
                            else
                            {
                                if (distance > m_aproachDistance)
                                {
                                    // プレイヤーの近傍座標を取得する
                                    m_userAgent.SetDestination(GetDestinationPlayer(playerPos, agentPos));
                                    m_userAgent.LocomotionStop = false;
                                }
                                else if (distance2 > distance)
                                {
                                    // プレイヤーの近傍座標を取得する
                                    m_userAgent.SetDestination(GetDestinationPlayer(playerPos, agentPos));
                                    m_userAgent.LocomotionStop = false;
                                }
                            }

                            if (m_approachFirstComplete)
                            {
                                var time = Time.time - m_aproachStartTime;

                                if (time > m_intarestingTime)
                                {
                                    EndAction();
                                }
                            }
                        }
                        break;
                }
            }
            else
            {
                Debug.Log("StartAction: targetNotfound");
                EndAction();
            }
        }

        void EndAction()
        {
            m_userAgent.LocomotionStop = false;
            m_userAgent.ActionState = 0;

            m_userAgent.LookAtTarget = 0;
            m_userAgent.LookAtBlendRate = 0.0f;
            m_userAgent.FacialState = (int)FacialType.Neutral;

            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            OnEndAction();
            m_targetPlayer = null;
        }


        public override void OnArrived()
        {
            if(Networking.IsOwner(m_userAgent.gameObject))
            {
                // 最初の接近が成功したときの時間を記録
                if(!m_approachFirstComplete)
                {
                    m_aproachStartTime = Time.time;
                    m_approachFirstComplete = true;
                }
                m_approachComplete = true;
                m_userAgent.LocomotionStop = true;

                m_userAgent.SetDestination(m_userAgent.GetLocomotion().transform.position);
            }
        }

        public override void OnChangeActionState(int actionState)
        {
            if(actionState == 1) 
            {
                // 追跡フェーズに入った

            }
        }

        public override void CancelAction()
        {
            m_userAgent.LocomotionStop = false;
            m_userAgent.ActionState = 0;

            m_userAgent.LookAtTarget = 0;
            m_userAgent.LookAtBlendRate = 0.0f;
            m_userAgent.FacialState = (int)FacialType.Neutral;

            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            
            base.CancelAction();

            m_targetPlayer = null;
        }

        /// <summary>
        /// プレイヤーの近傍座標を取得する
        /// 
        /// </summary>
        /// <returns></returns>
        private Vector3 GetDestinationPlayer(Vector3 playerPos, Vector3 agentPos)
        {
            // プレイヤーとエージェントを結ぶ直線上のエージェントからm_stopDistanceの位置を返す。
            var dir = (agentPos - playerPos).normalized;
            return playerPos + dir * m_stopDistance;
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
    }
}