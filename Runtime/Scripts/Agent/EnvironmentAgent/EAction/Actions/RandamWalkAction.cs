
using UdonSharp;
using UnityEngine;
using UnityEngine.AI;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// 一定時間ランダムに動きまわるアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class RandamWalkAction : IEAction
    {
        [SerializeField, Tooltip("最小徘徊時間")]
        private float m_minWanderingTime = 30.0f;
        [SerializeField, Tooltip("最大徘徊時間")]
        private float m_maxWanderingTime = 60.0f;

        private float wanderingTime = 0.0f;
        private float m_startTime = 0.0f;

        private float m_nextDestinationSetTime = 0.0f;

        private float m_nextSpeedSetTime = 0.0f;


        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            m_startTime = Time.time;

            wanderingTime = Random.Range(m_minWanderingTime, m_maxWanderingTime);

            SetNextRandomDestination();

            var speed = Random.Range(0, 3);
            speed = 0;

            switch(speed)
            {
                case 0:
                    m_userAgent.MoveSpeed = 0.0f;
                    break;
                case 1:
                    m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                    break;
                case 2:
                    m_userAgent.MoveSpeed = m_userAgent.RunSpeed;
                    break;
            }

            m_nextDestinationSetTime = Time.time + Random.Range(5.0f, 20.0f);
            m_nextSpeedSetTime = Time.time + Random.Range(2.0f, 10.0f);
        }

        public override void CancelAction()
        {
            m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

            base.CancelAction();
        }

        public override void OwnerUpdate()
        {
            if (m_userAgent == null) return;

            if(Time.time - m_startTime > wanderingTime)
            {
                m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;

                OnEndAction();
            }
            else if(Time.time > m_nextDestinationSetTime)
            {
                SetNextRandomDestination();
                m_nextDestinationSetTime = Time.time + Random.Range(5.0f, 20.0f);
            }

            if(Time.time > m_nextSpeedSetTime)
            {

                var speed = Random.Range(0, 3);
                switch (speed)
                {
                    case 0:
                        m_userAgent.MoveSpeed = 0.0f;
                        break;
                    case 1:
                        m_userAgent.MoveSpeed = m_userAgent.WalkSpeed;
                        break;
                    case 2:
                        m_userAgent.MoveSpeed = m_userAgent.RunSpeed;
                        break;
                }

                m_nextSpeedSetTime = Time.time + Random.Range(2.0f, 10.0f);
            }
        }

        private void SetNextRandomDestination()
        {
            var radius = Random.Range(1.0f, 10.0f);

            var angle = Random.Range(-Mathf.PI, Mathf.PI);

            var nextPos = new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);

            var worldPos = m_userAgent.GetLocomotion().transform.TransformPoint(nextPos);

            NavMeshHit hit;
            NavMesh.SamplePosition(worldPos, out hit, Mathf.Infinity, NavMesh.AllAreas);

            m_userAgent.SetDestination(hit.position);
        }
    }
}