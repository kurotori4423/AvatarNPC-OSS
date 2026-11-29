
using Kurotori.UdonNPC.Environment;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC
{
    /// <summary>
    /// NPCの移動を取り扱う基本クラス
    /// </summary>
    public class ILocomotion : UdonSharpBehaviour
    {
        /// <summary>
        /// 到着を通知するIAgentクラス
        /// </summary>
        [HideInInspector] public IAgent NoticeAgent;
        [SerializeField] public bool IsStop = false;
        [SerializeField] public float RepulsiveRadius = 1.0f;

        [HideInInspector]
        protected bool m_debugDisplayEnabled = true;

        public virtual void ChangeDebugDisplay(bool enable)
        {
            m_debugDisplayEnabled = enable;
        }

        protected LocomotionsManager m_locomotionManager;

        protected EnvironmentAgentManager m_agentManager;

        public void SetAgentManager(EnvironmentAgentManager agentManager)
        {
            m_agentManager = agentManager;
        }

        public void SetLocomotionManager(LocomotionsManager manager)
        {
            m_locomotionManager = manager;
        }

        /// <summary>
        /// 到着地点を指定する
        /// </summary>
        /// <param name="position">到着座標</param>
        /// <returns>有効な目標地点かどうか</returns>
        public virtual bool SetDestination(Vector3 position)
        {
            return false;
        }

        /// <summary>
        /// 到着地点と向きを指定する
        /// </summary>
        /// <param name="position">到着地点</param>
        /// <param name="alignDirection">到着時の向き</param>
        /// <returns>有効な目標地点かどうか</returns>
        public virtual bool SetDestination(Vector3 position, float alignDirection)
        {
            return false;
        }

        /// <summary>
        /// セットアップ処理
        /// </summary>
        public virtual void Setup()
        {

        }

        /// <summary>
        /// 位置を強制変更
        /// </summary>
        /// <param name="pos"></param>
        public virtual void SetPosition(Vector3 pos)
        {

        }

        public virtual void SetRotation(Quaternion rot)
        {
            transform.rotation = rot;
        }

        public virtual Vector3 GetPosition()
        {
            return transform.position;
        }

        public virtual Quaternion GetRotation()
        {
            return transform.rotation;
        }


        public virtual void SetDirection(float angle)
        {
            transform.rotation = Quaternion.Euler(0, angle, 0);
        }

        /// <summary>
        /// 目的地までの距離を返す
        /// </summary>
        /// <returns>(-1)の場合は測定不能</returns>
        public virtual float GetDestinationDistance()
        {
            return -1;
        }
        

        public virtual Vector3 GetDestination()
        {
            return Vector3.zero;
        }

        public virtual bool IsOnDestination()
        {
            return true;
        }

        public virtual float GetStopDistance()
        {
            return 0;
        }

        /// <summary>
        /// 速度を指定する
        /// </summary>
        /// <param name="speed">移動速度</param>
        public virtual void SetSpeed(float speed)
        {
            
        }

        #region Utilites

        /// <summary>
        /// プレイヤーをさける方向の斥力を計算する
        /// </summary>
        /// <param name="moveDir">移動方向</param>
        /// <param name="currentPos">現在位置</param>
        /// <param name="agentHeight">エージェントの高さ</param>
        /// <param name="radius">避ける半径</param>
        /// <param name="destination">目的地</param>
        /// <returns></returns>
        protected Vector3 DodgePlayer(Vector3 moveDir, Vector3 currentPos, float agentHeight, float radius, Vector3 destination)
        {
            VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
            VRCPlayerApi.GetPlayers(players);

            Vector3 repulsiveForce = Vector3.zero;

            foreach(var player in players)
            {
                var targetHeight = (player.GetPosition().y - currentPos.y);

                // ターゲットとだいたい同じ高さにない場合は無視する
                if (targetHeight < -agentHeight/2 || targetHeight > agentHeight) continue;

                var destinationDistance = (destination - player.GetPosition()).sqrMagnitude;

                // 目的地周辺のプレイヤーだった場合は避けない
                if(destinationDistance < radius * radius) continue;

                var playerDistance = (currentPos - player.GetPosition()).sqrMagnitude;

                if(playerDistance < radius * radius)
                {
                    // 斥力を計算
                    var repulsivePower = (radius * radius) - playerDistance;
                    var repulsiveDir = (currentPos - player.GetPosition()).normalized;

                    repulsiveForce += repulsivePower * repulsiveDir;
                }
            }

            return repulsiveForce;
        }

        protected float MinAngleDifference(float angle1, float angle2)
        {
            float difference = Mathf.Abs(angle1 - angle2) % 360;  // 絶対差を求め、360で剰余を取る
            if (difference > 180)
            {
                difference = 360 - difference;  // 180度を超える差は、360度から引いて補角を求める
            }
            return difference;
        }

        /// <summary>
        /// angle1とangle2の角度差を求める
        /// </summary>
        /// <param name="angle1"></param>
        /// <param name="angle2"></param>
        /// <returns></returns>
        protected float CalculateMinAngleDifference(float angle1, float angle2)
        {
            float diff = (angle1 - angle2 + 360) % 360;
            if (diff > 180)
            {
                diff -= 360;
            }
            return diff;
        }
        /// <summary>
        /// startをtargetにn度近づけた角度を返す。
        /// </summary>
        /// <param name="start"></param>
        /// <param name="target"></param>
        /// <param name="n"></param>
        /// <returns></returns>
        protected float MoveAngleTowards(float start, float target, float n)
        {
            float angleDifference = CalculateMinAngleDifference(target, start);

            if (Mathf.Abs(angleDifference) < n)
            {
                // 角度差が n より小さい場合、完全に angle1 に合わせる
                return target;
            }
            else
            {
                // n だけ angle2 を angle1 に近づける
                if (angleDifference > 0)
                {
                    // 反時計回り
                    return (start + n) % 360;
                }
                else
                {
                    // 時計回り
                    return (360 + start - n) % 360;
                }
            }
        }

        #endregion
    }
}