
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UdonSharpEditor;
#endif

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>
    /// ふれあいトリガー
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ContactTrigger : UdonSharpBehaviour
    {
        [SerializeField]
        private float radius = 0.1f;
        [SerializeField, Tooltip("トリガーが発動するときに再生されるアニメーションステート")]
        public string AnimStateName;
        [SerializeField, Tooltip("トリガーが発動するときに再生される表情")]
        public FacialType Facial;

        [SerializeField, Tooltip("アニメーションステートを変えずに顔だけ変わる")]
        public bool OnlyFacial = false;
        [SerializeField, Tooltip("トリガーにあたったときプレイヤーを見る")]
        public bool LookPlayer = false;

        [SerializeField]
        private GameObject m_debugObject;
        [SerializeField]
        private GameObject m_nearestPoint;

        [HideInInspector]
        public int ID;

        private PlayerContactAction m_contactAction;

        VRCPlayerApi m_InTriggerPlayer = null;

        /// <summary>
        /// デバッグ表示用ハンドポジション
        /// </summary>
        private Vector3 m_handPos;

        public void Setup(int id, PlayerContactAction contactAction)
        {
            ID = id;
            m_contactAction = contactAction;
            m_InTriggerPlayer = null;
        }

        public void OnUpdate()
        {
            
            
            if(Utilities.IsValid(m_InTriggerPlayer))
            {
                var leftHand = (m_InTriggerPlayer.GetBonePosition(HumanBodyBones.LeftHand) + m_InTriggerPlayer.GetBonePosition(HumanBodyBones.LeftIndexDistal)) * 0.5f;
                var rightHand = (m_InTriggerPlayer.GetBonePosition(HumanBodyBones.RightHand) + m_InTriggerPlayer.GetBonePosition(HumanBodyBones.RightIndexDistal)) * 0.5f;

                var leftHandDistance = (transform.position - leftHand).sqrMagnitude;
                var rightHandDistance = (transform.position - rightHand).sqrMagnitude;

                var minDistance = Mathf.Min(leftHandDistance, rightHandDistance);

                if(minDistance > radius * radius)
                {
                    m_InTriggerPlayer = null;
                }
            }

            if(!Utilities.IsValid(m_InTriggerPlayer))
            {
                VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
                VRCPlayerApi.GetPlayers(players);

                VRCPlayerApi m_nearestPlayer = null;
                float nearestDistance = radius * radius;

                foreach (var player in players)
                {
                    if (Utilities.IsValid(player))
                    {
                        var leftHand = (player.GetBonePosition(HumanBodyBones.LeftHand) + player.GetBonePosition(HumanBodyBones.LeftIndexDistal)) * 0.5f;
                        var rightHand = (player.GetBonePosition(HumanBodyBones.RightHand) + player.GetBonePosition(HumanBodyBones.RightIndexDistal)) * 0.5f;

#if UNITY_EDITOR
                        // ClientSimで手のボーン位置はうまく取れないので
                        leftHand = player.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position;
                        rightHand = player.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;
#endif

                        var leftHandDistance = (transform.position - leftHand).sqrMagnitude;
                        var rightHandDistance = (transform.position - rightHand).sqrMagnitude;

                        var minDistance = Mathf.Min(leftHandDistance, rightHandDistance);

                        if(minDistance < radius * radius && minDistance < nearestDistance)
                        {
                            nearestDistance = minDistance;
                            m_nearestPlayer = player;
                        }

                        if (leftHandDistance > rightHandDistance)
                        {
                            m_handPos = rightHand;
                        }
                        else
                        {
                            m_handPos = leftHand;
                        }
                    }
                }

                if (Utilities.IsValid(m_nearestPlayer))
                {
                    m_InTriggerPlayer = m_nearestPlayer;

                    m_contactAction.OnContactTriggerEnter(this, m_nearestPlayer);
                }
            }

            if(m_debugObject)
            {
                m_debugObject.SetActive(m_InTriggerPlayer != null);
            }

            if (m_nearestPoint)
            {
                m_nearestPoint.transform.position = m_handPos;
            }
        }

        public void ContactTriggerDebug()
        {
            if(m_contactAction != null)
            {
                m_contactAction.OnContactTriggerEnter(this, Networking.LocalPlayer);
            }
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.DrawWireSphere(m_handPos, 0.1f);
        }

#endif
    }

}