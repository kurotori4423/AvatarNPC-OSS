
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC
{
    /// <summary>
    /// ロコモーター同士の影響を計算するマネージャ
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LocomotionsManager : UdonSharpBehaviour
    {
        [HideInInspector]
        ILocomotion[] m_locomotions;

        public void Setup(ILocomotion[] locomotions)
        {
            m_locomotions = locomotions;

            foreach(var locomotion in m_locomotions)
            {
                locomotion.SetLocomotionManager(this);
            }
        }

        /// <summary>
        /// ロコ―モーター間で発生する斥力を計算
        /// </summary>
        /// <param name="myLocomotion"></param>
        /// <returns></returns>
        public Vector3 GetLocomotionRepulsiveForce(ILocomotion myLocomotion)
        {
            var currentPos = myLocomotion.transform.position;

            Vector3 repulsiveForce = Vector3.zero;
            float myRepulsiveRadius = myLocomotion.RepulsiveRadius;

            for(int i = 0; i < m_locomotions.Length; i++)
            {
                if (!myLocomotion.Equals(m_locomotions[i]))
                {
                    var targetPos = m_locomotions[i].transform.position;
                    var repulsiveRadius = m_locomotions[i].RepulsiveRadius;

                    var sqrDistance = (currentPos - targetPos).sqrMagnitude;

                    sqrDistance -= myRepulsiveRadius * myRepulsiveRadius;

                    if(sqrDistance < repulsiveRadius * repulsiveRadius)
                    {
                        // 斥力が発生
                        var repulsivePower = (repulsiveRadius * repulsiveRadius) - sqrDistance;
                        var repulsiveDir = (currentPos - targetPos).normalized;

                        repulsiveForce += repulsivePower * repulsiveDir;
                    }
                }
            }

            return repulsiveForce;
        }
    }
}