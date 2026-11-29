---
title: アクションセッティングの実例
---

[Easy Setup Toolで作成したNPC](./easy-setup.md)に、プレイヤーへの反応やワールド内での行動を追加します。シーンに `AgentManager` を1つ配置し、移動を含む例では床のNavMeshをベイクしておきます。

各例の折りたたみには旧版の設定画像を掲載しています。操作やファイルの場所は本文を参照してください。

## アクションとトリガーの組み合わせ

AvatarNPCのNPCは、`EnvironmentAgent` で行動を選び、`LookAtIK` でプレイヤーの方を見る、`RubIK` で頭を撫でる手の動きに合わせて頭を動かす、といった反応をします。

- **環境アクション**は `Is Environment Action` をONにしたアクションです。NPCは実行可能な環境アクションからランダムに次の行動を選びます。
- **非環境アクション**は `Is Environment Action` をOFFにしたアクションです。前のアクションの `Next Action` や、プレイヤーの参加・接近などに反応するアクショントリガーから実行します。
- **トリガーのロック**には `Locker Actions` を使います。登録したアクションが実行中または予約中は発火を見送ります。同じトリガーが何度も発火し、反応が途中で最初に戻るのを防げます。
- **割り込み時の片付け**には `Cancel Action` を使います。実行中のアクションがキャンセル可能で、指定した `Cancel Action` を実行できる場合は、`Cancel Action` を終えてからトリガーのアクションに移ります。

個々の設定項目は[アクション一覧](./actions.md)と[アクショントリガー一覧](./action-triggers.md)を参照してください。

## NPCが近づき、触った場所に応じて反応する {#touch-reactions}

1. **AvatarNPC → Easy Setup Tool → 基本設定 → 内蔵アクション・トリガー**に、パッケージの `Runtime/Prefabs/Actions/InAgentAction/FindPlayerTrigger.prefab` を追加してNPCをセットアップします。このPrefabには、プレイヤーを見つけるトリガー、アイコンタクトの判定、接近して接触に反応するアクションが入っています。
2. NPCのアーマチュアで `Hips`、`Spine`、`Chest` の子に空のGameObjectを1つずつ作り、`ContactTrigger_Hips`、`ContactTrigger_Spine`、`ContactTrigger_Chest` と名前を付けます。
3. それぞれに **Contact Trigger** を追加し、下の表のように設定します。GameObjectの位置と `Radius` で手が反応する範囲を調整します。
4. NPCに組み込まれた `FindPlayerTrigger` 配下の `FollowPlayerContact` を選び、**Follow Player Contact Action** の `Contact Triggers` に3つの **Contact Trigger** を登録します。

| GameObject | Anim State Name | Facial |
| --- | --- | --- |
| `ContactTrigger_Spine`（お腹） | `Joy` | `Joy` |
| `ContactTrigger_Chest`（胸） | `Angry` | `Angry` |
| `ContactTrigger_Hips`（腰） | `Suprise` | `Suprised` |

表情だけを変える場合は `Only Facial` をONにします。モデル固有の表情を割り当てている場合は `Custom1`〜`Custom5` も使えます。ClientSimで再生し、NPCがプレイヤーに近づいたあと、設定した箇所に手を近づけて反応を確認します。

<details>
<summary>旧版のタッチポイントと接触アクションの設定画像</summary>

![タッチポイントのHierarchy](./img/action-examples/contact-points-hierarchy.png)

![Contact Triggerの設定](./img/action-examples/contact-trigger-inspector.png)

![Follow Player Contact Actionの設定](./img/action-examples/follow-player-contact.png)

</details>

### 自作のモーションを使う {#animation-state-installer}

**Agent Animation State Installer** を使うと、シーンの処理時にNPCのAnimator Controllerへステートを追加できます。自作クリップや利用できる購入クリップを指定でき、同名のステートがすでにある場合は既存の設定が使われます。

1. シーンに空のGameObjectを作り、**Agent Animation State Installer** を追加します。
2. `State Name` に `TouchStomach` を入力します。`Clip` には、[シャペルのデモをImport](./shapell-demo.md)した先の `Animations/TouchStomach.anim`、または使いたい別のクリップを指定します。
3. `Agents` に対象のNPCを指定します。空の場合はシーン内のすべてのNPCが対象です。
4. お腹に付けた **Contact Trigger** の `Anim State Name` も `TouchStomach` に変更し、`Only Facial` をOFFにして再生を確認します。

