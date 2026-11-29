
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// 指定時間待機するアクション
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class WaitingAction : IEAction
    {
        [SerializeField]
        private float m_waitingTime = 5.0f;


        private float waitStartTime = 0;

        public override void StartAction(EnvironmentAgent agent)
        {
            base.StartAction(agent);

            waitStartTime = Time.time;
        }

        public override void OwnerUpdate()
        {
            if(Time.time - waitStartTime > m_waitingTime)
            {
                OnEndAction();
            }
        }
    }
}