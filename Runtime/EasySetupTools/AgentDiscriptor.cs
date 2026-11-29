using Kurotori.UdonNPC;
using Kurotori.UdonNPC.Environment;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kurotori.AvatarNPC.Tools
{

    public class AgentDiscriptor : MonoBehaviour
    {
        [SerializeField]
        public Animator animator;
        [SerializeField]
        public EnvironmentAgent agent;
        [SerializeField]
        public NavMeshAgentAILocomotion navMeshAgentLocomotion;


    }
}