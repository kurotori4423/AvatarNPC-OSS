---
title: 自分のモデルをNPCにする
---

## モデルをセットアップする

1. Unityでモデルの **Rig → Animation Type** を **Humanoid** に設定し、有効なAvatarが割り当てられたAnimatorを持つモデルをシーンに置きます。
2. メニューから **AvatarNPC → Easy Setup Tool** を開き、ウィンドウ上部にシーンのモデルのAnimatorを指定します。
3. **詳細設定** で Animator Controller の保存先を `Assets/` 配下に指定します。初期値は `Assets/NPCController` です。
4. **セットアップ!** を押します。モデルはNPC用の階層に入り、複製されたAnimator Controllerが割り当てられます。

モデル固有の表情を使う場合は **アニメーター設定** で対応するクリップを指定します。**基本設定** では見た目のレイヤーや、NPCに組み込むアクション・トリガーのPrefabを選べます。

標準のステートやモーションの差し替え方は[NPC用Animator Controllerの概要](./animator-controller.md)を参照してください。

## シーンで歩かせる

1. `Packages/com.kurotori.avatarnpc/Runtime/Prefabs/AgentManager.prefab` をシーンに1つ置きます。
2. 床のNavMeshをベイクし、NPCを移動可能な範囲に置きます。
3. `Runtime/Prefabs/Actions/MovePointAction.prefab` などのアクションをシーンに配置します。
4. Worlds SDKのClientSimを有効にして **Play** を押し、NPCの動きを確認します。

配置例は[シャペルのデモ](./shapell-demo.md)で確認できます。
NPCの動きや反応を増やすときは、[アクションセッティングの実例](./action-examples.md)を参照してください。

## 日本語が四角で表示される場合

Unity EditorでTextMeshProのフォントに日本語のグリフがない場合、デバッグ表示などの文字が四角になります。VRChatクライアント上ではフォールバックフォントによって補われるため、実際の見え方はVRChatクライアントで確認してください。ワールド独自のUIでフォントを指定する場合は、そのUIが必要とする文字を含むフォントを使ってください。
