
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Kurotori.UdonNPC
{
    /// <summary>
    /// プレイヤーのトラッキングデータとボーンの差分を自動で調整する
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class PlayerAdvancedTrackingDataProvider : UdonSharpBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI m_debugText = null;
        [SerializeField]
        private GameObject m_viewDirViewerPrefab = null;
        [SerializeField, Tooltip("再計測の時間")]
        private float resyncInterval = 3.0f;
        [SerializeField, Tooltip("NPCから無視されるボタンのアニメーター （Toggleパラメーターで見た目が変わります。）")]
        private Animator m_ignoredFromNPCToggleAnimator;


        // アバター変更通知からの更新が Start より先に届いても、未登録の状態を扱えるようにする。
        [UdonSynced]
        int[] m_playerIDList = new int[0];

        /// <summary>
        /// プレイヤーの頭の回転オフセット
        /// </summary>
        [UdonSynced]
        Quaternion[] m_playerHeadOffsetRot = new Quaternion[0];

        /// <summary>
        /// AIに認識されないプレイヤーかどうかのリスト
        /// </summary>
        [UdonSynced]
        bool[] m_isIgnorePlayerList = new bool[0];

        GameObject[] viewDirViewer = null;

        bool m_debugViewEnabled = false;

        private float resyncTime = 0;
        // 最初の同期用パラメータ計算が完了したかどうか
        private bool isFirstSyncComplete = false;
        

        void Start()
        {
            if (m_ignoredFromNPCToggleAnimator)
            {
                m_ignoredFromNPCToggleAnimator.SetBool("Toggle", false);
            }

            m_debugText.enabled = m_debugViewEnabled;
        }


        public override void Interact()
        {
            ToggleDebugView();
        }

        public void ToggleDebugView()
        {
            if (m_viewDirViewerPrefab != null)
            {
                m_debugViewEnabled = !m_debugViewEnabled;
                for (int i = 0; i < viewDirViewer.Length; i++)
                {
                    viewDirViewer[i].SetActive(m_debugViewEnabled);
                }

                m_debugText.enabled = m_debugViewEnabled;
            }
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {

        }

        public void SetOwnerDelayed()
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);

            UpdatePlayerList();
            UpdateDebugText();
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            SendCustomEventDelayedSeconds(nameof(DelayedUpdate), 1.0f);
        }


        public override void OnAvatarChanged(VRCPlayerApi player)
        {
            // OnAvatarChangedはプレイヤーがワールドに入った後に最初に読み込まれたときも実行される。

            if (player.isLocal)
            {
                Networking.SetOwner(player, gameObject);

                SendCustomEventDelayedFrames(nameof(DelayedUpdate), 1);
            }

            resyncTime = Time.time + resyncInterval;
            isFirstSyncComplete = true;
        }

        public void DelayedUpdate()
        {
            if (Networking.IsOwner(gameObject))
            {
                UpdatePlayerList();
                UpdateDebugText();
            }
        }

        /// <summary>
        /// プレイヤーリストを再計算する
        /// </summary>
        void UpdatePlayerList()
        {
            // プレイヤー人数分の新しいリストを作成
            int[] newPlayerIDList = new int[VRCPlayerApi.GetPlayerCount()];
            Quaternion[] newPlayerHeadOffset = new Quaternion[VRCPlayerApi.GetPlayerCount()];

            bool[] newIsIgnorePlayerList = new bool[VRCPlayerApi.GetPlayerCount()];


            VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
            VRCPlayerApi.GetPlayers(players);

            

            for (int i = 0; i < newPlayerIDList.Length; i++)
            {
                newPlayerIDList[i] = players[i].playerId;

                var index = FindIDIndex(newPlayerIDList[i]);

                if(index > -1)
                {
                    // すでに存在するIDの場合
                    // ヘッド位置を更新する

                    if (newPlayerIDList[i] == Networking.LocalPlayer.playerId)
                    {
                        // オーナーなら再計算
                        var newPlayer = VRCPlayerApi.GetPlayerById(newPlayerIDList[i]);

                        var trackingHead = newPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation;
                        var boneHead = newPlayer.GetBoneRotation(HumanBodyBones.Head);

                        var offset = Quaternion.Inverse(boneHead) * trackingHead;

                        newPlayerHeadOffset[i] = offset;
                    }
                    else
                    {
                        newPlayerHeadOffset[i] = m_playerHeadOffsetRot[index];
                    }

                    // 無視リストを更新
                    newIsIgnorePlayerList[i] = m_isIgnorePlayerList[index];
                    
                }
                else
                {
                    // 存在しないIDの場合新規IDなので計算

                    var newPlayer = VRCPlayerApi.GetPlayerById(newPlayerIDList[i]);

                    var trackingHead = newPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation;
                    var boneHead = newPlayer.GetBoneRotation(HumanBodyBones.Head);

                    var offset = Quaternion.Inverse(boneHead) * trackingHead;

                    newPlayerHeadOffset[i] = offset;

                    newIsIgnorePlayerList[i] = false;
                }

            }

            m_playerHeadOffsetRot = newPlayerHeadOffset;

            m_playerIDList = newPlayerIDList;

            m_isIgnorePlayerList = newIsIgnorePlayerList;

            RequestSerialization();
        }

        /// <summary>
        /// プレイヤーIDから登録リストのインデックスを取得する
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        int FindIDIndex(int id)
        {
            for(int i = 0; i < m_playerIDList.Length; i++)
            {
                if (m_playerIDList[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }

        void UpdateDebugText()
        {
            if(m_debugText != null)
            {
                var str = $"Owner = {Networking.GetOwner(gameObject).playerId}\n";

                for(int i = 0; i < m_playerIDList.Length; i++)
                {
                    str += $"[{m_playerIDList[i]}]:{m_playerHeadOffsetRot[i]}\n";
                }

                m_debugText.text = str;

            }

            if(m_viewDirViewerPrefab != null)
            {
                if(viewDirViewer != null)
                {
                    for (int i = 0; i < viewDirViewer.Length; i++)
                    {
                        Destroy(viewDirViewer[i]);
                    }
                }

                viewDirViewer = new GameObject[m_playerIDList.Length];

                for(int i = 0; i <viewDirViewer.Length; i++)
                {
                    viewDirViewer[i] = Instantiate(m_viewDirViewerPrefab);
                    viewDirViewer[i].SetActive(m_debugViewEnabled);
                }
            }
        }

        public override void PostLateUpdate()
        {
            if (!Utilities.IsValid(Networking.LocalPlayer)) return;

            if (m_viewDirViewerPrefab != null)
            {

                for (int i = 0; i < m_playerIDList.Length; ++i)
                {
                    var player = VRCPlayerApi.GetPlayerById(m_playerIDList[i]);

                    if (Utilities.IsValid(player))
                    {
                        var headRot = player.GetBoneRotation(HumanBodyBones.Head);
                        var headPos = player.GetBonePosition(HumanBodyBones.Head);

                        viewDirViewer[i].transform.position = headPos;
                        viewDirViewer[i].transform.rotation = headRot * m_playerHeadOffsetRot[i];

                    }
                }
            }

            
            if(isFirstSyncComplete)
            {
                // 指定インターバル毎に再計算する。
                if(resyncTime < Time.time)
                {
                    var headRot = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation;

                    var headDir = headRot * Vector3.forward;

                    var headDirdotUp = Mathf.Abs(Vector3.Dot(headDir, Vector3.up));

                    // なす角が45以下なら更新
                    if (headDirdotUp < 0.5f)
                    {
                        Networking.SetOwner(Networking.LocalPlayer, gameObject);

                        UpdatePlayerList();
                        UpdateDebugText();
                    }

                    resyncTime = Time.time + resyncInterval;
                }
            }
        }

        public override void OnDeserialization()
        {
            UpdateDebugText();
            UpdateIgnoreToggleDisplay();
        }

        /// <summary>
        /// プレイヤーの無視状態を切り替える
        /// </summary>
        public void ChangeIgnorePlayer()
        {
            var id = FindIDIndex(Networking.LocalPlayer.playerId);
            if(id > -1)
            {
                var isIgnorePlayer = m_isIgnorePlayerList[id];

                Networking.SetOwner(Networking.LocalPlayer, gameObject);

                m_isIgnorePlayerList[id] = !isIgnorePlayer;
                UpdatePlayerList();
                UpdateDebugText();
                UpdateIgnoreToggleDisplay();
            }
        }

        /// <summary>
        /// 無視するプレイヤーかどうか
        /// </summary>
        /// <param name="playerId"></param>
        /// <returns></returns>
        public bool IsIgnorePlayer(int playerId)
        {
            var index = FindIDIndex(playerId);

            if(index > -1)
            {
                return m_isIgnorePlayerList[index];
            }

            return false;
        }

        /// <summary>
        /// 無視ボタンの見た目をアップデートする。
        /// </summary>
        private void UpdateIgnoreToggleDisplay()
        {
            if(m_ignoredFromNPCToggleAnimator != null)
            {
                var index = FindIDIndex(Networking.LocalPlayer.playerId);
                if(index > -1)
                {
                    var isIgnorePlayer = m_isIgnorePlayerList[index];

                    m_ignoredFromNPCToggleAnimator.SetBool("Toggle", isIgnorePlayer);
                }
            }
        }

        public Vector3 GetPlayerHeadDir(VRCPlayerApi player)
        {
            if (player.isLocal)
            {
                return player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation * Vector3.forward;
            }
            else
            {

                var playerID = player.playerId;

                var playerHeadRot = player.GetBoneRotation(HumanBodyBones.Head);

                var index = FindIDIndex(playerID);

                var headDir = playerHeadRot * Vector3.forward;

                if (index > -1)
                {
                    headDir = m_playerHeadOffsetRot[index] * headDir;
                }

                return headDir;
            }
        }
    }

}
