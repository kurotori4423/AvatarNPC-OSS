
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
#endif

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// 特定のポイントへ移動するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MovePointAction : IEAction
    {
        [SerializeField, Tooltip("到着時向き合わせを行うか？")]
        public bool UseAlignDirection;
        [SerializeField, Tooltip("到着時の位置合わせ")]
        public bool UseAlignPosition;

        [SerializeField, Tooltip("走って向かうかどうか")]
        public bool IsRunning = false;

        [SerializeField, Tooltip("目的地に到達できなかったときの次のアクション")]
        IEAction m_onTimeoutNextAction;

        Vector3 m_prevPos;
        Quaternion m_prevRot;
        float m_pivotLerpTimer = 0f;

        bool m_pathTimeCalculated = false;
        float m_timeout = 0.0f;

        bool m_isTimeout = false;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);
            m_isTimeout = false;
            m_pivotLerpTimer = 0.0f;

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.ActionState = 0;

                var locomotion = m_userAgent.GetLocomotion();

                if (IsRunning)
                {
                    m_userAgent.MoveSpeed = m_userAgent.RunSpeed;
                }
                else
                {
                    m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                }

                if ((transform.position - locomotion.GetPosition()).magnitude <= locomotion.GetStopDistance())
                {
                    Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEAction[{this.name}] StartAction Already Arrived");
                    // 指定場所にすでについている場合は到着処理を行う
                    OnArrived();
                    return;
                }
                else
                {
                    Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEAction[{this.name}] StartAction SetDestination");

                    // 到着場所を設定
                    if (UseAlignDirection)
                    {
                        // 向き合わせを行う
                        m_userAgent.SetDestinationWithDir(transform.position, transform.eulerAngles.y);
                    }
                    else
                    {
                        m_userAgent.SetDestination(transform.position);
                    }

                    m_userAgent.LocomotionStop = false;

                    m_pathTimeCalculated = false;

                    m_userAgent.LocomotionStop = false;
                }
            }
        }

        public override void OwnerUpdate()
        {
            if (m_userAgent.ActionState == 1)
            {
                // 位置合わせフェーズ
                AlignPosition();

                if(m_pivotLerpTimer > 0.25f)
                {
                    OnEndAction();
                }
            }
            else
            {
                if(!m_pathTimeCalculated)
                {
                    var distance = m_userAgent.GetLocomotion().GetDestinationDistance();

                    if(distance > 0)
                    {
                        // 移動距離計算が完了した場合
                        m_pathTimeCalculated = true;

                        var est = distance / (IsRunning ? m_userAgent.RunSpeed : m_userAgent.WalkSpeed);
                        est = Mathf.Max(est, 5.0f);
                        Debug.Log($"EST:{est}");

                        // 到達予想時刻より３倍かかっていたら諦める設定にする。
                        m_timeout = Time.time + est * 3.0f;
                    }
                }
                else
                {
                    // 目標時間をオーバーしたらタイムアウト
                    if(m_timeout < Time.time)
                    {
                        m_isTimeout = true;
                        OnEndAction();
                    }
                }
            }
        }

        public override void ClientUpdate()
        {
            if(m_userAgent.ActionState == 1)
            {
                AlignPosition();
            }
        }

        public override void OnEndActionClient()
        {
        }

        public override void OnArrived()
        {
            
            if(m_userAgent != null)
            {
                if (Networking.LocalPlayer.IsOwner(m_userAgent.gameObject))
                {
                    if (UseAlignPosition)
                    {
                        m_userAgent.ActionState = 1;
                        m_userAgent.LocomotionStop = true;
                    }
                    else
                    {
                        m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

                        //OnEndAction();
                        SendCustomEventDelayedFrames(nameof(OnEndAction), 1);
                    }
                    
                }
            }
        }

        public override void OnEndAction()
        {
            if(m_userAgent != null)
            {
                var syncer = m_userAgent.m_syncer;
                syncer.ManualSyncPosition();
                syncer.ForceSyncPosition();
            }

            base.OnEndAction();
        }

        public override void OnChangeActionState(int actionState)
        {
            if(actionState == 1) 
            {
                var locomotion = m_userAgent.GetLocomotion();

                m_prevPos = locomotion.GetPosition();
                m_prevRot = locomotion.transform.rotation;
            }
        }

        public override void CancelAction()
        {
            // ロコモーションのロックを解除
            m_userAgent.LocomotionStop = false;
            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            base.CancelAction();
        }

        public override IEAction GetNextAction()
        {
            // タイムアウトした場合はNextActionを実行しない
            if(m_isTimeout)
            {
                return m_onTimeoutNextAction;
            }
            else
            {
                return m_nextAction;
            }
        }

        /// <summary>
        /// アニメーションの再生位置合わせ
        /// </summary>
        private void AlignPosition()
        {
            m_pivotLerpTimer += Time.deltaTime;
            if (UseAlignPosition)
            {
                var locomotion = m_userAgent.GetLocomotion();
                var t = Mathf.Clamp01(m_pivotLerpTimer / 0.25f);
                locomotion.SetPosition(Vector3.Lerp(m_prevPos, transform.position, t));

                if (UseAlignDirection)
                {
                    locomotion.SetRotation(Quaternion.Slerp(m_prevRot, transform.rotation, t));
                }
            }
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        protected override void OnDrawGizmos()
        {
            Handles.color = Color.cyan;
            Handles.DrawWireArc(transform.position, Vector3.up, Vector3.forward, 360, 0.5f);
            if (UseAlignDirection)
            {
                Handles.ArrowHandleCap(0, transform.position, transform.rotation, 0.5f, EventType.Repaint);
            }
            if (UseAlignPosition)
            {
                Handles.DrawWireArc(transform.position, Vector3.up, Vector3.forward, 360, 0.2f);
            }

            NpcPointGizmo.Draw(transform.position);
        }

        private void OnDrawGizmosSelected()
        {
        }
#endif
    }
}
