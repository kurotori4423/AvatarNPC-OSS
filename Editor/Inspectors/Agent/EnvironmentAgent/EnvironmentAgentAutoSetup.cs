using Kurotori.AvatarNPC;
using Kurotori.UdonNPC.Environment;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using AnimatorController = UnityEditor.Animations.AnimatorController;

namespace Kurotori.UdonNPC
{
    /// <summary>
    /// 自動設定機能
    /// </summary>
    public class EnvironmentAgentAutoSetup : IProcessSceneWithReport
    {
        public int callbackOrder => 0;


        public void OnProcessScene(Scene scene, BuildReport report)
        {
            var sceneRootObjects = scene.GetRootGameObjects();

            List<EnvironmentAgentManager> managers = new List<EnvironmentAgentManager>();
            List<IEAction> sceneActions = new List<IEAction>();
            List<IEActionTrigger> sceneActionTriggers = new List<IEActionTrigger>();
            List<EnvironmentAgent> sceneAgents = new List<EnvironmentAgent>();
            List<ActionBroadcaster> sceneActionBroadcasters = new List<ActionBroadcaster>();

            // アニメーションステートのインストーラ
            List<AgentAnimationStateInstaller> sceneStateInstaller = new List<AgentAnimationStateInstaller>();

            foreach (var sceneRootObject in sceneRootObjects) 
            {
                var managerList = sceneRootObject.GetComponentsInChildren<EnvironmentAgentManager>();
                managers.AddRange(managerList);
            }

            if(managers.Count == 0)
            {
                // シーンに存在しない場合は終了
                return;
            }
            else if(managers.Count > 1) 
            {
                Debug.LogError($"シーンに２つ以上の{nameof(EnvironmentAgentManager)}が存在します。シーンに1つだけ置いてください。");

                return;
            }

            var manager = managers.First();

            foreach(var sceneRootObject in sceneRootObjects)
            {
                var actions = sceneRootObject.GetComponentsInChildren<IEAction>();
                sceneActions.AddRange(actions);

                var actionTriggers = sceneRootObject.GetComponentsInChildren<IEActionTrigger>();
                sceneActionTriggers.AddRange(actionTriggers);

                var agents = sceneRootObject.GetComponentsInChildren<EnvironmentAgent>();
                sceneAgents.AddRange(agents);

                var actionBroadcasters = sceneRootObject.GetComponentsInChildren<ActionBroadcaster>();
                sceneActionBroadcasters.AddRange(actionBroadcasters);

                var stateInstaller = sceneRootObject.GetComponentsInChildren<AgentAnimationStateInstaller>();
                sceneStateInstaller.AddRange(stateInstaller);
            }




            
            {
                foreach (var agent in sceneAgents)
                {
                    if (agent.m_animator == null)
                    {
                        Debug.LogError($"Agent:{agent.name} don't have an animator. Please set animator.");
                        return;
                    }

                    if(agent.m_animator.runtimeAnimatorController == null)
                    {
                        Debug.LogError($"Agent:{agent.name} don't attach AnimatorController. Please attach AnimatorController.");
                        return;
                    }

                    // エージェントのランタイムアニメーションコントローラーを複製する。
                    {
                        var originalController = agent.m_animator.runtimeAnimatorController as AnimatorController;

                        if (originalController != null)
                        {
                            var tempController = new AnimatorController();
                            tempController.name = originalController.name + "_temp";

                            // パラメーターを複製する
                            foreach (var parameter in originalController.parameters)
                            {
                                tempController.AddParameter(parameter);
                            }


                            // レイヤー情報の複製
                            for (int i = 0; i < originalController.layers.Length; i++)
                            {
                                // レイヤー設定をコピーする
                                var layer = new UnityEditor.Animations.AnimatorControllerLayer();
                                layer.name = originalController.layers[i].name;
                                layer.iKPass = originalController.layers[i].iKPass;
                                layer.avatarMask = originalController.layers[i].avatarMask;
                                layer.blendingMode = originalController.layers[i].blendingMode;
                                layer.defaultWeight = originalController.layers[i].defaultWeight;
                                layer.syncedLayerAffectsTiming = originalController.layers[i].syncedLayerAffectsTiming;
                                layer.syncedLayerIndex = originalController.layers[i].syncedLayerIndex;

                                layer.stateMachine = new UnityEditor.Animations.AnimatorStateMachine();

                                // レイヤーを追加
                                tempController.AddLayer(layer);
                                var tempLayer = tempController.layers[i];

                                var tempStateMachine = tempLayer.stateMachine;

                                // のちのTransition設定で使用するステートの名前検索用辞書
                                Dictionary<string, AnimatorState> stateDict = new Dictionary<string, AnimatorState>();

                                // ステートを複製する
                                for (int j = 0; j < originalController.layers[i].stateMachine.states.Length; j++)
                                {
                                    var originalState = originalController.layers[i].stateMachine.states[j].state;

                                    var tempState = tempStateMachine.AddState(originalState.name, originalController.layers[i].stateMachine.states[j].position);
                                    tempState.motion = originalState.motion;
                                    tempState.speed = originalState.speed;
                                    tempState.speedParameterActive = originalState.speedParameterActive;
                                    tempState.speedParameter = originalState.speedParameter;
                                    tempState.timeParameter = originalState.timeParameter;
                                    tempState.timeParameterActive = originalState.timeParameterActive;
                                    tempState.cycleOffset = originalState.cycleOffset;
                                    tempState.cycleOffsetParameter = originalState.cycleOffsetParameter;
                                    tempState.cycleOffsetParameterActive = originalState.cycleOffsetParameterActive;
                                    tempState.iKOnFeet = originalState.iKOnFeet;
                                    tempState.mirror = originalState.mirror;
                                    tempState.mirrorParameter = originalState.mirrorParameter;
                                    tempState.mirrorParameterActive = originalState.mirrorParameterActive;
                                    tempState.writeDefaultValues = originalState.writeDefaultValues;

                                    stateDict.Add(tempState.name, tempState);
                                }

                                // Anyステートからのトランジションを設定する
                                foreach (var originAnyTransition in originalController.layers[i].stateMachine.anyStateTransitions)
                                {
                                    var destinationState = originAnyTransition.destinationState;

                                    var tempDestinationState = stateDict[destinationState.name];
                                    var transition = tempStateMachine.AddAnyStateTransition(tempDestinationState);

                                    transition.hasExitTime = originAnyTransition.hasExitTime;
                                    transition.exitTime = originAnyTransition.exitTime;
                                    transition.hasFixedDuration = originAnyTransition.hasFixedDuration;
                                    transition.duration = originAnyTransition.duration;
                                    transition.offset = originAnyTransition.offset;
                                    transition.interruptionSource = originAnyTransition.interruptionSource;
                                    transition.orderedInterruption = originAnyTransition.orderedInterruption;
                                    transition.canTransitionToSelf = originAnyTransition.canTransitionToSelf;


                                    foreach (var condition in originAnyTransition.conditions)
                                    {
                                        transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
                                    }
                                }

                                // Entryからのトランジションを設定する
                                foreach (var originEntryTransition in originalController.layers[i].stateMachine.entryTransitions)
                                {
                                    var destinationState = originEntryTransition.destinationState;
                                    var tempDestinationState = stateDict[destinationState.name];
                                    var transition = tempStateMachine.AddEntryTransition(tempDestinationState);

                                    transition.isExit = originEntryTransition.isExit;
                                    transition.mute = originEntryTransition.mute;
                                    transition.solo = originEntryTransition.solo;
                                    transition.hideFlags = originEntryTransition.hideFlags;

                                    foreach (var condition in originEntryTransition.conditions)
                                    {
                                        transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
                                    }
                                }

                                // デフォルトステートを設定する
                                var defaultStateName = originalController.layers[i].stateMachine.defaultState.name;
                                var tempDefaultState = stateDict[defaultStateName];

                                tempStateMachine.defaultState = tempDefaultState;


                                // それぞれのステートからのトランジションの設定
                                for (int j = 0; j < originalController.layers[i].stateMachine.states.Length; j++)
                                {
                                    var originState = originalController.layers[i].stateMachine.states[j];
                                    var stateName = originState.state.name;
                                    var tempState = stateDict[stateName];

                                    foreach (var originTransition in originState.state.transitions)
                                    {

                                        if (!originTransition.isExit)
                                        {
                                            var destinationState = originTransition.destinationState;

                                            if (stateDict.ContainsKey(destinationState.name))
                                            {
                                                var tempDestinationState = stateDict[destinationState.name];

                                                var transition = tempState.AddTransition(tempDestinationState);

                                                transition.hasExitTime = originTransition.hasExitTime;
                                                transition.exitTime = originTransition.exitTime;
                                                transition.hasFixedDuration = originTransition.hasFixedDuration;
                                                transition.duration = originTransition.duration;
                                                transition.offset = originTransition.offset;
                                                transition.interruptionSource = originTransition.interruptionSource;
                                                transition.orderedInterruption = originTransition.orderedInterruption;
                                                transition.canTransitionToSelf = originTransition.canTransitionToSelf;

                                                foreach (var condition in originTransition.conditions)
                                                {
                                                    transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
                                                }
                                            }
                                            else
                                            {
                                                Debug.LogError($"{destinationState.name} is not exitst");
                                            }
                                        }
                                        else
                                        {

                                            var transition = tempState.AddExitTransition(originTransition.hasExitTime);

                                            transition.hasExitTime = originTransition.hasExitTime;
                                            transition.exitTime = originTransition.exitTime;
                                            transition.hasFixedDuration = originTransition.hasFixedDuration;
                                            transition.duration = originTransition.duration;
                                            transition.offset = originTransition.offset;
                                            transition.interruptionSource = originTransition.interruptionSource;
                                            transition.orderedInterruption = originTransition.orderedInterruption;
                                            transition.canTransitionToSelf = originTransition.canTransitionToSelf;

                                            foreach (var condition in originTransition.conditions)
                                            {
                                                transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
                                            }
                                        }
                                    }
                                }
                            }

                            agent.m_animator.runtimeAnimatorController = tempController;
                        }
                    }

                    // シーン内のインストーラーコンポーネントに設定されているステートを追加する
                    var controller = agent.m_animator.runtimeAnimatorController as AnimatorController;
                    var locomotionStateMachine = controller.layers[0].stateMachine;

                    HashSet<string> existStateList = new HashSet<string>();

                    // ステート名のリストを作成
                    foreach(var state in locomotionStateMachine.states)
                    {
                        existStateList.Add(state.state.name);
                    }


                    foreach(var installer in sceneStateInstaller)
                    {
                        // インストール先のエージェントがNull（全てのエージェントに登録する）
                        // または、インストール対象のエージェントの場合
                        if (!installer.Agents.Any() || installer.Agents.Contains(agent))
                        {
                            // 追加するステートが既に存在する場合は上書きしないようになっている。
                            // 存在しないステートなら追加する。
                            var newStateName = installer.StateName;
                            if (!existStateList.Contains(newStateName))
                            {

                                var state = locomotionStateMachine.AddState(installer.StateName);
                                state.motion = installer.clip;

                                // リストに追加
                                existStateList.Add(newStateName);
                            }
                        }
                    }
                }


                // エージェントのアニメーターが持つステートをリスト化してUdon内に保存
                foreach (var agent in sceneAgents)
                {
                    if(agent.m_animator == null)
                    {
                        Debug.LogError($"Agent:{agent.name} don't have an animator. Please set animator.");
                    }

                    var controller = agent.m_animator.runtimeAnimatorController as AnimatorController;

                    if(controller == null)
                    {
                        Debug.LogError($"Agent:{agent.name} animator don't set an Animator Controller. Please set Animator Controller.");
                    }
                    else
                    {
                        
                        if(controller.layers.Length > 1)
                        {
                            HashSet<string> layer0StateNames = new HashSet<string>();

                            foreach (var state in controller.layers[0].stateMachine.states)
                            {
                                layer0StateNames.Add(state.state.name);
                            }

                            agent.m_hasAnimStates = layer0StateNames.ToArray();
                        }
                    }
                }
            }

            manager.m_registerdActions = sceneActions.ToArray();
            manager.m_registerdActionBroadcaster = sceneActionBroadcasters.ToArray();
            manager.m_agents = sceneAgents.ToArray();
            manager.m_actionTriggers = sceneActionTriggers.ToArray();
        }
    }
}