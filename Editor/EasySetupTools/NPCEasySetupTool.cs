using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Kurotori.UdonNPC;
using UnityEngine.AI;
using Kurotori.UdonNPC.Environment;
using UdonSharpEditor;
using Kurotori.UdonIK;
using System.Linq;
using UnityEditor.Animations;
using TMPro;
using System.IO;

namespace Kurotori.AvatarNPC.Tools
{

    /// <summary>プロジェクトのアバターにNPCとして必要な構成を追加する。</summary>
    public class NPCEasySetupTool : EditorWindow
    {
        // 埋め込みパッケージと配布パッケージの両方で、アセットを配置場所に依存せず参照する。
        private const string BannerGuid = "11e1724baa4031d4281f60db4d7df7d2";
        private const string AnimatorTemplateGuid = "a15fb83d30cf0db45972f954761b9332";
        private const string DebugViewGuid = "4e5b4d1e234f4fa46a7c8408a8737dee";
        private const string DebugWindowGuid = "ca97cd004b364614fbad876c104f8c19";

        private Animator m_avatar;

        /// <summary>
        /// MissingScriptを削除する
        /// </summary>
        private bool m_removeMissingScript = true;

        private int selectedLayer = 9;

        /// <summary>
        /// エージェントに内蔵するアクション
        /// </summary>
        private List<GameObject> m_inAgentActionPrefabs;

        private Texture2D m_bunner;

        private readonly string[] _tabToggles = {"基本設定","アニメーター設定","詳細設定" };
        private int _tabIndex;

        #region アニメーター設定関連

        private AnimationClip m_naturalFace;
        private AnimationClip m_joyFace;
        private AnimationClip m_funFace;
        private AnimationClip m_angryFace;
        private AnimationClip m_sorrowFace;
        private AnimationClip m_suprisedFace;
        private AnimationClip m_sleepFace;
        private AnimationClip m_rubbingFace;
        private AnimationClip m_custom1Face;
        private AnimationClip m_custom2Face;
        private AnimationClip m_custom3Face;
        private AnimationClip m_custom4Face;
        private AnimationClip m_custom5Face;

        private string m_animatorControllerSavePath = "Assets/NPCController";

        #endregion


        [MenuItem("AvatarNPC/Easy Setup Tool")]
        public static void ShowWindow()
        {
            var window = GetWindow<NPCEasySetupTool>("Easy Setup Tool");

            window.minSize = new Vector2(512, window.minSize.y);
            window.maxSize = new Vector2(512, window.maxSize.y);
        }

        private void OnEnable()
        {
            m_bunner = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(BannerGuid));
        }

        private void OnGUI()
        {
            GUILayout.Label(m_bunner, GUILayout.Width(512), GUILayout.Height(90));

            GUILayout.Space(30);

            if(m_inAgentActionPrefabs == null)
            {
                m_inAgentActionPrefabs = new List<GameObject>();
            }

            GUIStyle centeredStyle = new GUIStyle(GUI.skin.label);
            centeredStyle.alignment = TextAnchor.MiddleCenter;

            GUIStyle headerStyle = new GUIStyle(GUI.skin.label);
            headerStyle.fontStyle = FontStyle.Bold;


            GUILayout.Label("↓変換したいアバターをセットしてください。↓", centeredStyle);
            GUILayout.Space(10);
            m_avatar = EditorGUILayout.ObjectField(m_avatar, typeof(Animator), true, GUILayout.Height(30)) as Animator;

            GUILayout.Space(30);
            UdonSharpGUI.DrawUILine();

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _tabIndex = GUILayout.Toolbar(_tabIndex, _tabToggles, new GUIStyle(EditorStyles.toolbarButton), GUI.ToolbarButtonSize.Fixed);
            }

