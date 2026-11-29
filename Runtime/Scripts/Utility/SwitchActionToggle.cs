using UnityEngine;
using UdonSharp;
using Kurotori.UdonNPC.Environment;
using VRC.SDKBase;

/// <summary>
/// Switchアクションの状態を切り替えるトグルサンプル
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class SwitchActionToggle : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None),FieldChangeCallback(nameof(Flag))]
    private bool m_flag = false;
    public bool Flag
    {
        get { return m_flag; }
        set 
        { 
            m_flag = value;

            if(Networking.IsOwner(gameObject))
            {
                RequestSerialization();
            }

            m_switchAction.Flag = m_flag;
            m_switchVisual.SetBool(m_toggleParamName, m_flag);
        }
    }

    [SerializeField]
    SwitchAction m_switchAction;
    [SerializeField]
    Animator m_switchVisual;
    [SerializeField]
    string m_toggleParamName = "Toggle";

    void Start()
    {
        m_switchAction.Flag = m_flag;
        m_switchVisual.SetBool(m_toggleParamName, m_flag);
    }

    public override void Interact()
    {
        if(!Networking.IsOwner(gameObject))
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        }

        Flag = !Flag;
    }

}
