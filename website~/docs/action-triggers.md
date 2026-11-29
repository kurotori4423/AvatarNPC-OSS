---
title: アクショントリガー一覧
---

プレイヤーの参加や接近、Udonイベントをきっかけに [アクション](./actions.md) を開始できます。
設定例は[アクションセッティングの実例](./action-examples.md)を参照してください。

設定項目の表は現行版に対応しています。各節では旧版のInspector画像も開けます。

## Player Enter Trigger Trigger

プレイヤーがトリガーの範囲に入ったときに発火します。このコンポーネントと同じGameObjectにColliderを付け、`Is Trigger` をONにします。

| 項目 | 設定内容 |
| --- | --- |
| Trigger Agent | 実行するNPCを指定します。空の場合は実行可能なNPCが候補になります。 |
| Locker Actions | 登録したアクションが使用中または予約中の間は発火を見送ります。個別実行時にInspectorで設定できます。 |
| Is Broad Cast Trigger | ONで、実行可能な各NPCに `Broad Cast Action` で割り当てたアクションを実行します。OFFで、実行可能なNPCのうち1体をランダムに選びます。 |
| Action | `Is Broad Cast Trigger` がOFFのときに実行するアクション。 |
| Notice Player Actions | 個別実行時に、範囲に入ったプレイヤーを対象として渡す追加アクション。 |
| Broad Cast Action | `Is Broad Cast Trigger` がONのときに使う `ActionBroadcaster`。 |

<details>
<summary>旧版のInspector画像</summary>

![Player Enter Trigger TriggerのInspector](./img/actions/player-enter-trigger-trigger.png)

</details>

## Player Join Trigger

プレイヤーがワールドに入ったときに発火します。`Is Broad Cast Trigger` で全体実行と個別実行を切り替えます。

| 項目 | 設定内容 |
| --- | --- |
| Is Broad Cast Trigger | ONで、実行可能な各NPCに `Broad Cast Action` で割り当てたアクションを実行します。OFFで、実行可能なNPCのうち1体をランダムに選びます。 |
| Broad Cast Action | `Is Broad Cast Trigger` がONのときに使う `ActionBroadcaster`。 |
| Trigger Agent | 個別実行時の対象NPC。空の場合は実行可能なNPCが候補になります。 |
| Action | `Is Broad Cast Trigger` がOFFのときに実行するアクション。 |
| Locker Actions | 登録したアクションが使用中または予約中の間は発火を見送ります。個別実行時にInspectorで設定できます。 |
| Notice Player Actions | 個別実行時に、参加したプレイヤーを対象として渡す追加アクション。 |
| Cool Time | 直前のプレイヤー参加から、この秒数が経過するまで次の参加に反応しません。 |
| Fire Time | 反応する参加があってから、トリガーを発火するまでの時間（秒）。 |

<details>
<summary>旧版のInspector画像</summary>

![Player Join TriggerのInspector](./img/actions/player-join-trigger.png)

</details>

## Find Player Trigger

`Radius` の範囲内で最も近いプレイヤーを探し、そのプレイヤーがトリガーの正面を基準にした `Fov` の範囲内にいると発火します。

| 項目 | 設定内容 |
| --- | --- |
| Trigger Agent | 実行するNPCを指定します。空の場合は実行可能なNPCが候補になります。 |
| Locker Actions | 登録したアクションが使用中または予約中の間は発火を見送ります。 |
| Find Player Action | 発火時に実行するアクション。 |
| Notice Player Actions | 発見したプレイヤーを対象として渡すアクション。プレイヤーを参照するアクションを登録します。 |
| Fov | トリガーの正面を中心とした視野角（度）。 |
| Radius | プレイヤーを探索する半径（m）。 |
| Cool Time | 同じプレイヤーに再び反応するまでの待ち時間（秒）。 |

<details>
<summary>旧版のInspector画像</summary>

![Find Player TriggerのInspector](./img/actions/find-player-trigger.png)

</details>

## Custom Event Trigger

Udonからこのコンポーネントに `SendCustomEvent("OnInvoke")` を送ると発火します。呼び出したクライアントのローカルプレイヤーが対象になります。

| 項目 | 設定内容 |
| --- | --- |
| Trigger Agent | 実行するNPCを指定します。空の場合は実行可能なNPCが候補になります。 |
| Locker Actions | 登録したアクションが使用中または予約中の間は発火を見送ります。 |
| Action | 発火時に実行するアクション。 |
| Notice Player Actions | イベントを呼び出したプレイヤーを対象として渡す追加アクション。 |

<details>
<summary>旧版のInspector画像</summary>

![Custom Event TriggerのInspector](./img/actions/custom-event-trigger.png)

</details>