            switch(_tabIndex)
            {
                case 0:
                    {
                        GUILayout.Space(10);

                        GUILayout.BeginHorizontal();
                        GUILayout.Label(new GUIContent("エージェントの見た目のレイヤー指定","エージェントのメッシュなどのレイヤーを指定したレイヤーに変更します。"));
                        GUILayout.FlexibleSpace();
                        selectedLayer = EditorGUILayout.LayerField(selectedLayer, GUILayout.Width(100));
                        GUILayout.EndHorizontal();

                        GUILayout.BeginHorizontal();
                        GUILayout.Label(new GUIContent("不要なコンポーネントを削除する", "VRCAvatarSDK由来の不要なコンポーネント(PipelineManagerなど)または、Missing Scriptを削除します。"));
                        GUILayout.FlexibleSpace();
                        m_removeMissingScript = EditorGUILayout.Toggle(m_removeMissingScript);
                        GUILayout.EndHorizontal();

                        GUILayout.Space(10);

                        GUILayout.Label(new GUIContent("内蔵アクション・トリガー","NPCに埋め込むアクションやトリガーをセットします。"), headerStyle);
                        GUILayout.BeginHorizontal();

                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button("+", GUILayout.Width(30)))
                        {
                            m_inAgentActionPrefabs.Add(null);
                        }
                        GUILayout.EndHorizontal();

                        EditorGUILayout.BeginVertical(GUI.skin.box);

                        for (int i = 0; i < m_inAgentActionPrefabs.Count; i++)
                        {
                            GUILayout.BeginHorizontal();
                            m_inAgentActionPrefabs[i] = EditorGUILayout.ObjectField(m_inAgentActionPrefabs[i], typeof(GameObject), true) as GameObject;
                            if (GUILayout.Button("X", GUILayout.Width(30)))
                            {
                                m_inAgentActionPrefabs.RemoveAt(i);
                                GUILayout.EndHorizontal();
                                break;
                            }
                            GUILayout.EndHorizontal();
                        }

                        GUILayout.EndVertical();
                    }
                    break;
                case 1:
                    {
                        // アニメーターの設定
                        GUILayout.Space(10);
                        GUILayout.Label(new GUIContent("表情アニメーションオーバーライド","表情アニメーションを指定したアニメーションクリップに置き換えます。"), headerStyle);
                        GUILayout.Space(10);
                        m_naturalFace = EditorGUILayout.ObjectField("Natural", m_naturalFace, typeof(AnimationClip), true) as AnimationClip;
                        m_joyFace = EditorGUILayout.ObjectField("Joy", m_joyFace, typeof(AnimationClip), true) as AnimationClip;
                        m_funFace = EditorGUILayout.ObjectField("Fun", m_funFace, typeof(AnimationClip), true) as AnimationClip;
                        m_angryFace = EditorGUILayout.ObjectField("Angly", m_angryFace, typeof(AnimationClip), true) as AnimationClip;
                        m_sorrowFace = EditorGUILayout.ObjectField("Sorrow", m_sorrowFace, typeof(AnimationClip), true) as AnimationClip;
                        m_suprisedFace = EditorGUILayout.ObjectField("Suprised", m_suprisedFace, typeof(AnimationClip), true) as AnimationClip;
                        m_sleepFace = EditorGUILayout.ObjectField("Sleep", m_sleepFace, typeof(AnimationClip), true) as AnimationClip;
                        m_rubbingFace = EditorGUILayout.ObjectField("Rubbing", m_rubbingFace, typeof(AnimationClip), true) as AnimationClip;
                        m_custom1Face = EditorGUILayout.ObjectField("Custom1", m_custom1Face, typeof(AnimationClip), true) as AnimationClip;
                        m_custom2Face = EditorGUILayout.ObjectField("Custom2", m_custom2Face, typeof(AnimationClip), true) as AnimationClip;
                        m_custom3Face = EditorGUILayout.ObjectField("Custom3", m_custom3Face, typeof(AnimationClip), true) as AnimationClip;
                        m_custom4Face = EditorGUILayout.ObjectField("Custom4", m_custom4Face, typeof(AnimationClip), true) as AnimationClip;
                        m_custom5Face = EditorGUILayout.ObjectField("Custom5", m_custom5Face, typeof(AnimationClip), true) as AnimationClip;
                    }
                    break;
                case 2:
                    {
                        GUILayout.BeginHorizontal();

                        // セーブパス
                        GUILayout.Label("Animator Controllerの保存場所");
                        m_animatorControllerSavePath = EditorGUILayout.TextField( m_animatorControllerSavePath);
                        if(GUILayout.Button("フォルダ選択"))
                        {
                            string path = EditorUtility.OpenFolderPanel("Select Folder", "", "");
                            if (!string.IsNullOrEmpty(path))
                            {
                                m_animatorControllerSavePath = GetRelativePath(path);
                            }
                        }
                        GUILayout.EndHorizontal();
                    }
                    break;
            }




            GUILayout.FlexibleSpace();

            bool canSetup = m_animatorControllerSavePath.StartsWith("Assets/");
            if (!canSetup)
            {
                EditorGUILayout.HelpBox("Animator Controllerの保存パスが不正です。Assetsフォルダからスタートするパスを指定してください。", MessageType.Error);
            }

            // 内蔵アクションのプレハブがアセットかどうか確認する

            foreach(var inAgentAction in m_inAgentActionPrefabs)
            {
                if(inAgentAction != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(inAgentAction);

                    if(string.IsNullOrEmpty(assetPath))
                    {
                        EditorGUILayout.HelpBox($"{inAgentAction.name} はシーン内のオブジェクトです。アセットフォルダ内のプレハブから選択してください。", MessageType.Error);

                        canSetup = canSetup && false;
                    }
                }
            }


            canSetup = canSetup && (m_avatar != null);

            EditorGUI.BeginDisabledGroup(!canSetup);
            if (GUILayout.Button("セットアップ!", GUILayout.Height(50)))
            {
                Setup();
            }

            EditorGUI.EndDisabledGroup();
        }

        private string GetRelativePath(string fullPath)
        {
            string assetsPath = Application.dataPath;
            if (fullPath.StartsWith(assetsPath))
            {
                return "Assets" + fullPath.Substring(assetsPath.Length);
            }
            else
            {
                return fullPath; // Assetsフォルダー外のパスの場合、そのまま返す
            }
        }

        private void OverrideMotion(string stateName, AnimatorState state, AnimationClip clip)
        {
            if (state.name.Equals(stateName))
            {
                if (clip)
                {
                    state.motion = clip;
                }
            }
        }

        /// <summary>設定を書き換えられるコントローラーを利用者のプロジェクト側に作る。</summary>
        private AnimatorController CopyAnimatorController()
        {
            if (!m_animatorControllerSavePath.StartsWith("Assets/"))
            {
                Debug.LogError("Animator Controllerの保存先にAssets配下のフォルダーを指定してください。");
                return null;
            }

            var assetsRoot = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(Path.Combine(assetsRoot, m_animatorControllerSavePath.Substring("Assets/".Length)));
            if (!fullPath.StartsWith(assetsRoot, System.StringComparison.Ordinal))
            {
                Debug.LogError("Animator Controllerの保存先にAssets配下のフォルダーを指定してください。");
                return null;
            }

            var templatePath = AssetDatabase.GUIDToAssetPath(AnimatorTemplateGuid);
            if (string.IsNullOrEmpty(templatePath))
            {
                Debug.LogError("AvatarNPCのAnimator Controllerテンプレートが見つかりません。");
                return null;
            }

            var assetFolder = "Assets/" + fullPath.Substring(assetsRoot.Length).Replace('\\', '/').TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(assetFolder))
            {
                Directory.CreateDirectory(fullPath);
                // 作成直後のフォルダーをAssetDatabaseに認識させてから複製する。
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            var destinationPath = AssetDatabase.GenerateUniqueAssetPath($"{assetFolder}/{m_avatar.name}_AgentAnimator.controller");
            if (!AssetDatabase.CopyAsset(templatePath, destinationPath))
            {
                Debug.LogError($"Animator Controllerを作成できませんでした: {destinationPath}");
                return null;
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(destinationPath);
            if (controller == null)
            {
                AssetDatabase.DeleteAsset(destinationPath);
                Debug.LogError($"作成したAnimator Controllerを読み込めませんでした: {destinationPath}");
            }
            return controller;
        }

        /// <summary>コントローラーの準備ができたモデルにNPCの階層とコンポーネントを設定する。</summary>
        private void Setup()
        {
            var controller = CopyAnimatorController();
            if (controller == null)
            {
                return;
            }

            Undo.RecordObject(m_avatar, "Set AnimatorController");
            m_avatar.runtimeAnimatorController = controller;
            m_avatar.applyRootMotion = false;

            // 指定された表情だけを既定クリップから差し替える。
            foreach (var facialState in controller.layers[1].stateMachine.states)
            {
                var state = facialState.state;
                OverrideMotion("Natural", state, m_naturalFace);
                OverrideMotion("Joy", state, m_joyFace);
                OverrideMotion("Fun", state, m_funFace);
                OverrideMotion("Angry", state, m_angryFace);
                OverrideMotion("Sorrow", state, m_sorrowFace);
                OverrideMotion("Suprised", state, m_suprisedFace);
                OverrideMotion("Sleep", state, m_sleepFace);
                OverrideMotion("Rubbing", state, m_rubbingFace);
                OverrideMotion("Custom1", state, m_custom1Face);
                OverrideMotion("Custom2", state, m_custom2Face);
                OverrideMotion("Custom3", state, m_custom3Face);
                OverrideMotion("Custom4", state, m_custom4Face);
                OverrideMotion("Custom5", state, m_custom5Face);
            }

            var childrenTransforms = m_avatar.gameObject.transform.GetComponentsInChildren<Transform>().Select(e => e.gameObject).ToList();
            childrenTransforms.Add(m_avatar.gameObject);

            foreach(var obj in childrenTransforms)
            {
                obj.layer = selectedLayer;
            }

            if (m_removeMissingScript)
            {
                // 自分を含むすべての子供オブジェクトから参照切れのオブジェクトを削除する
                foreach(var obj in childrenTransforms)
                {
                    var missingCount = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(obj);

                    if(missingCount > 0)
                    {
                        Debug.Log($"Delete Missing Script: {obj.name} -> {missingCount}");
                    }

                    var pipelineManager = obj.GetComponent<VRC.Core.PipelineManager>();

                    if(pipelineManager != null )
                    {
                        DestroyImmediate(pipelineManager);
                    }
                    
                }
            }


            // 親オブジェクトを作成する
            var LocomoterObject = new GameObject($"{m_avatar.name}_agent");
            Undo.RegisterCreatedObjectUndo(LocomoterObject, "Create Locomotion Object");

            LocomoterObject.transform.position = m_avatar.transform.position;

            Undo.SetTransformParent(m_avatar.transform, LocomoterObject.transform, "Set Parent");

            // AgentCoreとSyncerを生成
            var agentCoreObj = new GameObject($"{m_avatar.name}_agentCore");
            Undo.RegisterCreatedObjectUndo(agentCoreObj, "Create Agent Core Object");
            var syncerObj = new GameObject("syncer");
            Undo.RegisterCreatedObjectUndo(syncerObj, "Create Agent Core Object");

            Undo.SetTransformParent(agentCoreObj.transform, LocomoterObject.transform, "Set agentCoreObj parent");
            agentCoreObj.transform.localPosition = Vector3.zero;
            agentCoreObj.transform.localRotation = Quaternion.identity;
            agentCoreObj.transform.localScale = Vector3.one;
            Undo.SetTransformParent(syncerObj.transform, agentCoreObj.transform, "Set syncer parent");
            syncerObj.transform.localPosition = Vector3.zero;
            syncerObj.transform.localRotation = Quaternion.identity;
            syncerObj.transform.localScale = Vector3.one;

            // LookAtIK用のオブジェクトを生成
            var lookAtIKObj = new GameObject("LookAtIK");
            Undo.RegisterCreatedObjectUndo(lookAtIKObj, "Create LookAtIKObj");
            var emptyObj = new GameObject("EmptyObj");
            Undo.RegisterCreatedObjectUndo(emptyObj, "Create EmptyObj");
            var lookAtTarget = new GameObject("LookAtTarget");
            Undo.RegisterCreatedObjectUndo(lookAtTarget, "Create LookAtTarget");

            // LookAtIKの親子関係を整理
            Undo.SetTransformParent(lookAtIKObj.transform, LocomoterObject.transform, "Set LookAtIK parent");
            lookAtIKObj.transform.localPosition = Vector3.zero;
            lookAtIKObj.transform.localRotation = Quaternion.identity;
            lookAtIKObj.transform.localScale = Vector3.one;
            
            Undo.SetTransformParent(emptyObj.transform, lookAtIKObj.transform, "Set EmptyObj parent");
            emptyObj.transform.localPosition = Vector3.zero;
            emptyObj.transform.localRotation = Quaternion.identity;
            emptyObj.transform.localScale = Vector3.one;
            
            Undo.SetTransformParent(lookAtTarget.transform, lookAtIKObj.transform, "Set LookAtTarget parent");
            lookAtTarget.transform.localPosition = Vector3.zero;
            lookAtTarget.transform.localRotation = Quaternion.identity;
            lookAtTarget.transform.localScale = Vector3.one;

            // RubIK用のオブジェクトを生成
            var rubIKObj = new GameObject("RubIK");
            Undo.RegisterCreatedObjectUndo(rubIKObj, "Create RubIK");

            var rubTarget = new GameObject("RubTarget");
            Undo.RegisterCreatedObjectUndo(rubTarget, "Create RubTarget");

            Undo.SetTransformParent(rubIKObj.transform, LocomoterObject.transform, "Set RubIK parent");
            rubIKObj.transform.localPosition = Vector3.zero;
            rubIKObj.transform.localRotation = Quaternion.identity;
            rubIKObj.transform.localScale = Vector3.one;
            Undo.SetTransformParent(rubTarget.transform, rubIKObj.transform, "Set RubTarget parent");
            rubIKObj.transform.localPosition = Vector3.zero;
            rubIKObj.transform.localRotation = Quaternion.identity;
            rubIKObj.transform.localScale = Vector3.one;

            // コンポ―ネントの設定
            Undo.RecordObject(LocomoterObject, "Add NavMeshAgentAILocomotion");
            var locomotion = LocomoterObject.AddUdonSharpComponent<NavMeshAgentAILocomotion>();

            var navmeshAgent = LocomoterObject.GetComponent<NavMeshAgent>();
            Undo.RecordObject(navmeshAgent, "Set properties");
            navmeshAgent.baseOffset = 0;
            navmeshAgent.speed = 0;
            navmeshAgent.angularSpeed = 0;
            navmeshAgent.acceleration = 0;
            navmeshAgent.stoppingDistance = 0.3f;
            navmeshAgent.autoBraking = false;
            navmeshAgent.radius = 0.25f;
            navmeshAgent.height = 2;
            navmeshAgent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            navmeshAgent.avoidancePriority = 50;

            navmeshAgent.autoTraverseOffMeshLink = false;
            navmeshAgent.autoRepath = true;


            Undo.RecordObject(agentCoreObj, "Add AgentCore");
            var agent = agentCoreObj.AddUdonSharpComponent<EnvironmentAgent>();
            Undo.RecordObject(syncerObj, "Add AgentSyncer");
            var syncer = syncerObj.AddUdonSharpComponent<AgentSyncer>();

            Undo.RecordObject(lookAtIKObj, "Add LookAtIK UdonSharpComponent");
            var lookAtIK = lookAtIKObj.AddUdonSharpComponent<LookAtIK>();

            Undo.RecordObject(rubIKObj, "Add RubIK UdonSharpComponent");
            var rubIK = rubIKObj.AddUdonSharpComponent<RubIK>();

            Undo.RecordObject(locomotion, "Set animator");
            locomotion.m_animator = m_avatar;

            Undo.RecordObject(syncer, "Set properties");
            syncer.m_agent = agent;
            syncer.m_locomotion = locomotion;

            Undo.RecordObject(agent, "Set properties");
            agent.m_locomotion = locomotion;
            agent.m_syncer = syncer;
            agent.m_animator = m_avatar;

            Undo.RecordObject(lookAtIK, "Set LookAtIK properties");
            lookAtIK.emptyGameObject = emptyObj;

            // IKセットアップ
            if(m_avatar.isHuman)
            {
                var head = m_avatar.GetBoneTransform(HumanBodyBones.Head);
                var neck = m_avatar.GetBoneTransform (HumanBodyBones.Neck);
                var chest = m_avatar.GetBoneTransform(HumanBodyBones.Chest);

                lookAtIK.Head = head;
                lookAtIK.Neck = neck;
                lookAtIK.Chest = chest;
                lookAtIK.LookAtTarget = lookAtTarget.transform;
            }

            
            if (m_avatar.isHuman)
            {
                var head = m_avatar.GetBoneTransform(HumanBodyBones.Head);

                var leftEye = m_avatar.GetBoneTransform(HumanBodyBones.LeftEye);
                var rightEye = m_avatar.GetBoneTransform(HumanBodyBones.RightEye);

                var headCenter = new GameObject("Rub_HeadCenter");

                headCenter.transform.parent = head;
                headCenter.transform.localPosition = Vector3.zero;
                headCenter.transform.localRotation = Quaternion.identity;
                headCenter.transform.localScale = Vector3.one;
                Undo.RegisterCreatedObjectUndo(headCenter, "Create HeadCenter");

                var nearestPlayerHandFollower = Undo.AddComponent<NearestPlayerHandFollower>(headCenter);

                Undo.RecordObject(nearestPlayerHandFollower, "Set Parameter");
                nearestPlayerHandFollower.followTarget = rubTarget.transform;

                var rubLeftEye = new GameObject("Rub_LeftEye");
                rubLeftEye.transform.parent = head;

                if (leftEye != null)
                {
                    rubLeftEye.transform.localPosition = leftEye.transform.localPosition;
                    rubLeftEye.transform.localRotation = leftEye.transform.localRotation;
                }
                else
                {
                    rubLeftEye.transform.localPosition = Vector3.zero;
                    rubLeftEye.transform.localRotation = Quaternion.identity;
                }
                rubLeftEye.transform.localScale = Vector3.one;
                Undo.RegisterCreatedObjectUndo(rubLeftEye, "Create Rub_LeftEye");

                var rubRightEye = new GameObject("Rub_RightEye");
                rubRightEye.transform.parent = head;

                if (rightEye != null)
                {
                    rubRightEye.transform.localPosition = rightEye.transform.localPosition;
                    rubRightEye.transform.localRotation = rightEye.transform.localRotation;
                }
                else
                {
                    rubRightEye.transform.localPosition = Vector3.zero;
                    rubRightEye.transform.localRotation = Quaternion.identity;
                }
                rubRightEye.transform.localScale = Vector3.one;
                Undo.RegisterCreatedObjectUndo(rubRightEye, "Create Rub_RightEye");

                Undo.RecordObject(lookAtIK, "Set RubIK Parameters");
                rubIK.Head = head;
                rubIK.HeadCenter = headCenter.transform;
                rubIK.LeftEye = rubLeftEye.transform;
                rubIK.RightEye = rubRightEye.transform;
                rubIK.visualTarget = rubTarget.transform;

                // RubIKセットアップ
                rubIK.animator = m_avatar;
                rubIK.RubTarget = rubTarget.transform;

            }


            Undo.RecordObject(agent, "Set RubIK and LookAtIK to Agent");
            agent.m_lookAtIK = lookAtIK;
            agent.m_rubIK = rubIK;

            // デバッグオブジェクトをセットする
            var debugViewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(DebugViewGuid));
            var debugWindowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(DebugWindowGuid));

            if(debugViewPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(debugViewPrefab);

                if (instance != null)
                {
                    Undo.RegisterCompleteObjectUndo(instance, "Add DebugView Prefab");
                    instance.transform.SetParent(LocomoterObject.transform);

                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.identity;
                    instance.transform.localScale = Vector3.one;

                    // Register the creation of the prefab instance for undo
                    Undo.RegisterCreatedObjectUndo(instance, "Add DebugView Prefab");

                    var pathViewer = instance.GetComponentInChildren<LineRenderer>();
                    var destinationView = instance.transform.Find("DestinationView");
                    var syncerAgentPos = instance.transform.Find("SyncerAgentPos");
                    Undo.RecordObject(locomotion, "Loxomorion set debug properties");
                    locomotion.m_PathViewer = pathViewer;
                    locomotion.m_destinationViewer = destinationView;

                    Undo.RecordObject(syncer, "Syncer set debug properties");
                    syncer.m_syncPositionMarker = syncerAgentPos;
                }
            }

            if (debugWindowPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(debugWindowPrefab);

                if (instance != null)
                {
                    Undo.RegisterCompleteObjectUndo(instance, "Add DebugWindow Prefab");
                    instance.transform.SetParent(LocomoterObject.transform);

                    instance.transform.localPosition = new Vector3(0, 2.5f, 0);
                    instance.transform.localRotation = Quaternion.identity;
                    instance.transform.localScale = Vector3.one;

                    // Register the creation of the prefab instance for undo
                    Undo.RegisterCreatedObjectUndo(instance, "Add DebugWindow Prefab");

                    var textMeshPro = instance.GetComponentInChildren<TextMeshProUGUI>();

                    Undo.RecordObject(agent, "Agent set debug properties");
                    agent.m_debugWindow = instance;
                    agent.m_debugText = textMeshPro;
                    
                }
            }

            // 内蔵アクションの追加
            {
                foreach(var inAgentAction in m_inAgentActionPrefabs)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(inAgentAction);

                    if(instance != null)
                    {
                        Undo.RegisterCompleteObjectUndo(instance, "Add InAgentAction Prefab");
                        instance.transform.SetParent(LocomoterObject.transform);

                        instance.transform.localPosition = Vector3.zero;
                        instance.transform.localRotation = Quaternion.identity;
                        instance.transform.localScale = Vector3.one;

                        Undo.RegisterCreatedObjectUndo(instance, "Add InAgentAction Prefab");


                        // ユーザーエージェントを設定

                        var triggers = instance.GetComponentsInChildren<IEActionTrigger>().ToList();
                        foreach(var trigger in triggers)
                        {
                            trigger.TriggerAgent = agent;
                        }

                        var actions = instance.GetComponentsInChildren<IEAction>().ToList();

                        var usableAgentList = new EnvironmentAgent[1];
                        usableAgentList[0] = agent;

                        foreach(var action in actions)
                        {

                            action.UsableAgents = usableAgentList;

                            action.AgentSetup(agent);
                        }

                    }
                }

            }

            m_avatar = null;

        }
    }
}