ステートを追加するごとに **Agent Animation State Installer** を1つ設定します。標準Controllerに含まれるステートは[アクションステート一覧](./animator-controller.md#action-states)で確認できます。

<details>
<summary>旧版のアニメーション追加手順の画像</summary>

![Agent Animation State Installerの項目](./img/action-examples/state-installer-inspector.png)

![Agent Animation State Installerの追加](./img/action-examples/state-installer-component.png)

![TouchStomachクリップの選択](./img/action-examples/touch-stomach-clip.png)

![TouchStomachステートの設定](./img/action-examples/touch-stomach-installer.png)

</details>

## 指定した場所でモーションを再生する {#move-and-play}

パッケージの `Runtime/Prefabs/Actions/MoveAndPlayAnimAction.prefab` から始めるか、次のように組みます。

1. シーンに空のGameObjectを作り、NPCに移動してほしい位置に置きます。
2. **Move And Play Animation Action** を追加し、`Anim State Name` と `Facial State` に `Joy` を設定します。
3. `Play Mode` を `Loop Time`、`Loop Time` を `1` にすると、到着してからモーションを1回再生します。

アクションを付けたGameObjectが目的地です。別のモーションを再生するときは、NPCのAnimatorにあるステート名を指定するか、[ステートを追加](#animation-state-installer)します。

<details>
<summary>旧版の移動・再生アクションの設定画像</summary>

![Move And Play Animation Actionの設定](./img/action-examples/move-and-play.png)

</details>

## プレイヤーがエリアに入るとNPCが走ってくる {#enter-area}

パッケージの `Runtime/Prefabs/Actions/PlayerEnterTriggerTrigger.prefab` が設定例です。

1. トリガーを置きたい位置にGameObjectを作り、**Sphere Collider** を追加して `Is Trigger` をONにします。
2. 子に空のGameObjectを作り、NPCに走ってきてほしい位置に置きます。**Move Point Action** を追加し、`Is Running` をON、`Is Environment Action` をOFFにします。
3. 親に **Player Enter Trigger Trigger** を追加し、`Is Broad Cast Trigger` をOFFにします。`Action` に手順2の **Move Point Action** を指定します。対象を1体に絞る場合は `Trigger Agent` を設定します。

<details>
<summary>旧版の移動先とエリア進入トリガーの設定画像</summary>

![走って向かうMove Point Actionの設定](./img/action-examples/enter-move-point.png)

![Player Enter Trigger Triggerの個別実行設定](./img/action-examples/enter-trigger.png)

</details>

### 複数のNPCに同じ反応をさせる {#broadcast}

1. トリガーの子に空のGameObjectを作り、**Action Broadcaster** を追加します。その `Action` に、先ほどの **Move Point Action** を指定します。
2. **Player Enter Trigger Trigger** の `Is Broad Cast Trigger` をONにし、`Broad Cast Action` に手順1の **Action Broadcaster** を指定します。`Trigger Agent` を設定していた場合は、全体で実行できるよう空にします。
3. 対象から外したいNPCは、**Action Broadcaster** の `Ignore Agent List` に登録できます。

**Action Broadcaster** は指定したアクションのGameObjectをNPCごとに複製します。複数のアクションを連結する場合は、起点のアクションの子に後続アクションを置くと一緒に複製されます。

<details>
<summary>旧版の全体実行の設定画像</summary>

![Action Broadcasterに移動アクションを割り当てる例](./img/action-examples/enter-broadcaster.png)

![Player Enter Trigger Triggerの全体実行設定](./img/action-examples/enter-trigger-broadcast.png)

</details>

## 椅子に座ってランダムにモーションを再生する {#chair-actions}

パッケージの `Runtime/Prefabs/Actions/ChairAction.prefab` に、座る・待つ・立ち上がる流れが設定されています。モーションを増やしたい場合は以下の構成で組みます。

`ChairActions` を作り、直下に `MoveToChair`、`StartChairState`、`RandomAction`、`EndChairState` を作ります。`RandomAction` の子に、再生するモーションごとのGameObjectを置きます。

| GameObject | コンポーネント | 設定 |
| --- | --- | --- |
| `MoveToChair` | **Move Point Action** | GameObjectを椅子に合わせ、`Use Align Direction` と `Use Align Position` をONにします。`Next Action` は `StartChairState` です。 |
| `StartChairState` | **State Start Anim Action** | `Is Environment Action` をOFFにし、`Anim State Name` を `StandToSit`、`Next Action` を `RandomAction` にします。`Lock Actions` に `MoveToChair` を入れます。 |
| `RandomAction` | **Start Random Action** | `Is Environment Action` をOFFにし、`Next Actions` に子の **Play Anim Action** を登録します。 |
| `RandomAction` の子 | **Play Anim Action** | `Is Environment Action` と `Return To Idle` をOFFにし、`Anim State Name` に再生するステート名を入れます。`Next Action` と `Cancel Action` は `EndChairState` です。 |
| `EndChairState` | **State End Anim Action** | `State Start Action` を `StartChairState`、`Anim State Name` を `SitToStand` にします。終了時に椅子への移動をロック解除します。 |

標準Animatorにある `SittingIdle` から試せます。元の例では `SittingClap`、`SittingTalking`、`SittingAngry` を候補にしていました。これらを使う場合は、用意したクリップを[ステートとして追加](#animation-state-installer)してから、同じ名前を `Anim State Name` に指定します。外部クリップを入手して差し替える手順は[AvatarNPCのモーションを差し替えてみよう。【Mixamoを使って】](https://note.com/kurotori4423/n/n2635bed87dcb)を参照できます。

<details>
<summary>旧版の椅子アクションの構成と設定画像</summary>

![椅子アクションのHierarchy](./img/action-examples/chair-hierarchy.png)

![椅子アクションのコンポーネント構成](./img/action-examples/chair-components.png)

![椅子へ移動するアクション](./img/action-examples/chair-move-to.png)

![座るときのState Start Anim Action](./img/action-examples/chair-start.png)

![立ち上がるときのState End Anim Action](./img/action-examples/chair-end.png)

![SittingClapを再生する設定](./img/action-examples/chair-clap.png)

![SittingTalkingを再生する設定](./img/action-examples/chair-talk.png)

![SittingAngryを再生する設定](./img/action-examples/chair-angry.png)

![再生するモーションをランダムに選ぶ設定](./img/action-examples/chair-random.png)

</details>

## スイッチを押すとNPCが所定の位置で遠くを見る {#interact-switch}

1. SceneにCollider付きのCubeを置き、`Cube_ON` と名付けます。子に `Trigger` と `MoveToPoint` を作り、`MoveToPoint` の子に `PlayAnim` を作ります。
2. `PlayAnim` に **Play Anim Action** を追加し、`Is Environment Action` をOFF、`Anim State Name` を `Viewing`、`Facial State` を `Fun` にします。
3. `MoveToPoint` をNPCに立ってほしい位置に置き、**Move Point Action** を追加します。`Is Environment Action` をOFF、`Is Running` をONにし、`Next Action` に `PlayAnim` を指定します。
4. `Trigger` に **Custom Event Trigger** を追加し、`Action` に `MoveToPoint` のアクションを指定します。
5. `Cube_ON` に **Interact Send Custom Event** を追加します。`Interaction Text` に `Viewing`、`Udon` に `Trigger` の **Custom Event Trigger**、`Event Name` に `OnInvoke` を指定します。

<details>
<summary>旧版のスイッチとアクションの設定画像</summary>

![スイッチのHierarchy](./img/action-examples/switch-hierarchy.png)

![Viewingを再生するPlay Anim Actionの設定](./img/action-examples/switch-play-animation.png)

![MoveToPointの設定](./img/action-examples/switch-move-point.png)

![Custom Event Triggerの設定](./img/action-examples/switch-custom-event.png)

![Interact Send Custom Eventの設定](./img/action-examples/switch-interact.png)

</details>

## ワールドに参加したプレイヤーを出迎える {#greet-on-join}

パッケージの `Runtime/Prefabs/Actions/SayHelloActionTriggers.prefab` をシーンに置くと、実行可能な各NPCが参加したプレイヤーに近づき、挨拶します。自分で組む場合は次のように設定します。

1. 空のGameObject `SayHello` を作り、子の `SayHelloEvent` に **Follow Player And Play Anim Action** を追加します。`Stop Distance` を `3`、`Anim State Name` を `Greeting` にします。
2. `SayHello` に **Player Join Trigger** と **Action Broadcaster** を追加します。**Action Broadcaster** の `Action` に `SayHelloEvent` のアクションを指定します。
3. **Player Join Trigger** の `Is Broad Cast Trigger` をONにして、`Broad Cast Action` に手順2の **Action Broadcaster** を指定します。`Fire Time` は参加から発火までの時間、`Cool Time` は直前の参加から再び反応できるようになるまでの時間です。

1体だけで挨拶する場合は `Is Broad Cast Trigger` をOFFにし、**Player Join Trigger** の `Action` に `SayHelloEvent` のアクションを直接指定します。必要に応じて `Trigger Agent` で対象のNPCを指定します。

<details>
<summary>旧版の参加時の挨拶の設定画像</summary>

![参加時に挨拶するアクションのHierarchy](./img/action-examples/greeting-hierarchy.png)

![Greetingを再生するFollow Player And Play Anim Actionの設定](./img/action-examples/greeting-animation.png)

![Player Join TriggerとAction Broadcasterの設定](./img/action-examples/greeting-trigger.png)

</details>
