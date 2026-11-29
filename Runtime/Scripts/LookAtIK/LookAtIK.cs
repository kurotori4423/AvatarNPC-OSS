using UdonSharp;
using UnityEngine;
using UnityEditor;

#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor.Build;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Reporting;
using System.Collections.Generic;
#endif

namespace Kurotori.UdonIK
{


    /// <summary>
    /// 視線追従IK
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LookAtIK : UdonSharpBehaviour
    {
        [Header("空のゲームオブジェクト")]
        [SerializeField, Tooltip("Udonの仕様により空のゲームオブジェクトをここに追加してください。")]
        public GameObject emptyGameObject;

        [Header("Bones")]
        [SerializeField, Range(0,1)] public float headRatio = 1.0f;
        [SerializeField] public Transform Head;
        [SerializeField, Range(0,1)] public float neckRatio = 1.0f;
        [SerializeField] public Transform Neck;
        [SerializeField, Range(0,1)] public float chestRatio = 0.03f;
        [SerializeField] public Transform Chest;

        [Space]
        [Tooltip("視線追従対象")]
        public Transform LookAtTarget;

        [Space]
        public Vector3 HeadLimitMax = new Vector3(5, 30, 10);
        public Vector3 HeadLimitMin = new Vector3(-5, -30, -10);
        [Space]
        public Vector3 NeckLimitMax = new Vector3(5, 10, 10);
        public Vector3 NeckLimitMin = new Vector3(-5, -10, -10);
        [Space]
        public Vector3 ChestLimitMax = new Vector3(20, 40, 5);
        public Vector3 ChestLimitMin = new Vector3(-20, -40, -5);
        [Space]
        [Range(0, 1), Tooltip("視線追従と通常アニメーションのブレンド率")]
        public float LookAtBlendRate = 0.8f;

        [Tooltip("視線追従をアニメーション化するためのオブジェクト（割り当てると有効化されます）\n x軸のローカルトランスフォーム(0-1)でブレンド率を制御できます。")]
        public Transform LookAtBlendRateAnimObj = null;

        [Range(0, 1), Tooltip("視線追従の滑らかさ")]
        public float LookAtSmoothRate = 0.5f;


        // 基準用ボーン
        private Transform headRefBone;
        private Transform neckRefBone;
        private Transform chestRefBone;
        private Transform chestParentRefBone;
        private Transform chestParentBone;

        private Transform headSnapBone;
        private Transform neckSnapBone;
        private Transform chestSnapBone;

        private Transform baseHeadBone;
        private Transform baseNeckBone;
        private Transform baseChestBone;

        // レストポーズ時の各トランスフォーム値

        [SerializeField, HideInInspector]
        public Vector3 _headDefaultLocalPos;
        [SerializeField, HideInInspector]
        public Vector3 _neckDefaultLocalPos;
        [SerializeField, HideInInspector]
        public Vector3 _chestDefaultLocalPos;
        [SerializeField, HideInInspector]
        public Vector3 _chestParentDefaultLocalPos;

        [SerializeField, HideInInspector]
        public Quaternion _headDefaultLocalRot;
        [SerializeField, HideInInspector]
        public Quaternion _neckDefaultLocalRot;
        [SerializeField, HideInInspector]
        public Quaternion _chestDefaultLocalRot;
        [SerializeField, HideInInspector]
        public Quaternion _chestParentDefaultLocalRot;


        private Quaternion defaultHeadRotation;
        private Quaternion defaultNeckRotation;
        private Quaternion defaultChestRotation;

        private Quaternion prevHeadRotation;
        private Quaternion prevNeckRotation;
        private Quaternion prevChestRotation;
        /// <summary>
        /// カスタムでアップデートを回したいとき用
        /// </summary>
        [HideInInspector]
        public bool CustomUpdate = false;

        void Start()
        {
            


            // 参照ボーンを生成するときに基準となる回転値
            var standardRot = gameObject.transform.rotation;

            // ベースボーンを生成
            baseChestBone = Instantiate(emptyGameObject).transform;
            baseChestBone.gameObject.name = "Chest_Base";
            baseNeckBone = Instantiate(emptyGameObject).transform;
            baseNeckBone.gameObject.name = "Neck_Base";
            baseHeadBone = Instantiate(emptyGameObject).transform;
            baseHeadBone.gameObject.name = "Head_Base";

            baseChestBone.parent = Chest.parent;
            baseNeckBone.parent = baseChestBone;
            baseHeadBone.parent = baseNeckBone;

            baseChestBone.localPosition = _chestDefaultLocalPos;
            baseChestBone.localRotation = _chestDefaultLocalRot;
            baseChestBone.localScale = Chest.localScale;

            baseNeckBone.localPosition = _neckDefaultLocalPos;
            baseNeckBone.localRotation = _neckDefaultLocalRot;
            baseNeckBone.localScale = Neck.localScale;

            baseHeadBone.localPosition = _headDefaultLocalPos;
            baseHeadBone.localRotation = _headDefaultLocalRot;
            baseHeadBone.localScale = Head.localScale;


            // 基準ボーンを生成する
            chestParentBone = Chest.parent;

            headRefBone = Instantiate(emptyGameObject).transform;
            headRefBone.gameObject.name = "Head_Ref";
            neckRefBone = Instantiate(emptyGameObject).transform;
            neckRefBone.gameObject.name = "Neck_Ref";
            chestRefBone = Instantiate(emptyGameObject).transform;
            chestRefBone.gameObject.name = "Chest_Ref";
            chestParentRefBone = Instantiate(emptyGameObject).transform;
            chestParentRefBone.gameObject.name = "ChestParent_Ref";


            chestParentRefBone.parent = chestParentBone;
            chestParentRefBone.localPosition = Vector3.zero;
            chestParentRefBone.rotation = standardRot;
            chestParentRefBone.localScale = chestParentBone.localScale;

            chestRefBone.parent = chestParentBone;
            chestRefBone.position = baseChestBone.position;
            chestRefBone.localScale = baseChestBone.localScale;

            chestSnapBone = Instantiate(emptyGameObject).transform;
            chestSnapBone.gameObject.name = "chestSnap";
            chestSnapBone.parent = chestParentBone;
            chestSnapBone.position = baseChestBone.position;
            chestSnapBone.rotation = baseChestBone.rotation;
            chestSnapBone.localScale = baseChestBone.localScale;

            neckRefBone.parent = chestRefBone;
            neckRefBone.position = baseNeckBone.position;
            neckRefBone.localScale = baseNeckBone.localScale;
            
            neckSnapBone = Instantiate(emptyGameObject).transform;
            neckSnapBone.gameObject.name = "neck_snap";
            neckSnapBone.parent = chestSnapBone;
            neckSnapBone.position = baseNeckBone.position;
            neckSnapBone.rotation = baseNeckBone.rotation;
            neckSnapBone.localScale= baseNeckBone.localScale;

            headRefBone.parent = neckRefBone;
            headRefBone.position = baseHeadBone.position;
            headRefBone.localScale = baseHeadBone.localScale;

            headSnapBone = Instantiate(emptyGameObject).transform;
            headSnapBone.parent = neckSnapBone;
            headSnapBone.gameObject.name = "head_snap";
            headSnapBone.position = baseHeadBone.position;
            headSnapBone.rotation = baseHeadBone.rotation;
            headSnapBone.localScale = baseHeadBone.localScale;

            chestRefBone.parent = chestParentRefBone;
            chestRefBone.rotation = gameObject.transform.rotation;

            headSnapBone.SetParent(headRefBone, true);
            neckSnapBone.SetParent(neckRefBone, true);
            chestSnapBone.SetParent(chestRefBone, true);

            headSnapBone.localPosition = Vector3.zero;
            neckSnapBone.localPosition = Vector3.zero;
            chestSnapBone.localPosition = Vector3.zero;

            prevHeadRotation = headRefBone.localRotation;
            prevNeckRotation = neckRefBone.localRotation;
            prevChestRotation = chestRefBone.localRotation;
        }

        private void LateUpdate()
        {
            if (CustomUpdate) return;

            //DrawGizmos(chestRefBone);
            //DrawGizmos(neckRefBone);
            //DrawGizmos(headRefBone);
            //DrawGizmos(chestParentRefBone);

            IKUpdate();
        }

        public void IKUpdate()
        {
            // Animatorが生成した姿勢へIK差分を加えるため、参照ボーンを更新する前のワールド回転を保持する。
            var animatedChestRotation = Chest.rotation;
            var animatedNeckRotation = Neck.rotation;
            var animatedHeadRotation = Head.rotation;

            // IKを設定する前の回転を保持
            defaultHeadRotation = headRefBone.localRotation;
            defaultNeckRotation = neckRefBone.localRotation;
            defaultChestRotation = chestRefBone.localRotation;

            //Head.localRotation = prevHeadRotation;
            //Neck.localRotation = prevNeckRotation;
            //Chest.localRotation = prevChestRotation;

            LookAtUpdate();

            var ratio = LookAtBlendRate;

            if (LookAtBlendRateAnimObj != null)
            {
                // LookAtBlendRateAnimObjが登録されている場合はそのローカルX座標を使用する。
                ratio *= Mathf.Clamp01(LookAtBlendRateAnimObj.localPosition.x);
            }

            //BlendTracking(ratio);


            var smoothRate = 1.0f - Mathf.Exp(-LookAtSmoothRate * 10.0f * Time.deltaTime);

            // MotionSmoothing
            if (!(Mathf.Approximately(HeadLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(HeadLimitMax.sqrMagnitude, 0.0f)))
                headRefBone.localRotation = Quaternion.Lerp(prevHeadRotation, headRefBone.localRotation, smoothRate);
            if (!(Mathf.Approximately(NeckLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(NeckLimitMax.sqrMagnitude, 0.0f)))
                neckRefBone.localRotation = Quaternion.Lerp(prevNeckRotation, neckRefBone.localRotation, smoothRate);
            if (!(Mathf.Approximately(ChestLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(ChestLimitMax.sqrMagnitude, 0.0f)))
                chestRefBone.localRotation = Quaternion.Lerp(prevChestRotation, chestRefBone.localRotation, smoothRate);

            prevHeadRotation = headRefBone.localRotation;
            prevNeckRotation = neckRefBone.localRotation;
            prevChestRotation = chestRefBone.localRotation;

            ApplyTrackingRotation(
                animatedChestRotation,
                animatedNeckRotation,
                animatedHeadRotation,
                ratio
            );


        }

        /// <summary>
        /// 制限済みの参照回転へ影響率を適用し、Animatorの姿勢へ階層的なIK差分として反映する。
        /// </summary>
        /// <param name="animatedChestRotation">IK適用前の胸のワールド回転</param>
        /// <param name="animatedNeckRotation">IK適用前の首のワールド回転</param>
        /// <param name="animatedHeadRotation">IK適用前の頭のワールド回転</param>
        /// <param name="ratio">視線追従全体の影響率</param>
        private void ApplyTrackingRotation(
            Quaternion animatedChestRotation,
            Quaternion animatedNeckRotation,
            Quaternion animatedHeadRotation,
            float ratio
        )
        {
            var solvedChestLocalRotation = chestRefBone.localRotation;
            var solvedNeckLocalRotation = neckRefBone.localRotation;
            var solvedHeadLocalRotation = headRefBone.localRotation;

            // 親の未反映分を子が補わないよう、SnapBoneのワールド回転を作る前に各ボーンの割合を反映する。
            chestRefBone.localRotation = BlendConstrainedRotation(
                solvedChestLocalRotation,
                ratio * chestRatio,
                ChestLimitMin,
                ChestLimitMax
            );
            neckRefBone.localRotation = BlendConstrainedRotation(
                solvedNeckLocalRotation,
                ratio * neckRatio,
                NeckLimitMin,
                NeckLimitMax
            );
            headRefBone.localRotation = BlendConstrainedRotation(
                solvedHeadLocalRotation,
                ratio * headRatio,
                HeadLimitMin,
                HeadLimitMax
            );

            // BaseからSnapへの差分には、割合適用後のChest→Neck→Headの累積回転が含まれる。
            var chestRotationOffset = chestSnapBone.rotation * Quaternion.Inverse(baseChestBone.rotation);
            var neckRotationOffset = neckSnapBone.rotation * Quaternion.Inverse(baseNeckBone.rotation);
            var headRotationOffset = headSnapBone.rotation * Quaternion.Inverse(baseHeadBone.rotation);

            // スムージングの次フレームへは、割合適用前の解を引き継ぐ。
            chestRefBone.localRotation = solvedChestLocalRotation;
            neckRefBone.localRotation = solvedNeckLocalRotation;
            headRefBone.localRotation = solvedHeadLocalRotation;

            Chest.rotation = chestRotationOffset * animatedChestRotation;
            Neck.rotation = neckRotationOffset * animatedNeckRotation;
            Head.rotation = headRotationOffset * animatedHeadRotation;
        }

        /// <summary>
        /// 制限済み回転へ影響率を適用し、補間後もInspectorの角度範囲内に収める。
        /// </summary>
        /// <param name="rotation">角度制限とスムージングを適用済みの回転</param>
        /// <param name="ratio">ボーンへ反映する影響率</param>
        /// <param name="limitMin">各軸の最小角度</param>
        /// <param name="limitMax">各軸の最大角度</param>
        /// <returns>影響率と角度制限を適用したローカル回転</returns>
        private Quaternion BlendConstrainedRotation(
            Quaternion rotation,
            float ratio,
            Vector3 limitMin,
            Vector3 limitMax
        )
        {
            var blendedRotation = Quaternion.Lerp(Quaternion.identity, rotation, Mathf.Clamp01(ratio));
            return Quaternion.Euler(ConstraintAngle(blendedRotation, limitMin, limitMax));
        }

        /// <summary>
        /// IKの影響率を設定する。
        /// </summary>
        /// <param name="ratio">影響率(0-1)</param>
        private void BlendTracking(float ratio)
        {
            headRefBone.localRotation = Quaternion.Lerp(defaultHeadRotation, headRefBone.localRotation, ratio);
            neckRefBone.localRotation = Quaternion.Lerp(defaultNeckRotation, neckRefBone.localRotation, ratio);
            chestRefBone.localRotation = Quaternion.Lerp(defaultChestRotation, chestRefBone.localRotation, ratio);
        }

        private void LookAtUpdate()
        {
            // 一旦回転をリセットする（初期回転が悪いとLookRotation、FromtoRotationが暴れるため）
            if (!(Mathf.Approximately(HeadLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(HeadLimitMax.sqrMagnitude, 0.0f)))
                headRefBone.localRotation = Quaternion.identity;
            if (!(Mathf.Approximately(NeckLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(NeckLimitMax.sqrMagnitude, 0.0f)))
                neckRefBone.localRotation = Quaternion.identity;
            if (!(Mathf.Approximately(ChestLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(ChestLimitMax.sqrMagnitude, 0.0f)))
                chestRefBone.localRotation = Quaternion.identity;

            // 頭をターゲットに向ける（角度制限あり）
            if (!(Mathf.Approximately(HeadLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(HeadLimitMax.sqrMagnitude, 0.0f)))
            {
                //headRefBone.localRotation = defaultHeadRotation;
                var lookAtHeadRot = Quaternion.LookRotation(LookAtTarget.position - headRefBone.position, Vector3.up);

                headRefBone.rotation = lookAtHeadRot;
                var eular = ConstraintAngle(headRefBone, HeadLimitMin, HeadLimitMax);


                headRefBone.localRotation = Quaternion.Euler(eular);


            }

            // 頭で回転しきれない分を首で補完する。
            if (!(Mathf.Approximately(NeckLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(NeckLimitMax.sqrMagnitude, 0.0f)))
            {
                //neckRefBone.localRotation = defaultNeckRotation;
                var lookAtHeadRot = TwoBoneLookAt(neckRefBone, headRefBone, LookAtTarget.position);
                neckRefBone.localRotation = neckRefBone.localRotation * lookAtHeadRot;

                var eular = ConstraintAngle(neckRefBone, NeckLimitMin, NeckLimitMax);

                neckRefBone.localRotation = Quaternion.Euler(eular);
            }


            if (!(Mathf.Approximately(ChestLimitMin.sqrMagnitude, 0.0f) && Mathf.Approximately(ChestLimitMax.sqrMagnitude, 0.0f)))
            {
                // 首で回転しきれない分を胸で補完する。
                //chestRefBone.localRotation = defaultChestRotation;
                var lookAtHeadRot = TwoBoneLookAt(chestRefBone, headRefBone, LookAtTarget.position);
                chestRefBone.localRotation = chestRefBone.localRotation * lookAtHeadRot;

                var eular = ConstraintAngle(chestRefBone, ChestLimitMin, ChestLimitMax);


                chestRefBone.localRotation = Quaternion.Euler(eular);
            }



            DrawCross(LookAtTarget.position, Color.red);

            DrawGizmos(chestRefBone);
            DrawGizmos(neckRefBone);
            DrawGizmos(headRefBone);

            Debug.DrawRay(headRefBone.position, headRefBone.forward, Color.green);
        }

        Vector3 ConstraintAngle(Transform bone, Vector3 LimitMin, Vector3 LimitMax)
        {
            return ConstraintAngle(bone.localRotation, LimitMin, LimitMax);
        }

        /// <summary>
        /// ローカル回転の各軸を指定された角度範囲内へ制限する。
        /// </summary>
        /// <param name="localRotation">制限対象のローカル回転</param>
        /// <param name="LimitMin">各軸の最小角度</param>
        /// <param name="LimitMax">各軸の最大角度</param>
        /// <returns>制限後のオイラー角</returns>
        Vector3 ConstraintAngle(Quaternion localRotation, Vector3 LimitMin, Vector3 LimitMax)
        {
            var eular = localRotation.eulerAngles;
            // 0 ~ 360 を -180 ~ 180 に変換
            float rotateX = eular.x > 180 ? eular.x - 360.0f : eular.x;
            float rotateY = eular.y > 180 ? eular.y - 360.0f : eular.y;
            float rotateZ = eular.z > 180 ? eular.z - 360.0f : eular.z;

            eular.x = Mathf.Clamp(rotateX, LimitMin.x, LimitMax.x);
            eular.y = Mathf.Clamp(rotateY, LimitMin.y, LimitMax.y);
            eular.z = Mathf.Clamp(rotateZ, LimitMin.z, LimitMax.z);

            return eular;
        }

        /// <summary>
        /// 親のみ回して子の向きをターゲットに揃える回転を計算する。
        /// ローカルで計算する
        /// </summary>
        /// <param name="parent">親のトランスフォーム</param>
        /// <param name="child">子のトランスフォーム</param>
        /// <param name="target">ターゲット位置</param>
        /// <returns>ローカルでの回転</returns>
        Quaternion TwoBoneLookAt(Transform parent, Transform child, Vector3 target)
        {
            Vector3 childForward = child.forward;


            if (childForward.Equals((target - child.position).normalized))
            {
                // 既に子供がターゲットを向いている場合は打ち切り
                return Quaternion.identity;
            }

            if ((target - parent.position).sqrMagnitude < (child.position - parent.position).sqrMagnitude)
            {
                // 回転半径内のターゲットには向けることができないので計算を打ち切り。
                return Quaternion.identity;
            }

            var childLocalPos = parent.InverseTransformPoint(child.position);
            var childLocalFoward = parent.InverseTransformDirection(childForward);
            var targetLocalPos = parent.InverseTransformPoint(target);

            {
                var vecA = childLocalPos;

                var vecB = childLocalFoward;

                var y2 = (targetLocalPos).sqrMagnitude;

                var x = Vector3.Dot(vecA, vecB);

                float z2 = y2 - (-x * vecB + vecA).sqrMagnitude;

                float z = Mathf.Sqrt(z2);

                var pos = childLocalPos + (z - x) * vecB;

                // そこから回転分を算出する。
                var from = pos;
                var to = targetLocalPos;

                var rot = Quaternion.FromToRotation(from, to);

                return rot;
            }
        }

        public Vector3 GetBaseHeadForwardDir()
        {
            return baseHeadBone.forward;
        }

        #region DEBUG
        private void DrawCross(Vector3 center, Color color)
        {
            float size = 0.1f;
            Debug.DrawLine(center + Vector3.up * size, center + Vector3.down * size, color);
            Debug.DrawLine(center + Vector3.right * size, center + Vector3.left * size, color);
            Debug.DrawLine(center + Vector3.back * size, center + Vector3.forward * size, color);
        }

        private void DrawGizmos(Transform transform)
        {
            float size = 0.1f;
            Debug.DrawRay(transform.position, transform.right * size, Color.red);
            Debug.DrawRay(transform.position, transform.up * size, Color.green);
            Debug.DrawRay(transform.position, transform.forward * size, Color.blue);
        }

        #endregion

#if !COMPILER_UDONSHARP && UNITY_EDITOR

        private void DebugDrawAngles(Transform bone, Vector3 limitMax, Vector3 limitMin)
        {
            var upDir = bone.up;
            var forwardDir = transform.forward;
            var rightDir = transform.right;

            Handles.color = new Color(1, 0, 0, 0.1f);
            Handles.DrawSolidArc(bone.position, rightDir, upDir, limitMax.x, 0.1f);
            Handles.DrawSolidArc(bone.position, rightDir, upDir, limitMin.x, 0.1f);
            Handles.color = new Color(0, 1, 0, 0.1f);
            Handles.DrawSolidArc(bone.position, upDir, forwardDir, limitMax.y, 0.05f);
            Handles.DrawSolidArc(bone.position, upDir, forwardDir, limitMin.y, 0.05f);
            Handles.color = new Color(0, 0, 1, 0.1f);
            Handles.DrawSolidArc(bone.position, forwardDir, upDir, limitMax.z, 0.1f);
            Handles.DrawSolidArc(bone.position, forwardDir, upDir, limitMin.z, 0.1f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
            {
                if (Head != null)
                {
                    Gizmos.color = Color.yellow;
                    //Gizmos.DrawLine(Head.position, Head.position + Head.up * 0.1f);
                    DebugDrawAngles(Head, HeadLimitMax, HeadLimitMin);
                }
                if (Neck != null)
                {
                    //Gizmos.DrawLine(Neck.position, Neck.position + Neck.up * 0.1f);
                    DebugDrawAngles(Neck, NeckLimitMax, NeckLimitMin);
                }
                if (Chest != null)
                {
                    //Gizmos.DrawLine(Chest.position, Chest.position + Chest.up * 0.1f);
                    DebugDrawAngles(Chest, ChestLimitMax, ChestLimitMin);
                }
            }
        }
#endif

    }

#if !COMPILER_UDONSHARP && UNITY_EDITOR

    /// <summary>
    /// シーン再生前にLookAtIKの状態を更新する
    /// </summary>
    public class LockAtIKAutoLock : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            var sceneRootObjects = scene.GetRootGameObjects();

            List<LookAtIK> sceneLookAtIKs = new List<LookAtIK>();

            foreach(var sceneRootObject in  sceneRootObjects)
            {
                var lookAtIKs = sceneRootObject.GetComponentsInChildren<LookAtIK>();
                sceneLookAtIKs.AddRange(lookAtIKs);
            }

            foreach(var lookAtIK in sceneLookAtIKs)
            {
                Debug.Log($"Update LookAtIK Offset");

                if (lookAtIK.Head)
                {
                    lookAtIK._headDefaultLocalPos = lookAtIK.Head.localPosition;
                    lookAtIK._headDefaultLocalRot = lookAtIK.Head.localRotation;
                }
                if (lookAtIK.Neck)
                {
                    lookAtIK._neckDefaultLocalPos = lookAtIK.Neck.localPosition;
                    lookAtIK._neckDefaultLocalRot = lookAtIK.Neck.localRotation;
                }
                if (lookAtIK.Chest)
                {
                    lookAtIK._chestDefaultLocalPos = lookAtIK.Chest.localPosition;
                    lookAtIK._chestDefaultLocalRot = lookAtIK.Chest.localRotation;

                    var parent = lookAtIK.Chest.parent;

                    if (parent != null)
                    {
                        lookAtIK._chestParentDefaultLocalPos = parent.localPosition;
                        lookAtIK._chestParentDefaultLocalRot = parent.localRotation;
                    }
                }
            }
        }
    }
#endif
}

