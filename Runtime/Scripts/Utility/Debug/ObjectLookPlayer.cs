
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class ObjectLookPlayer : UdonSharpBehaviour
{
    
    private void Update()
    {
        if(Utilities.IsValid(Networking.LocalPlayer))
        {
            var headPos = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;

            transform.LookAt(headPos, Vector3.up);
        }
    }
}
