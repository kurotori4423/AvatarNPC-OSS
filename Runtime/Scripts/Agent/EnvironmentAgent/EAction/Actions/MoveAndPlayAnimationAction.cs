using UdonSharp;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase;

namespace Kurotori.UdonNPC.Environment
{

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MoveAndPlayAnimationAction : IEAction
    {

        [SerializeField, Tooltip("到着時向き合わせを行うか？")]
        public bool UseAlignDirection = false;
        [SerializeField, Tooltip("到着時の位置合わせ")]
        public bool UseAlignPosition = false;

        [SerializeField, Tooltip("走って向かうかどうか")]
        public bool IsRunning = false;

        [SerializeField, Tooltip("目的地に到達できなかったときの次のアクション")]
        IEAction m_onTimeoutNextAction;

        [SerializeField, Tooltip("再生ステート名")]
        private string m_animStateName;

        [SerializeField, Tooltip("再生中のフェイシャル状態")]
        private FacialType m_facialState = FacialType.Neutral;

        [SerializeField, Tooltip("ステートのクロスフェードタイム")]
        private float m_crossFadeTime = 0.25f;

        [SerializeField, Tooltip("再生方法")]
        private AnimationPlayMode m_playMode;

        [SerializeField, Tooltip("再生時間")]
        private float m_playTime = 3.0f;
        [SerializeField, Tooltip("ループ回数")]
        private float m_loopTime = 1.0f;
        //[SerializeField, Tooltip("位置と向きを合わせるオブジェクト, 指定しない場合はその場でモーションを再生します。")]
        //Transform m_pivot;
        [SerializeField, Tooltip("アニメーション終了後にIdle状態に戻すかどうか")]
        private bool m_returnToIdle = true;

        float m_pivotLerpTimer = 0f;

        Vector3 m_prevPos = Vector3.zero;
        Quaternion m_prevRot = Quaternion.identity;

        private float m_playTimer = 0;

        // 目的地に移動中かどうか
        private bool m_isMoving = false;

        bool m_pathTimeCalculated = false;
        float m_timeout = 0.0f;
        bool m_isTimeout = false;

        public override void StartAction(EnvironmentAgent agent)
        {
            Debug.Log($"EnvAgent:[{Networking.LocalPlayer.playerId}] IEAction[{this.name}] StartAction");
            base.StartAction(agent);

            m_isTimeout = false;

            if (Networking.IsOwner(agent.gameObject))
            {
                m_userAgent.ActionState = 0;

                var locomotion = m_userAgent.GetLocomotion();

                if(IsRunning)
                {
                    m_userAgent.MoveSpeed = m_userAgent.RunSpeed;
                }
                else
                {
                    m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                }

                var startDistance = (transform.position - locomotion.GetPosition()).magnitude;

                if (startDistance < locomotion.GetStopDistance())
                {
                    Debug.Log($"EnvAgent:[{m_userAgent.name}] IEAction[{this.name}] StartAction Already Arrived");
                    // 指定場所にすでについている場合は到着処理を行う
                    OnArrived();
                    return;
                }
                else
                {
                    Debug.Log($"EnvAgent:[{m_userAgent.name}] IEAction[{this.name}] StartAction SetDestination {startDistance}");

                    // 到着場所を設定
                    if (UseAlignDirection)
                    {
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
            else
            {
                var locomotion = m_userAgent.GetLocomotion();
                if ((transform.position - locomotion.GetPosition()).magnitude < locomotion.GetStopDistance())
                {
                    // 指定場所にすでについている場合は到着処理を行う
                    OnArrived();
                    return;
                }
            }

            m_isMoving = true;
            m_pivotLerpTimer = 0;
        }

        public override void OnArrived()
        {
            if(m_userAgent != null)
            {
                if (Networking.IsOwner(m_userAgent.gameObject))
                {

                    Debug.Log($"EnvAgent:[{m_userAgent.name}] IEAction[{this.name}] OnArrived");
                    // アニメーションを実行する

                    if (m_userAgent.ChangeAnimState(m_animStateName, m_crossFadeTime, 0))
                    {
                        m_userAgent.LocomotionStop = true;
                        m_userAgent.FacialState = (int)m_facialState;
                        m_userAgent.ActionState = 1; // アクションステートを1に指定する
                    }
                    else
                    {
                        // 移動速度をリセット
                        m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                        OnEndAction();
                    }
                }
            }
            else
            {
                Debug.Log("UserAgent NULL");
            }
        }

        public override void OnChangeActionState(int actionState)
        {
            if(actionState == 1)
            {
                // アニメーションを実行する
                AnimSetup();
            }
        }

        public void AnimSetup()
        {
            if(m_userAgent != null)
            {
                Debug.Log($"EnvAgent:[{m_userAgent.name}] IEAction[{this.name}] AnimSetup");
                var locomotion = m_userAgent.GetLocomotion();

                m_prevPos = locomotion.GetPosition();
                m_prevRot = locomotion.GetRotation();

                m_isMoving = false;
                m_playTimer = 0;
            }
        }

        public override void OwnerUpdate()
        {
            if(!m_isMoving)
            {
                // アニメ―ション再生フェーズ
                AlignPosition();

                switch(m_playMode)
                {
                    case AnimationPlayMode.LoopTime:

                        // ループ再生モード

                        if (m_userAgent == null) return;

                        if (m_userAgent.CheckAnimationEnd(m_animStateName, 0, m_loopTime))
                        {
                            if (m_returnToIdle)
                            {
                                m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);
                            }

                            
                            if (Networking.IsOwner(m_userAgent.gameObject))
                            {
                                m_userAgent.LocomotionStop = false;
                                m_userAgent.ActionState = 0;
                                m_userAgent.FacialState = (int)FacialType.Neutral;
                            }

                            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                            OnEndAction();
                        }
                        break;
                    case AnimationPlayMode.Time:

                        // タイマーモード

                        m_playTimer += Time.deltaTime;

                        if (m_playTimer > m_playTime)
                        {
                            if (m_returnToIdle)
                            {
                                m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);
                            }

                            if (Networking.IsOwner(m_userAgent.gameObject))
                            {
                                m_userAgent.LocomotionStop = false;
                                m_userAgent.ActionState = 0;
                                m_userAgent.FacialState = (int)FacialType.Neutral;
                            }

                            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                            OnEndAction();
                        }
                        break;
                }
            }
            else
            {
                // 移動中

                if (!m_pathTimeCalculated)
                {
                    var distance = m_userAgent.GetLocomotion().GetDestinationDistance();
                    if (distance > 0)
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
                    if (m_timeout < Time.time)
                    {
                        m_isTimeout = true;
                        OnEndAction();
                    }
                }
            }
        }

        public override void ClientUpdate()
        {
            if (m_userAgent.ActionState == 1)
            {
                AlignPosition();
            }
        }

        public override void OnEndActionClient()
        {
        }


        public override void CancelAction()
        {
            Debug.Log("CancelAction");

            // ロコモーションロックを解除
            m_userAgent.LocomotionStop = false;
            // アニメーションステートを変更
            m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);

            base.CancelAction();
        }

        public override IEAction GetNextAction()
        {
            // タイムアウトした場合はNextActionを実行しない
            if (m_isTimeout)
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
                var t = Mathf.Clamp01(m_pivotLerpTimer / m_crossFadeTime);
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
            GUIStyle style = new GUIStyle();
            //style.fontSize = 18;
            style.normal.textColor = Color.cyan;
            style.alignment = TextAnchor.MiddleCenter;

            Handles.color = Color.cyan;
            Handles.DrawWireArc(transform.position, Vector3.up, Vector3.forward, 360, 0.5f);

            if (UseAlignDirection)
            {
                Handles.ArrowHandleCap(0, transform.position, transform.rotation, 0.5f, EventType.Repaint);
            }

            if(UseAlignPosition)
            {
                Handles.DrawWireArc(transform.position, Vector3.up, Vector3.forward, 360, 0.2f);
            }

            Handles.Label(transform.position + Vector3.up * 1.0f, $"{m_animStateName}", style);
            NpcPointGizmo.Draw(transform.position);
        }

        private void OnDrawGizmosSelected()
        {

        }
#endif
    }
}
