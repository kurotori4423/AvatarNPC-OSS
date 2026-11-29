
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    public enum AnimationPlayMode
    {
        LoopTime, // ループ回数再生
        Time, // 一定時間再生
    }

    /// <summary>
    /// アニメーションを実行するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlayAnimAction : IEAction
    {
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

        [SerializeField, Tooltip("アニメーション終了後にIdle状態に戻すかどうか")]
        private bool m_returnToIdle = true;

        private float m_playTimer = 0;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            if(Networking.IsOwner(m_userAgent.gameObject))
            {
                if(m_userAgent.ChangeAnimState(m_animStateName, m_crossFadeTime, 0))
                {
                    m_userAgent.FacialState = (int)m_facialState;
                    m_userAgent.LocomotionStop = true;
                }
                else
                {
                    OnEndAction();
                }
            }

            m_playTimer = 0;
        }

        public override void OwnerUpdate()
        {
            switch(m_playMode)
            {
                case AnimationPlayMode.LoopTime:

                    // ループ再生モード

                    if (m_userAgent == null) return;

                    if (m_userAgent.CheckAnimationEnd(m_animStateName, 0, m_loopTime))
                    {
                        OnEndAction();
                    }
                    break;
                case AnimationPlayMode.Time:

                    // タイマーモード

                    m_playTimer += Time.deltaTime;

                    if (m_playTimer > m_playTime)
                    {
                        OnEndAction();
                    }
                    break;
            }
        }

        public override void OnEndAction()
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

            base.OnEndAction();
        }

        public override void CancelAction()
        {
            if(m_returnToIdle)
            {
                m_userAgent.ReturnIdleAnimState(m_crossFadeTime, 0);
            }

            if (Networking.IsOwner(m_userAgent.gameObject))
            {
                m_userAgent.LocomotionStop = false;
                m_userAgent.ActionState = 0;
                m_userAgent.FacialState = (int)FacialType.Neutral;
            }

            base.CancelAction();

        }
    }
}