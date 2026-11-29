
using Kurotori.UdonNPC.Environment;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

/// <summary>
/// アクションをロックするトグルボタン
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class LockActionToggle : UdonSharpBehaviour
{
    [SerializeField]
    private IEAction[] m_lockActions;

    [SerializeField]
    Animator m_switchVisual;
    [SerializeField]
    string m_toggleParamName = "Toggle";

    [UdonSynced(UdonSyncMode.None), FieldChangeCallback(nameof(Flag))]
    private bool m_flag = false;

    public bool Flag
    {
        get { return m_flag; }
        set
        {
            m_flag = value;

            if (Networking.IsOwner(gameObject))
            {
                RequestSerialization();
            }
            
            foreach(var action in m_lockActions)
            {
                action.IsLock = m_flag;
            }

            m_switchVisual.SetBool(m_toggleParamName, m_flag);
        }
    }

    void Start()
    {
        foreach (var action in m_lockActions)
        {
            action.IsLock = m_flag;
        }

        m_switchVisual.SetBool(m_toggleParamName, m_flag);
    }

    public override void Interact()
    {
        if (!Networking.IsOwner(gameObject))
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        }

        Flag = !Flag;
    }
}
