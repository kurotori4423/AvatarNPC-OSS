#if !COMPILER_UDONSHARP && UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Kurotori.UdonNPC.Environment
{
    /// <summary>NPCが向かう地点をシーンビューに表示する。</summary>
    internal static class NpcPointGizmo
    {
        // アセットをPackages配下に置いたときも同じアイコンを参照する。
        private const string IconGuid = "47f808a90ee6ba549839b320c19c0d50";

        /// <summary>到達点のアイコンを床と重ならない高さで表示する。</summary>
        internal static void Draw(Vector3 position)
        {
            Gizmos.DrawIcon(position + Vector3.up * 0.5f, AssetDatabase.GUIDToAssetPath(IconGuid), true);
        }
    }
}
#endif
