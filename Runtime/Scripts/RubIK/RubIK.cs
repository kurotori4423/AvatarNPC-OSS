
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
#endif



namespace Kurotori.UdonIK
{
    public enum HeadUpDir
    {
        X,
        Y,
        Z,
        X_inv,
        Y_inv,
        Z_inv,
    }

    /// <summary>
    /// 撫でIK
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class RubIK : UdonSharpBehaviour
    {
        [Header("Bone")]
        public Transform Head;

        [Header("Rub System")]
        [Tooltip("頭の中心位置")]
        public Transform HeadCenter;
        [Tooltip("撫で機能ターゲット")]
        public Transform RubTarget;
        [Tooltip("目のつむり具合で使用するターゲット")]
        public Transform visualTarget;
        [Tooltip("目の位置")]
        public Transform RightEye, LeftEye;
        [Space]
        [Tooltip("アニメーター")]
        public Animator animator;
        [Tooltip("目閉じのシェイプキーが入ったメッシュ")]
        public SkinnedMeshRenderer m_skinnedMeshRenderer;
        [Tooltip("右目閉じシェイプキーの名前")]
        public string m_rightEyeCloseShapeKey;
        [Tooltip("左目閉じシェイプキーの名前")]
        public string m_leftEyeCloseShapeKey;


        [Space]
        [Tooltip("撫で機能が有効になる距離")]
        public float rubDistance = 0.2f;
        [Tooltip("撫で機能の影響が最大になる距離")]
        public float maxRubIntensityDistance = 0.1f;
        [Tooltip("目をつむる距離")]
        public float eyeCloseEndDist = 0.02f;
        [Tooltip("目をつむり始める距離")]
        public float eyeCloseDistance = 0.1f;
        [Tooltip("頭の前の向き")]
        public HeadUpDir headUpDir = HeadUpDir.Y;
        [Tooltip("追従のスムーズさ")]
        public float FollowSmoothness = 1.0f;

        [Range(0, 1), Tooltip("撫でるときの頭の追従率")]
        public float rubBlendRatio = 0.5f;

        private float rubBlendAdjust = 1.0f;

        private Quaternion prevHeadRot = Quaternion.identity;

        /// <summary>
        /// カスタムでアップデートを回したいとき用
        /// </summary>
        [HideInInspector]
        public bool CustomUpdate = false;

        [HideInInspector]
        public bool IsRubbing = false;

        private bool m_hasRubParameter = false;
        private bool m_hasLeftEyeParamter = false;
        private bool m_hasRightEyeParameter = false;

        private string m_rubParamName = "Rub";
        private string m_leftEyeParamName = "LeftEyeClose";
        private string m_rightEyeParamName = "RightEyeClose";

        private AnimatorControllerParameterType m_rubParamType = AnimatorControllerParameterType.Bool;
        private AnimatorControllerParameterType m_leftEyeParamType  = AnimatorControllerParameterType.Float;
        private AnimatorControllerParameterType m_rightEyeParamType = AnimatorControllerParameterType.Float;

        private int leftEyeBlendShapeID = -1;
        private int rightEyeBlendShapeID = -1;

        /// <summary>
        /// パラメーターが存在するかどうかチェック
        /// </summary>
        /// <param name="paramName"></param>
        /// <param name="type"></param>
        /// <param name="animator"></param>
        /// <returns></returns>
        private bool HasAnimatorParameter(string paramName, AnimatorControllerParameterType type, Animator animator)
        {
            foreach (var param in animator.parameters)
            {
                if (param.name == paramName && param.type == type)
                    return true;
            }
            return false;
        }

        private void Start()
        {
            prevHeadRot = Head.rotation;

            if(animator != null)
            {
                m_hasRubParameter = HasAnimatorParameter(m_rubParamName, m_rubParamType, animator);
                m_hasLeftEyeParamter = HasAnimatorParameter(m_leftEyeParamName, m_leftEyeParamType, animator);
                m_hasRightEyeParameter = HasAnimatorParameter(m_rightEyeParamName, m_rightEyeParamType, animator);
            }

            if(m_skinnedMeshRenderer != null)
            {
                var mesh = m_skinnedMeshRenderer.sharedMesh;

                for(int i = 0; i < mesh.blendShapeCount; i++)
                {
                    if(m_rightEyeCloseShapeKey.Equals(mesh.GetBlendShapeName(i)))
                    {
                        rightEyeBlendShapeID = i;
                    }

                    if(m_leftEyeCloseShapeKey.Equals(mesh.GetBlendShapeName(i)))
                    {
                        leftEyeBlendShapeID = i;
                    }

                    if(rightEyeBlendShapeID != -1 && leftEyeBlendShapeID != -1)
                    {
                        break;
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (CustomUpdate) return;

            IKUpdate();
        }

        public void IKUpdate()
        {
            AnimatorUpdate();
            RubHeadUpdate();
            EyeCloseUpdate();

            prevHeadRot = Head.rotation;
        }
        
        /// <summary>
        /// アニメーターやブレンド率の調整
        /// </summary>
        private void AnimatorUpdate()
        {
            var distance = (HeadCenter.position - RubTarget.position).magnitude;

            if (animator != null)
            {

                if (m_hasRubParameter)
                {
                    if (distance < rubDistance)
                    {
                        animator.SetBool("Rub", true);
                    }
                    else
                    {
                        animator.SetBool("Rub", false);
                    }
                }
            }

            IsRubbing = distance < rubDistance;


            if (distance > rubDistance)
            {

                rubBlendAdjust = 1.0f - Mathf.Clamp01((distance - rubDistance) / maxRubIntensityDistance);
            }
            else
            {
                rubBlendAdjust = Mathf.Clamp01(distance / rubDistance);
            }
        }

        /// <summary>
        /// ナデナデ時の頭の動き
        /// 頭のてっぺん側を撫でる手の方向に向ける。
        /// </summary>
        private void RubHeadUpdate()
        {
            var offset = Quaternion.Euler(90.0f, 0, 0);

            var headCenterLocalPos = HeadCenter.InverseTransformPoint(RubTarget.position);

           

            switch(headUpDir)
            {
                case HeadUpDir.X:
                    offset = Quaternion.Euler(0, -90, 0);
                    headCenterLocalPos.x = Mathf.Max(0, headCenterLocalPos.x);
                    break;
                case HeadUpDir.Y:
                    offset = Quaternion.Euler(90, 0, 0);
                    headCenterLocalPos.y = Mathf.Max(0, headCenterLocalPos.y);
                    break;
                case HeadUpDir.Z:
                    offset = Quaternion.Euler(0, 0, 0);
                    headCenterLocalPos.z = Mathf.Max(0, headCenterLocalPos.z);
                    break;
                case HeadUpDir.X_inv:
                    offset = Quaternion.Euler(0, 90, 0);
                    headCenterLocalPos.x = Mathf.Min(0, headCenterLocalPos.x);
                    break;
                case HeadUpDir.Y_inv:
                    offset = Quaternion.Euler(-90, 0, 0);
                    headCenterLocalPos.y = Mathf.Min(0, headCenterLocalPos.y);
                    break;
                case HeadUpDir.Z_inv:
                    offset = Quaternion.Euler(0, 0, 0);
                    headCenterLocalPos.z = Mathf.Min(0, headCenterLocalPos.z);
                    break;
            }

            var AdjustRubPos = HeadCenter.TransformPoint(headCenterLocalPos);

            var lineLength = 0.3f;

            Debug.DrawLine(AdjustRubPos - Vector3.up * lineLength, AdjustRubPos + Vector3.up * lineLength, Color.red);
            Debug.DrawLine(AdjustRubPos - Vector3.forward * lineLength, AdjustRubPos + Vector3.forward * lineLength, Color.red);
            Debug.DrawLine(AdjustRubPos - Vector3.right * lineLength, AdjustRubPos + Vector3.right * lineLength, Color.red);

            var rot = Quaternion.LookRotation(AdjustRubPos - Head.position, Head.up) * offset;

            var newHeadRot = Quaternion.LerpUnclamped(Head.rotation, rot, rubBlendRatio * rubBlendAdjust);

            var smoothRate = 1.0f - Mathf.Exp(-FollowSmoothness * 10.0f * Time.deltaTime);

            Head.rotation = Quaternion.Slerp(prevHeadRot, newHeadRot, smoothRate);
        }

        /// <summary>
        /// 瞬きの設定（手の位置が一定の距離以下でつむるようにする。）
        /// </summary>
        private void EyeCloseUpdate()
        {
            var eyeRDist = Mathf.Max((RightEye.position - visualTarget.position).magnitude - eyeCloseEndDist, 0.0f) / eyeCloseDistance;
            var eyeLDist = Mathf.Max((LeftEye.position - visualTarget.position).magnitude - eyeCloseEndDist, 0.0f) / eyeCloseDistance;

            var eyeLClose = 1.0f - Mathf.Clamp01(eyeLDist);
            var eyeRClose = 1.0f - Mathf.Clamp01(eyeRDist);

            //if (animator != null)
            //{
            //    if (m_hasLeftEyeParamter)
            //    {
            //        animator.SetFloat("LeftEyeClose", 1.0f - Mathf.Clamp01(eyeLDist));
            //    }
            //    if (m_hasRightEyeParameter)
            //    {
            //        animator.SetFloat("RightEyeClose", 1.0f - Mathf.Clamp01(eyeRDist));
            //    }
            //}

            if(m_skinnedMeshRenderer != null)
            {
                if(leftEyeBlendShapeID != -1)
                {
                    var currenValue = m_skinnedMeshRenderer.GetBlendShapeWeight(leftEyeBlendShapeID);
                    m_skinnedMeshRenderer.SetBlendShapeWeight(leftEyeBlendShapeID, Mathf.Max(eyeLClose * 100, currenValue));
                }
                if(rightEyeBlendShapeID != -1)
                {
                    var currenValue = m_skinnedMeshRenderer.GetBlendShapeWeight(rightEyeBlendShapeID);
                    m_skinnedMeshRenderer.SetBlendShapeWeight(rightEyeBlendShapeID, Mathf.Max(eyeRClose * 100, currenValue));
                }
            }

        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            if (HeadCenter != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(HeadCenter.position, rubDistance);
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(HeadCenter.position, maxRubIntensityDistance);
            }

            if (LeftEye != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(LeftEye.position, eyeCloseDistance);
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(LeftEye.position, eyeCloseEndDist);
            }

            if (RightEye != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(RightEye.position, eyeCloseDistance);
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(RightEye.position, eyeCloseEndDist);
            }

            if (Head != null)
            {
                Vector3 headDir = Head.forward;
                switch (headUpDir)
                {
                    case HeadUpDir.X:
                        headDir = Head.right;
                        break;
                    case HeadUpDir.Y:
                        headDir = Head.up;
                        break;
                    case HeadUpDir.Z:
                        headDir = Head.forward;
                        break;
                    case HeadUpDir.X_inv:
                        headDir = -Head.right;
                        break;
                    case HeadUpDir.Y_inv:
                        headDir = -Head.up;
                        break;
                    case HeadUpDir.Z_inv:
                        headDir = -Head.forward;
                        break;
                }

                Gizmos.color = Color.blue;
                Gizmos.DrawLine(Head.position, Head.position + headDir * 0.5f);
            }
        }

#endif

    }
}
