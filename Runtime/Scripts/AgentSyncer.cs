
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
namespace Kurotori.UdonNPC
{
    /// <summary>
    /// Locomotionのエージェントを同期オブジェクトにする
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class AgentSyncer : UdonSharpBehaviour
    {
        [SerializeField]
        public ILocomotion m_locomotion;
        [SerializeField]
        public IAgent m_agent;
        [SerializeField]
        float syncInterval = 1.0f;
        [SerializeField]
        float forceSyncDistance = 10.0f;

        [UdonSynced]
        Vector3 m_position;
        [UdonSynced, FieldChangeCallback(nameof(Destination))]
        Vector3 m_destination;

        public Vector3 Destination
        {
            get { return m_destination; }
            set 
            {
                m_destination = value;

                if(!Networking.IsOwner(gameObject))
                {
                    Debug.Log($"OnChangeDestination Sync: {m_destination}");

                    // 目的地が変化したら
                    if (m_alignDirection)
                    {
                        m_locomotion.SetDestination(Destination, m_destinationAngle);
                    }
                    else
                    {
                        m_locomotion.SetDestination(Destination);
                    }
                }
            }
        }

        [UdonSynced]
        float m_destinationAngle;
        [UdonSynced]
        bool m_alignDirection = false;

        [Header("デバッグ")]
        [SerializeField]
        public Transform m_syncPositionMarker = null;

        private bool m_DebugDisplayEnable = false;

        bool firstDeserialization = false;

        private void Start()
        {
            Setup();
        }

        private void Setup()
        {
            SyncUpdate();

            if (m_syncPositionMarker)
            {
                m_syncPositionMarker.parent = null;
            }

            ChangeDebugDisplay(m_DebugDisplayEnable);
        }

        public void SyncUpdate()
        {
            // オーナーが現在地を同期
            if (Utilities.IsValid(Networking.LocalPlayer) && Networking.LocalPlayer.IsOwner(gameObject))
            {
                m_position = transform.position;
                RequestSerialization();

                if (m_DebugDisplayEnable)
                {
                    if (m_syncPositionMarker)
                    {
                        m_syncPositionMarker.position = m_position;
                    }
                }
            }
            SendCustomEventDelayedSeconds(nameof(SyncUpdate), syncInterval);
        }

        public void ManualSyncPosition()
        {
            m_position = transform.position;

            if (m_DebugDisplayEnable)
            {
                if (m_syncPositionMarker)
                {
                    m_syncPositionMarker.position = m_position;
                }
            }
            RequestSerialization();
        }

        /// <summary>
        /// 目的地を同期する
        /// </summary>
        public void SyncDestination(Vector3 position)
        {
            Destination = position;
            m_alignDirection = false;
            RequestSerialization();
        }

        public void SyncDestination(Vector3 position, float angle)
        {
            Destination = position;
            m_destinationAngle = angle;
            m_alignDirection = true;
            RequestSerialization();
        }

        /// <summary>
        /// 強制移動
        /// </summary>
        /// <param name="player"></param>
        public void TeleportTo(Vector3 pos)
        {
            Destination = pos;
            m_position = pos;

            RequestSerialization();

            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(ForceSyncPosition));
        }

        public void ForceSyncPositionOwner()
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(ForceSyncPosition));
        }

        /// <summary>
        /// 位置の強制同期
        /// </summary>
        public void ForceSyncPosition()
        {
            if(!Networking.LocalPlayer.IsOwner(gameObject)) 
            {
                // クライアントだけで実行
                m_locomotion.SetPosition(m_position);
            }
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
        }

        public override void OnDeserialization()
        {
            if (!firstDeserialization)
            {
                m_locomotion.SetPosition(m_position);
                firstDeserialization = true;
            }

            if ((transform.position - m_position).sqrMagnitude > forceSyncDistance * forceSyncDistance)
            {
                // 距離が離れていたら位置を直接同期
                m_locomotion.SetPosition(m_position);
            }
        }

        private void Update()
        {
            if (m_DebugDisplayEnable)
            {
                if (m_syncPositionMarker)
                {
                    m_syncPositionMarker.position = m_position;
                }
            }
        }


        public Vector3 GetSyncedPosition()
        {
            return m_position;
        }

        public float GetDestinationAngle()
        {
            return m_destinationAngle;
        }

        /// <summary>
        /// 同期位置が到着しているかどうか
        /// </summary>
        /// <returns></returns>
        public bool SyncedPosIsGoal()
        {
            var stopDistance = m_locomotion.GetStopDistance();

            var distanceSqr =(m_position - Destination).sqrMagnitude;

            return distanceSqr < (stopDistance * stopDistance);
        }

        public void ChangeDebugDisplay(bool enable)
        {
            m_DebugDisplayEnable = enable;

            if (m_syncPositionMarker != null)
            {

                m_syncPositionMarker.gameObject.SetActive(enable);

                if (enable)
                {
                    m_syncPositionMarker.position = m_position;
                }
            }
        }
    }
}
