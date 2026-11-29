
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

/// <summary>
/// エージェント機能のベースクラス
/// </summary>
public class IAgent : UdonSharpBehaviour
{
    /// <summary>
    /// AILocomotionで到着を通知する用のコールバック関数
    /// </summary>
    virtual public void OnArrived()
    {

    }
}
