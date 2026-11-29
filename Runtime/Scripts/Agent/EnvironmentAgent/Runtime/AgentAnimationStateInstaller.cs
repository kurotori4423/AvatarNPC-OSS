using Kurotori.UdonNPC.Environment;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR

namespace Kurotori.AvatarNPC
{
    /// <summary>
    /// エージェントにアクション用ステートを追加インストールするエディタ拡張用のコンポーネント
    /// ビルド時に、既存のアニメーションコントローラーを拡張してアニメーションをインストールします
    /// </summary>
    public class AgentAnimationStateInstaller : MonoBehaviour
    {
        [SerializeField, Tooltip("導入するNPC(設定しない場合は全てのNPCに導入されます)")]
        public EnvironmentAgent[] Agents;
        [SerializeField, Tooltip("設定するステート名")]
        public string StateName;
        [SerializeField, Tooltip("設定するアニメーション")]
        public AnimationClip clip;
    }
}

#endif