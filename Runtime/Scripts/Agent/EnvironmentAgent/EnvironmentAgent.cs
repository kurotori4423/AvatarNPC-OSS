
using Kurotori.UdonIK;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Kurotori.UdonNPC.Environment
{
    public enum FacialType
    {
        Neutral = 0,
        Joy,
        Fun,
        Angry,
        Sorrow,
        Suprised,
        Sleep,
        Rubbing,
        Custom1,
        Custom2,
        Custom3,
        Custom4,
        Custom5,
    }

    /// <summary>
    /// 環境型エージェント
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class EnvironmentAgent : IAgent
    {
        [Header("必須コンポーネント群")]
        [SerializeField, Tooltip("ロコモーションコンポーネント")]
        public ILocomotion m_locomotion;
        [SerializeField, Tooltip("アニメーター")]
        public Animator m_animator;
        [SerializeField, Tooltip("位置同期用コンテナ")]
        public AgentSyncer m_syncer;
        [SerializeField, Tooltip("LookAtIK")]
        public LookAtIK m_lookAtIK;
        [SerializeField, Tooltip("ナデIK")]
        public RubIK m_rubIK;

        [Header("パラメーター")]
        [SerializeField, Tooltip("通常ステートの名前")]
        public string IdleStateName = "IDLE";
        [SerializeField, Tooltip("環境トリガーの実行確率")]
        float m_ActionTriggerRequestAcceptRate = 1.0f;
        [SerializeField, Tooltip("LookAtの追従変更速度")]
        float m_lookAtBlendChangeSpeed = 10.0f;
        [SerializeField, Tooltip("最初のアクション")]
        IEAction m_firstAction;
        [SerializeField, Tooltip("利用可能な環境アクションがない場合の再検索間隔（秒）")]
        private float m_actionSelectionRetryInterval = 1.0f;

        [SerializeField, Tooltip("歩く速度")]
        public float WalkSpeed = 1.5f;
        [SerializeField, Tooltip("走る速度")]
        public float RunSpeed = 3.0f;

        [Header("瞬き")]
        [Tooltip("瞬きの早さ"), Range(0.01f, 0.5f)]
        public float BlinkSpeed = 0.2f;
        [Tooltip("瞬きの頻度"), Range(0, 1)]
        public float BlinkFrequency = 1.0f;

        [Header("デバッグ")]
        [SerializeField]
        public TextMeshProUGUI m_debugText;
        [SerializeField]
        public GameObject m_debugWindow;

        private bool m_debugDisplayEnabled = true;


        /// <summary>
        /// 現在持っているアニメーターのステート一覧（エディタ拡張によって自動設定されます。）
        /// </summary>
        [HideInInspector]
        public string[] m_hasAnimStates;



        #region UdonSync

        [UdonSynced, FieldChangeCallback(nameof(CurrentActionID))]
        int m_currentActionID = -1;

        /// <summary>
        /// 現在のアクションID
        /// </summary>
        public int CurrentActionID
        {
            get { return m_currentActionID; }
            set
            {
                m_currentActionID = value;
                OnChangeCurrentActionID();

                UpdateDebugText();
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(NextReservedActionID))]
        int m_nextReservedActionID = -1;

        public int NextReservedActionID
        {
            get { return m_nextReservedActionID; }
            set
            {
                m_nextReservedActionID = value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }

                UpdateDebugText();
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(IsRunningCancelAction))]
        bool m_isRunningCancel = false;

        public bool IsRunningCancelAction
        {
            get { return m_isRunningCancel; }
            set
            {
                m_isRunningCancel = value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }

                UpdateDebugText();
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(CurrentAnimState))]
        private string m_sCurrentAnimState;

        /// <summary>
        /// 現在のアニメーションステート
        /// </summary>
        public string CurrentAnimState
        {
            get => m_sCurrentAnimState;
            set
            {
                m_sCurrentAnimState = value;


                if (!Networking.IsOwner(gameObject))
                {
                    m_animator.CrossFadeInFixedTime(CurrentAnimState, m_sCurrentFadeTime, m_sAnimLayer);
                }

                UpdateDebugText();
            }
        }

        [UdonSynced]
        private float m_sCurrentFadeTime = 0.25f;

        [UdonSynced]
        private int m_sAnimLayer = 0;

        [UdonSynced, FieldChangeCallback(nameof(LocomotionStop))]
        private bool m_sLocomotionStop = false;

        /// <summary>
        /// 経路探索の停止状態
        /// </summary>
        public bool LocomotionStop
        {
            get => m_sLocomotionStop;
            set
            {
                m_sLocomotionStop = value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();

                    if (m_sLocomotionStop)
                    {
                        // 停止時にポジションを強制的に同期する
                        //m_syncer.ManualSyncPosition();
                    }
                }
                else
                {
                    if (m_sLocomotionStop)
                    {
                        // 停止時に位置を強制変更
                        //m_syncer.ForceSyncPosition();
                    }
                }

                m_locomotion.IsStop = m_sLocomotionStop;

                UpdateDebugText();
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(ActionState))]
        private int m_sActionState = 0;

        /// <summary>
        /// アクション内での状態を同期する変数
        /// </summary>
        public int ActionState
        {
            get => m_sActionState;
            set
            {
                m_sActionState = value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }

                // アクションステートが変更されたことを通知する
                if (m_currentAction != null)
                {
                    m_currentAction.OnChangeActionState(ActionState);
                }

                UpdateDebugText();
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(LookAtBlendRate))]
        private float m_sLookAtBlendRate = 0.0f;

        /// <summary>
        /// LookAtIKのブレンド率
        /// </summary>
        public float LookAtBlendRate
        {
            get => m_sLookAtBlendRate;
            set
            {
                m_sLookAtBlendRate = value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(LookAtTarget))]
        private int m_lookAtTargetID = 0;

        /// <summary>
        /// 現在見ている物体
        ///  0 : 何も見ていない
        /// -1 : アクション指定オブジェクト
        ///  1~: プレイヤー
        /// </summary>
        public int LookAtTarget
        {
            get => m_lookAtTargetID;
            set
            {
                m_lookAtTargetID = value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }

                LookTargetUpdate();
            }
        }

        private void LookTargetUpdate()
        {
            if (!Utilities.IsValid(m_lookAtIK)) return;

            if (LookAtTarget > 0)
            {
                // プレイヤーを見ている場合
                var player = VRCPlayerApi.GetPlayerById(m_lookAtTargetID);
                if (Utilities.IsValid(m_lookAtIK) && Utilities.IsValid(m_lookAtTarget) && Utilities.IsValid(player))
                {
                    m_lookAtTarget.position = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                }
            }
            else if (LookAtTarget < 0)
            {
                if (Utilities.IsValid(m_currentAction) && Utilities.IsValid(m_lookAtTarget))
                {
                    // アクション指定オブジェクトを見ている場合
                    m_lookAtTarget.position = m_currentAction.GetActionLookAtPoint();
                }
            }
            else
            {
                // どこも見ていないとき
                if (Utilities.IsValid(m_lookAtTarget))
                {
                    m_lookAtTarget.position = m_lookAtIK.Head.position + m_lookAtIK.GetBaseHeadForwardDir();
                }
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(FacialState))]
        private int m_FacialState = 0;

        /// <summary>
        /// 表情の状態
        /// </summary>
        public int FacialState
        {
            get => m_FacialState;
            set
            {
                m_FacialState = (int)value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(MoveSpeed))]
        private float m_sMoveSpeed;

        public float MoveSpeed
        {
            get { return m_sMoveSpeed; }
            set
            {
                m_sMoveSpeed = (float)value;

                if (Networking.IsOwner(gameObject))
                {
                    RequestSerialization();
                }

                m_locomotion.SetSpeed(MoveSpeed);

                UpdateDebugText();
            }
        }


        #endregion

        private Transform m_lookAtTarget;

        private float m_lookatBlendRateSmooth = 0.0f;
        private float m_prevLookAtBlendRate = 0.0f;

        private EnvironmentAgentManager m_environmentManager;


        private IEAction m_currentAction;
        private IEAction m_nextAction;

        // 遅延イベントはキャンセルできないため、待機状態と予約状態を分けて多重実行を防ぐ。
        private bool m_isWaitingForFirstAction;
        private bool m_isFirstActionRetryScheduled;
        private bool m_isWaitingForNextAction;
        private bool m_isNextActionRetryScheduled;

        private int m_agentID = 0;
        public int GetAgentID()
        {
            return m_agentID;
        }

        /// <summary>
        /// FacialのAnimatorパラメーターを持っているかどうか
        /// </summary>
        private bool m_hasFacialParam = false;
        private string m_facialParamName = "Facial";
        private AnimatorControllerParameterType m_facialParamType = AnimatorControllerParameterType.Int;


        #region 瞬き
        /// <summary>
        /// 瞬き用のAnimatorパラメーターを持っているかどうか
        /// </summary>
        private bool m_hasBlinkParam = false;
        readonly private string m_blinkParamName = "Blink";
        readonly private AnimatorControllerParameterType m_blinkParamType = AnimatorControllerParameterType.Float;

        private float m_nextBlinkTime = 0.0f;

        #endregion

        public EnvironmentAgentManager GetManager()
        {
            return m_environmentManager;
        }

        public LookAtIK GetLookAtIK()
        {
            return m_lookAtIK;
        }

        /// <summary>
        /// 次のアクションを指定する
        /// </summary>
        /// <param name="nextAction"></param>
        public void SetNextAction(IEAction nextAction)
        {
            m_nextAction = nextAction;
        }

        /// <summary>
        /// アニメーションパラメーターが存在するかどうかチェック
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

        public void Setup(int id, EnvironmentAgentManager manager)
        {
            Debug.Log($"EnvAgent:[{this.name}] Setup({id})");

            m_environmentManager = manager;

            m_agentID = id;

            m_hasFacialParam = HasAnimatorParameter(m_facialParamName, m_facialParamType, m_animator);

            m_hasBlinkParam = HasAnimatorParameter(m_blinkParamName, m_blinkParamType, m_animator);

            if (m_locomotion)
            {
                m_locomotion.Setup();
                m_locomotion.NoticeAgent = this;
            }
            else
            {
                Debug.LogError($"EnvAgent:[{this.name}] Locomotion is not found.");
            }

            if (m_lookAtIK)
            {
                m_lookAtTarget = m_lookAtIK.LookAtTarget;
            }

            var action = m_environmentManager.GetActionFromID(CurrentActionID);

            if (CurrentActionID > 0)
            {
                m_currentAction = action;
            }

            CurrentAnimState = IdleStateName;

            if (m_lookAtIK != null)
            {
                m_lookAtIK.CustomUpdate = true;
            }

            if (m_rubIK != null)
            {
                m_rubIK.CustomUpdate = true;
            }

        }

        public override void OnArrived()
        {
            if (m_currentAction == null)
            {
                m_currentAction = m_environmentManager.GetActionFromID(CurrentActionID);
            }

            Debug.Log($"EnvAgent:[{this.name}] OnArrived[{(m_currentAction != null ? m_currentAction.name : "INVALID_ACTION")}]");

            if (Utilities.IsValid(m_currentAction))
            {
                m_currentAction.OnArrived();
            }

            if (Utilities.IsValid(Networking.LocalPlayer) && Networking.LocalPlayer.IsOwner(gameObject))
            {
                // オーナーの場合は到着位置を即同期する
                if (Utilities.IsValid(m_syncer))
                {
                    m_syncer.ManualSyncPosition();
                    m_syncer.ForceSyncPositionOwner();
                }
                else
                {
                    Debug.LogWarning($"EnvAgent:[{this.name}] OnArrived Syncer is not found.");
                }
            }

            Debug.Log($"EnvAgent:[{this.name}] OnArrived[{(m_currentAction != null ? m_currentAction.name : "INVALID_ACTION")}] END");
        }

        /// <summary>
        /// アクションが変更されたとき
        /// </summary>
        public void OnChangeCurrentActionID()
        {
            if (!Utilities.IsValid(m_environmentManager))
            {
                Debug.LogWarning($"EnvAgnet:[{this.name}] : OnChangeCurrentActionID EnvironmentAgentManager is not found.");
                return;
            }

            Debug.Log($"EnvAgent:[{this.name}] OnChangeCurrentActionID -> [{CurrentActionID}]");

            if (!Networking.IsOwner(gameObject) && m_currentAction != null)
            {
                // クライアントでの終了処理を行う
                m_currentAction.OnEndActionClient();
            }

            // アクションを返却する
            if (m_currentAction != null)
            {
                m_currentAction.m_userAgent = null;
            }

            m_currentAction = m_environmentManager.GetActionFromID(CurrentActionID);

            if (m_currentAction != null)
            {
                // 変更されたアクションを実行する
                m_currentAction.StartAction(this);
            }

            if (Networking.IsOwner(gameObject))
            {
                // マネージャにアクションIDが変化したことを通知
                m_environmentManager.OnChangeActionID();
            }
        }

        /// <summary>
        /// トリガーアクションが利用可能かどうかチェックする
        /// </summary>
        /// <param name="trigger"></param>
        /// <returns></returns>
        public bool CheckTriggerActionInvokable(IEActionTrigger trigger)
        {
            if (CanInvokeTrigger(trigger) && ((m_currentAction == null) || m_currentAction.IsCancelable()))
            {
                var nextAction = trigger.GetNextAction(m_agentID);
                var usedActions = m_environmentManager.GetCurrentUsingAction();

                if (m_environmentManager.ActionUsable(this, nextAction, usedActions))
                {
                    // アクションが利用可能な場合
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// トリガーアクションを受け入れて実行する。
        /// </summary>
        /// <param name="nextAction">次のアクション</param>
        public void AcceptTriggerAction(IEAction nextAction)
        {
            // トリガーによる遷移を優先し、待機中の自動選択を無効化する。
            m_isWaitingForNextAction = false;
            NextReservedActionID = nextAction.ActionID;
            m_nextAction = nextAction;

            // アクションの割り込み処理を行う。
            if (m_currentAction != null)
            {
                m_currentAction.CancelAction();
            }
        }

        /// <summary>
        /// 初回アクションが存在する場合はアクションを実行する
        /// </summary>
        public void StartFirstAction()
        {
            if (m_firstAction != null)
            {
                m_isWaitingForFirstAction = false;
                var firstActionIndex = m_firstAction.ActionID;
                m_currentAction = null;
                CurrentActionID = firstActionIndex;
                RequestSerialization();

                return;
            }
        }

        /// <summary>
        /// 初回アクションがない場合はランダムで実行可能なアクションを実行する
        /// </summary>
        public void SelectFirstAction()
        {
            if (!Networking.IsOwner(gameObject) || m_firstAction != null)
            {
                return;
            }

            var usableActions = m_environmentManager.GetUsableEnvronmentActions(this);

            if (usableActions == null || usableActions.Length == 0)
            {
                if (!m_isWaitingForFirstAction)
                {
                    Debug.LogWarning($"EnvAgent:[{this.name}] SelectFirstAction Can't find usableActions");
                }

                m_isWaitingForFirstAction = true;
                ScheduleFirstActionRetry();
                return;
            }

            m_isWaitingForFirstAction = false;
            var nextActionIndex = Random.Range(0, usableActions.Length);

            if (CurrentActionID == usableActions[nextActionIndex].ActionID)
            {
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(RestartAction));
            }
            else
            {
                m_currentAction = null; // 初回でIDが被り変更時にユーザーが消される場合があるのでnullにする。
                CurrentActionID = usableActions[nextActionIndex].ActionID;
            }

            Debug.Log($"EnvAgent:[{this.name}] SelectFirstAction -> [{CurrentActionID}]");
        }

        /// <summary>
        /// 初回アクションの選択を一定時間後に再試行する。
        /// </summary>
        public void RetrySelectFirstAction()
        {
            m_isFirstActionRetryScheduled = false;

            if (!m_isWaitingForFirstAction || !Networking.IsOwner(gameObject))
            {
                return;
            }

            SelectFirstAction();
        }

        /// <summary>
        /// 初回アクションの再試行を未予約の場合だけ登録する。
        /// </summary>
        private void ScheduleFirstActionRetry()
        {
            if (m_isFirstActionRetryScheduled)
            {
                return;
            }

            m_isFirstActionRetryScheduled = true;
            SendCustomEventDelayedSeconds(nameof(RetrySelectFirstAction), Mathf.Max(0.1f, m_actionSelectionRetryInterval));
        }

        /// <summary>
        /// アクションがキャンセルされたとき
        /// </summary>
        public void OnCancelAction()
        {
            if (Networking.IsOwner(gameObject))
            {
                if (m_currentAction)
                {


                    var cancelAction = m_currentAction.GetCancelAction();

                    var usedList = m_environmentManager.GetCurrentUsingAction();

                    var cancelActionStr = cancelAction == null ? "NULL" : cancelAction.ActionID.ToString();

                    Debug.Log($"EnvAgent:[{this.name}] action = {cancelActionStr}");
                    // キャンセルアクションをまず実行する

                    if (cancelAction != null && m_environmentManager.ActionUsable(this, cancelAction, usedList))
                    //if(cancelAction != null && cancelAction.IsUsable(this))
                    {
                        // キャンセルアクションが存在し、実行可能
                        CurrentActionID = cancelAction.ActionID;

                        IsRunningCancelAction = true;
                        RequestSerialization();
                    }
                    else
                    {
                        // 存在しない場合は指定された次のアクションを実行する。
                        SetupNextAction();
                    }
                }
            }
        }

        /// <summary>
        /// アクションが終了したとき
        /// </summary>
        public void OnEndAction()
        {
            Debug.Log($"EnvAgent:[{this.name}] OnEndAction -> [{CurrentActionID}]");

            if (Networking.IsOwner(gameObject))
            {
                if (IsRunningCancelAction)
                {
                    // このアクションがキャンセルアクションの場合
                    IsRunningCancelAction = false;
                }
                else
                {
                    // キャンセルアクションではない場合は
                    // 次のアクションを取得
                    m_nextAction = m_currentAction.GetNextAction();
                    if (m_nextAction != null)
                    {
                        NextReservedActionID = m_nextAction.ActionID;
                    }
                    else
                    {
                        NextReservedActionID = -1;
                    }
                }

                // 次に行うアクションを現在のアクションに登録する
                SetupNextAction();
            }
        }

        /// <summary>
        /// 次に実行するアクションを準備する
        /// </summary>
        private void SetupNextAction()
        {
            if (m_nextAction != null)
            {
                var usedList = m_environmentManager.GetCurrentUsingAction();
                Debug.Log($"EnvAgent:[{this.name}] SetupNextAction hasNextAction");
                // 次のアクションが登録されていても、利用できない場合はこの行動を行わない
                if (!m_environmentManager.ActionUsable(this, m_nextAction, usedList))
                {
                    m_nextAction = null;
                    NextReservedActionID = -1;
                }
            }

            if (m_nextAction == null)
            {
                Debug.Log($"EnvAgent:[{this.name}] SetupNextAction null NextAction");

                // 次に実行するアクションがない場合
                // 環境マネージャから利用可能なアクションを取得する
                var usableActions = m_environmentManager.GetUsableEnvronmentActions(this);

                if (usableActions == null || usableActions.Length == 0)
                {
                    if (!m_isWaitingForNextAction)
                    {
                        Debug.LogWarning($"EnvAgent:[{this.name}] SetupNextAction Can't find usableActions");
                    }

                    // アクションの利用状況が変わるまで、低頻度で再検索する。
                    m_isWaitingForNextAction = true;
                    ScheduleNextActionRetry();
                    return;
                }

                m_isWaitingForNextAction = false;
                // 次に実行するアクションを選択する。とりあえずランダムで

                var nextActionIndex = Random.Range(0, usableActions.Length);

                m_nextAction = usableActions[nextActionIndex];
                NextReservedActionID = m_nextAction.ActionID;

                Debug.Log($"EnvAgent:[{this.name}] SelectNextAction:[{NextReservedActionID}] : {m_nextAction.name}");
            }

            m_isWaitingForNextAction = false;

            if (m_nextAction.ActionID == CurrentActionID)
            {
                // 次のアクションが現在のアクションIDと同じだった場合
                // 現在のアクションを再実行する
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(RestartAction));
                m_nextAction = null;
                NextReservedActionID = -1;
            }
            else
            {
                // 次のアクションが現在のアクションと異なる場合はアクションIDを変更して同期する
                CurrentActionID = m_nextAction.ActionID;
                RequestSerialization();
                m_nextAction = null;
                NextReservedActionID = -1;
            }
        }

        /// <summary>
        /// 次回アクションの選択を一定時間後に再試行する。
        /// </summary>
        public void RetrySetupNextAction()
        {
            m_isNextActionRetryScheduled = false;

            if (!m_isWaitingForNextAction || !Networking.IsOwner(gameObject))
            {
                return;
            }

            SetupNextAction();
        }

        /// <summary>
        /// 次回アクションの再試行を未予約の場合だけ登録する。
        /// </summary>
        private void ScheduleNextActionRetry()
        {
            if (m_isNextActionRetryScheduled)
            {
                return;
            }

            m_isNextActionRetryScheduled = true;
            SendCustomEventDelayedSeconds(nameof(RetrySetupNextAction), Mathf.Max(0.1f, m_actionSelectionRetryInterval));
        }

        private void Update()
        {
            if (Networking.IsOwner(gameObject))
            {
                if (m_currentAction != null)
                {
                    m_currentAction.OwnerUpdate();
                }
            }
            else
            {
                if (m_currentAction != null)
                {
                    m_currentAction.ClientUpdate();
                }
            }

            // 瞬き処理

            if (m_hasBlinkParam && !Mathf.Approximately(BlinkFrequency, 0))
            {
                if (m_nextBlinkTime + BlinkSpeed < Time.time)
                {


                    var nextTime = Random.Range(Mathf.Lerp(2.0f, 0.5f, BlinkFrequency), Mathf.Lerp(10.0f, 5.0f, BlinkFrequency));

                    m_nextBlinkTime = Time.time + nextTime + BlinkSpeed;
                }
                else
                {

                    var t = 1.0f - Mathf.Clamp01((m_nextBlinkTime - Time.time) / BlinkSpeed);

                    float blinkValue = 0;
                    if (t <= 0.5f)
                    {
                        blinkValue = Mathf.Lerp(0, 1, t * 2);
                    }
                    else
                    {
                        blinkValue = Mathf.Lerp(1, 0, (t - 0.5f) * 2.0f);
                    }

                    m_animator.SetFloat(m_blinkParamName, blinkValue);
                }
            }


        }

        private void LateUpdate()
        {

            // LookAtTarget
            if (m_lookAtIK != null)
            {
                LookTargetUpdate();
                // 滑らかに変化するようにする
                var smoothRate = 1.0f - Mathf.Exp(-m_lookAtBlendChangeSpeed * 10.0f * Time.deltaTime);
                if (LookAtTarget == 0)
                {
                    m_lookatBlendRateSmooth = Mathf.Lerp(m_lookatBlendRateSmooth, 0, smoothRate);
                }
                else
                {
                    m_lookatBlendRateSmooth = Mathf.Lerp(m_lookatBlendRateSmooth, LookAtBlendRate, smoothRate);
                }

                m_lookAtIK.LookAtBlendRate = m_lookatBlendRateSmooth;
                m_prevLookAtBlendRate = m_lookatBlendRateSmooth;

                m_lookAtIK.IKUpdate();
            }


            bool isRubbing = false;
            if (m_rubIK != null)
            {
                m_rubIK.IKUpdate();
                isRubbing = m_rubIK.IsRubbing;
            }

            var currentFacialState = FacialState;

            if (isRubbing)
            {
                currentFacialState = (int)FacialType.Rubbing;
            }

            if (m_hasFacialParam)
            {
                m_animator.SetInteger("Facial", (int)currentFacialState);
            }
        }

        /// <summary>
        /// トリガーアクションが実行可能かどうかをチェック
        /// </summary>
        /// <param name="trigger"></param>
        /// <returns></returns>
        private bool CanInvokeTrigger(IEActionTrigger trigger)
        {
            var rand = Random.Range(0.0f, 1.0f);

            if (rand <= m_ActionTriggerRequestAcceptRate)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 現在のアクションを再実行する
        /// </summary>
        public void RestartAction()
        {
            Debug.Log($"EnvAgent:[{this.name}] RestartAction -> [{CurrentActionID}]");

            m_currentAction = m_environmentManager.GetActionFromID(CurrentActionID);

            if (m_currentAction == null) return;

            m_currentAction.StartAction(this);
        }

        #region Locomotion
        public ILocomotion GetLocomotion()
        {
            return m_locomotion;
        }

        public void SetDestination(Vector3 position)
        {
            m_locomotion.SetDestination(position);
            if (m_syncer != null)
            {
                m_syncer.SyncDestination(position);
            }
        }

        public void SetDestinationWithDir(Vector3 position, float angle)
        {
            m_locomotion.SetDestination(position, angle);
            if (m_syncer != null)
            {
                m_syncer.SyncDestination(position, angle);
            }
        }

        /// <summary>
        /// SetPositionと違ってこちらは同期も伴う
        /// </summary>
        /// <param name="pos"></param>
        public void TeleportTo(Vector3 pos)
        {
            m_locomotion.SetPosition(pos);
            m_locomotion.SetDestination(pos);

            if (m_syncer != null)
            {
                m_syncer.TeleportTo(pos);
            }
        }

        #endregion

        #region Animation

        /// <summary>
        /// アニメーションステートを変更する
        /// </summary>
        /// <param name="stateName">変更しようとするステート名</param>
        /// <param name="fadeTime">変更対象のフェードタイム</param>
        /// <param name="layer">変更レイヤー</param>
        /// <returns>ステートの変更に成功したかどうか</returns>
        public bool ChangeAnimState(string stateName, float fadeTime, int layer)
        {
            if (AnimatorStateExist(stateName))
            {
                m_sCurrentAnimState = stateName;
                m_sCurrentFadeTime = fadeTime;
                m_sAnimLayer = layer;
                RequestSerialization();

                m_animator.CrossFadeInFixedTime(stateName, fadeTime, layer);

                return true;
            }
            else
            {
                Debug.LogWarning($"EnvAgent:[{this.name}] don't exist {stateName} state.");

                return false;
            }
        }

        /// <summary>
        /// 指定したアニメーションが終了しているかどうか確認する
        /// </summary>
        /// <param name="animStateName">アニメーションステート名</param>
        /// <param name="layer">レイヤー</param>
        /// <param name="loopTime">ループ回数</param>
        /// <returns></returns>
        public bool CheckAnimationEnd(string animStateName, int layer, float loopTime)
        {
            AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(layer);
            if (stateInfo.shortNameHash == Animator.StringToHash(animStateName) && Mathf.FloorToInt(stateInfo.normalizedTime) >= loopTime)
            {
                // まだ遷移中だったらスキップする
                if (m_animator.IsInTransition(layer))
                {
                    return false;
                }

                return true;
            }
            return false;
        }

        public bool CheckCurrentAnimationEnd(int layer, float loopTime)
        {
            AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(layer);
            if (stateInfo.shortNameHash == Animator.StringToHash(CurrentAnimState) && Mathf.FloorToInt(stateInfo.normalizedTime) >= loopTime)
            {
                // まだ遷移中だったらスキップする
                if (m_animator.IsInTransition(layer))
                {
                    return false;
                }

                return true;
            }
            return false;
        }

        /// <summary>
        /// 現在のアニメーションステートが今の指定したアニメーションかどうか
        /// </summary>
        /// <param name="animStateName"></param>
        /// <param name="layer"></param>
        /// <returns></returns>
        public bool CheckCurrentAnimState(string animStateName, int layer)
        {
            AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(layer);
            return stateInfo.shortNameHash == Animator.StringToHash(animStateName);
        }

        public void ReturnIdleAnimState(float fadeTime, int layer)
        {
            ChangeAnimState(IdleStateName, fadeTime, layer);
        }

        public bool AnimatorStateExist(string stateName)
        {
            foreach (var name in m_hasAnimStates)
            {
                if (stateName.Equals(name))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion


        /// <summary>
        /// エージェントの頭の位置を取得【LookAtIKが設定されていない場合、エージェントの座標が返却されます】
        /// </summary>
        /// <returns></returns>
        public Vector3 GetAgentHeadPos()
        {
            if (m_lookAtIK != null)
            {
                return m_lookAtIK.Head.position;
            }
            else
            {
                return transform.position;
            }
        }

        public void ChangeDebugDisplay(bool enable)
        {
            m_debugDisplayEnabled = enable;

            UpdateDebugText();
        }

        void UpdateDebugText()
        {
            if (m_debugDisplayEnabled)
            {

                if (m_debugText != null)
                {

                    if (m_debugWindow) m_debugWindow.SetActive(true);

                    var debugText = "";

                    debugText =
                        $"Agent[{m_agentID}]\n" +
                        $"Owner:[{Networking.GetOwner(gameObject).playerId}]:{Networking.GetOwner(gameObject).displayName}\n" +
                        $"Action:[{CurrentActionID}] {(m_currentAction != null ? m_currentAction.name : "INVARID_ACTION")}\n" +
                        $"NextAction:[{NextReservedActionID}] {(m_nextAction != null ? m_nextAction.name : "INVARID_ACTION")}\n" +
                        $"IsRunningCancelAciton:{IsRunningCancelAction}\n" +
                        $"ActionState:{ActionState}\n" +
                        $"LocomotionStop:{LocomotionStop}\n" +
                        $"Speed: {MoveSpeed}\n" +
                        $"AnimState:{CurrentAnimState}\n";
                    m_debugText.text = debugText;
                }
            }
            else
            {
                if (m_debugText != null)
                {
                    if (m_debugWindow) m_debugWindow.SetActive(false);
                }
            }
        }

        public override void OnDeserialization()
        {
            UpdateDebugText();
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            UpdateDebugText();
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        private void OnDrawGizmos()
        {

        }
#endif
    }
}
