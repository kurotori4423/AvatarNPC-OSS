
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonIK
{
    /// <summary>
    /// 最も近いプレイヤーの手の位置を取得する
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class NearestPlayerHandFollower : UdonSharpBehaviour
    {

        [SerializeField]
        public Transform followTarget;

        public override void PostLateUpdate()
        {
            VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
            VRCPlayerApi.GetPlayers(players);

            Vector3 nearestHandPos = Vector3.zero;
            float nearestHandDistanceSqr = Mathf.Infinity;

            foreach(var player in players)
            {
                if(Utilities.IsValid(player))
                {
                    var leftHandPos = player.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position;
                    var rightHandPos = player.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;

                    var leftHandDist = (leftHandPos - transform.position).sqrMagnitude;
                    var rightHandDist = (rightHandPos - transform.position).sqrMagnitude;

                    if(leftHandDist < rightHandDist)
                    {
                        if(leftHandDist < nearestHandDistanceSqr)
                        {
                            nearestHandDistanceSqr = leftHandDist;
                            nearestHandPos = leftHandPos;
                        }
                    }
                    else
                    {
                        if (rightHandDist < nearestHandDistanceSqr)
                        {
                            nearestHandDistanceSqr = rightHandDist;
                            nearestHandPos = rightHandPos;
                        }
                    }
                }
            }

            followTarget.position = nearestHandPos;

        }
    }

}