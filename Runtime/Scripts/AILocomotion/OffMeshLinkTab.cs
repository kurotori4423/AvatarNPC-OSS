
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC
{
    public enum LinkType
    {
        Jump = 1,
        Passthrough,
        Teleport,
        Custom1,
        Custom2,
        Custom3,
    }

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OffMeshLinkTab : UdonSharpBehaviour
    {
        public LinkType Linktype = LinkType.Jump;
    }
}
