---
title: アクション一覧
---

NPCの移動やモーションを設定するためのアクションです。`Next Action` を指定すると、複数のアクションを順につなげられます。
組み合わせ方は[アクションセッティングの実例](./action-examples.md)を参照してください。

設定項目の表は現行版に対応しています。折りたたみを開くと旧版のInspector画像を参照できます。

## 基本アクション

### Move Point Action

このアクションを付けたGameObjectの位置まで移動します。SceneビューでGameObjectを動かして目的地を調整できます。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Use Align Direction | 到着時に目的地の向きに合わせるか。 |
| Use Align Position | 到着時に目的地の位置と正確に合わせるか。 |
| Is Running | ONで走り、OFFで歩きます。 |
| On Timeout Next Action | 目的地に到達できずタイムアウトしたときに実行するアクション。 |

<details>
<summary>旧版のInspector画像</summary>

![Move Point ActionのInspector](./img/actions/move-point-action.png)

</details>

### Play Anim Action

NPCのAnimatorで指定したステートを再生します。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Anim State Name | 再生するAnimatorのステート名。 |
| Facial State | 再生中の表情。 |
| Cross Fade Time | アニメーションを切り替える際のブレンド時間（秒）。 |
| Play Mode | `Loop Time` は指定回数、`Time` は指定秒数の再生で終了します。 |
| Play Time | `Time` モードでの再生時間（秒）。 |
| Loop Time | `Loop Time` モードでの再生回数。 |
| Return To Idle | 終了後にIdleへ戻すか。 |

<details>
<summary>旧版のInspector画像</summary>

![Play Anim ActionのInspector](./img/actions/play-anim-action.png)

</details>

### Move And Play Animation Action

このアクションを付けたGameObjectの位置まで移動し、指定したAnimatorのステートを再生します。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Use Align Direction | 到着時に目的地の向きに合わせるか。 |
| Use Align Position | 到着時に目的地の位置と正確に合わせるか。 |
| Is Running | ONで走り、OFFで歩きます。 |
| On Timeout Next Action | 目的地に到達できずタイムアウトしたときに実行するアクション。 |
| Anim State Name | 再生するAnimatorのステート名。 |
| Facial State | 再生中の表情。 |
| Cross Fade Time | アニメーションを切り替える際のブレンド時間（秒）。 |
| Play Mode | `Loop Time` は指定回数、`Time` は指定秒数の再生で終了します。 |
| Play Time | `Time` モードでの再生時間（秒）。 |
| Loop Time | `Loop Time` モードでの再生回数。 |
| Return To Idle | 終了後にIdleへ戻すか。OFFにすると、例えば座った姿勢から次のアクションにつなげられます。 |

<details>
<summary>旧版のInspector画像</summary>

![Move And Play Animation ActionのInspector](./img/actions/move-and-play-animation-action.png)

</details>

### Waiting Action

指定した秒数だけその場で待機します。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Waiting Time | 待機する時間（秒） |

<details>
<summary>旧版のInspector画像</summary>

![Waiting ActionのInspector](./img/actions/waiting-action.png)

</details>

### Random Walk Action

`Min Wandering Time` から `Max Wandering Time` の範囲でランダムに決まる時間、NavMesh上をランダムに移動します。コンポーネントを検索するときは `RandamWalkAction` を使います。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Min Wandering Time | 徘徊時間の下限（秒）。 |
| Max Wandering Time | 徘徊時間の上限（秒）。 |

<details>
<summary>旧版のInspector画像</summary>

![Random Walk ActionのInspector](./img/actions/random-walk-action.png)

</details>

## 特殊なアクション

### Start Random Action

`Next Actions` に登録されたアクションから、ランダムに1つを選んで実行します。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Actions | Elementで追加したアクションのどれか一つがランダムに実行される |

<details>
<summary>旧版のInspector画像</summary>

![Start Random ActionのInspector](./img/actions/start-random-action.png)

</details>

### Play Anim And Send Custom Event Action

指定したモーションを再生し、アクション開始から `Delay` 秒後に指定したUdonコンポーネントへ `SendCustomEvent` を送ります。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Anim State Name | 再生するAnimatorのステート名。 |
| Facial State | 再生中の表情。 |
| Cross Fade Time | アニメーションを切り替える際のブレンド時間（秒）。 |
| Play Mode | `Loop Time` は指定回数、`Time` は指定秒数の再生で終了します。 |
| Play Time | `Time` モードでの再生時間（秒）。 |
| Loop Time | `Loop Time` モードでの再生回数。 |
| Return To Idle | 終了後にIdleへ戻すか。 |
| Target Udon | イベントを受け取る `UdonBehaviour`。 |
| Event Name | 呼び出すカスタムイベント名。 |
| Delay | アクション開始からイベントを送るまでの時間（秒）。 |
| Is Only Owner | ONにすると、NPCのオーナーだけがイベントを送ります。 |

<details>
<summary>旧版のInspector画像</summary>

![Play Anim And Send Custom Event ActionのInspector](./img/actions/play-anim-and-send-custom-event-action.png)

</details>

### Switch Action

`Flag` の真偽で次のアクションを切り替えます。自作のUdonスクリプトから `Flag` を変更できます。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| True Action | `Flag` が `true` のときに実行するアクション。 |
| False Action | `Flag` が `false` のときに実行するアクション。 |
| Flag | 分岐に使う真偽値。 |

<details>
<summary>旧版のInspector画像</summary>

![Switch ActionのInspector](./img/actions/switch-action.png)

</details>

### Multi Switch Action

整数の `Flag` に応じて次のアクションを切り替えます。自作のUdonスクリプトから `Flag` を変更できます。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Flag | `Action List` の要素番号。先頭を選ぶには `0` を指定します。 |
| Action List | 分岐先のアクションを要素番号の順に登録します。 |

<details>
<summary>旧版のInspector画像</summary>

![Multi Switch ActionのInspector](./img/actions/multi-switch-action.png)

</details>

### State Start Anim Action

指定したステートを再生し、このアクション自身と `Lock Actions` に登録したアクションをロックします。対になる [State End Anim Action](#state-end-anim-action) が終わると、ロックが解除されます。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Lock Actions | Elementで指定したアクションが使用できなくなる |
| Anim State Name | 再生するAnimatorのステート名。 |
| Cross Fade Time | アニメーションを切り替える際のブレンド時間（秒）。 |

<details>
<summary>旧版のInspector画像</summary>

![State Start Anim ActionのInspector](./img/actions/state-start-anim-action.png)

</details>

### State End Anim Action

[State Start Anim Action](#state-start-anim-action) と組み合わせる非環境アクションです。終了時にIdleへ戻り、開始側のアクションが設定したロックを解除します。

| 項目 | 設定内容 |
| --- | --- |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| State Start Action | 対になるStateStartAnimActionを指定する |
| Anim State Name | 再生するAnimatorのステート名。 |
| Cross Fade Time | アニメーションを切り替える際のブレンド時間（秒）。 |

<details>
<summary>旧版のInspector画像</summary>

![State End Anim ActionのInspector](./img/actions/state-end-anim-action.png)

</details>

### Action Group Gurad Action

`Action List` に登録したアクションのいずれかが使用中の間、このアクションは実行候補から外れます。特定のアクションを同時に実行させたくない場合に使います。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Action List | ここに登録されたアクションが使用中はこのアクションは使用できなくなる。 |

<details>
<summary>旧版のInspector画像</summary>

![Action Group Gurad ActionのInspector](./img/actions/action-group-gurad-action.png)

</details>

### Switch Agent Action

実行するNPCに応じて、次のアクションを切り替えます。

| 項目 | 設定内容 |
| --- | --- |
| Is Environment Action | ONにすると、NPCが自律行動を選ぶ際の候補になります。 |
| Other Agent Action | ここに登録されていないエージェントが実行するアクション |
| Agent And Action | エージェントとアクションのセット |

<details>
<summary>旧版のInspector画像</summary>

![Switch Agent ActionのInspector](./img/actions/switch-agent-action.png)

</details>

## アクショントリガー限定アクション

対象プレイヤーを必要とするアクションです。[アクショントリガー](./action-triggers.md)でプレイヤーを取得し、実行するアクションや `Notice Player Actions` に設定します。

### Eye Contact Action

アクション開始時に、NPCの視線の対象をプレイヤーに設定します。プレイヤーが `Lost Distance` を超えるか、NPCの移動用Transformの正面から左右135°の範囲を外れると、その時点で `Failed Next Action` に進みます。角度の判定にはプレイヤーとNPCの水平位置を使います。

範囲内では、プレイヤーの頭の位置から前方に伸ばした線が、`Head Target` を中心とする判定球を通るかを確認します。判定が成立している時間の累計が `Eye Contact Success Time` を超えると、`Success Next Action` に進みます。

| 項目 | 設定内容 |
| --- | --- |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Success Next Action | コンタクト成功時に実行するアクション |
| Failed Next Action | コンタクト失敗時に実行するアクション |
| Head Target | 判定球の中心に使うNPCの頭ボーン。 |
| Eye Contact Limit Time | アイコンタクトを確認する猶予時間（秒） |
| Eye Contact Success Time | 成功に必要な判定成立時間の累計（秒）。 |
| Eye Contact Radius | `Head Target` を中心とする判定球の半径（m）。 |
| Lost Distance | NPCと対象プレイヤーの距離がこの値を超えると失敗します（m）。 |

<details>
<summary>旧版のInspector画像</summary>

![Eye Contact ActionのInspector](./img/actions/eye-contact-action.png)

</details>

### Follow Player Contact Action

対象プレイヤーに近づき、手が `ContactTrigger` に触れたときに設定されたモーションや表情を再生します。

| 項目 | 設定内容 |
| --- | --- |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Contact Triggers | 手の接触を検知する `ContactTrigger`。複数指定できます。 |
| Stop Distance | プレイヤーの何メートル手前で止まるか |
| Aproach Distance | 離れた時に再度追跡を開始する距離（m） |
| Run Distance | 対象が離れた時に追いかけて走り出す距離（m） |
| Lost Distance | 興味を失う距離（m） |
| Intaresting Time | 近づいてから興味を失うまでの時間（秒） |

<details>
<summary>旧版のInspector画像</summary>

![Follow Player Contact ActionのInspector](./img/actions/follow-player-contact-action.png)

</details>

### Follow Player And Play Anim Action

対象プレイヤーに近づき、指定したAnimatorのステートを再生します。実行中のキャンセルはできません。

| 項目 | 設定内容 |
| --- | --- |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Anim State Name | 再生するAnimatorのステート名。 |
| Facial Type | 再生中の表情。 |
| Is Look Player On Motion | モーションの再生中に対象プレイヤーへ視線を向けるか。 |
| Cross Fade Time | アニメーションを切り替える際のブレンド時間（秒）。 |
| Stop Distance | プレイヤーの何メートル手前で止まるか |
| Recalc Destination Distance | 追跡中に目的地を更新する移動量のしきい値（m）。 |
| Use Align Direction | 到着時に、対象プレイヤーに向き合う方向にそろえるか。 |
| Is Running | ONで走り、OFFで歩きます。 |
| Floor Collider Layer | 床判定を行うコライダーのレイヤー |

<details>
<summary>旧版のInspector画像</summary>

![Follow Player And Play Anim ActionのInspector](./img/actions/follow-player-and-play-anim-action.png)

</details>

### Player Contact Action

NPCはその場にとどまり、プレイヤーの手が `ContactTrigger` に触れたときに設定されたモーションや表情を再生します。

| 項目 | 設定内容 |
| --- | --- |
| Usable Agents | 実行を許可するNPC。空の場合はすべてのNPCが候補になります。 |
| Next Action | このアクションが終わった後に実行するアクション。 |
| Cancel Action | このアクションがキャンセルされたときに実行するアクション。 |
| Is Cancelable | アクションの実行中に、トリガーなどによる割り込みを許可するか。 |
| Contact Triggers | 手の接触を検知する `ContactTrigger`。複数指定できます。 |

<details>
<summary>旧版のInspector画像</summary>

![Player Contact ActionのInspector](./img/actions/player-contact-action.png)

</details>

### Switch By Player Action

対象プレイヤーのVRChat表示名と登録名を照合し、次のアクションを切り替えます。実行中のキャンセルはできません。

| 項目 | 設定内容 |
| --- | --- |
| Other Player Action | 登録名と一致しなかった場合に実行するアクション。 |
| PlayerName and Action | `Player Name` にVRChat表示名、`Action` に一致したときに実行するアクションを指定します。 |

<details>
<summary>旧版のInspector画像</summary>

![Switch By Player ActionのInspector](./img/actions/switch-by-player-action.png)

</details>

### Approach Player Action

対象プレイヤーへ接近し、設定した距離を保ちながら追跡します。`Eye Contact` をONにすると、アイコンタクトの成立を待ってから接近します。

| 項目 | 設定内容 |
| --- | --- |
| Stop Distance | 対象プレイヤーの何m手前で止まるか。 |
| Aproach Distance | 対象プレイヤーが離れたときに追跡を再開する距離（m）。 |
| Run Distance | 対象プレイヤーを追って走り出す距離（m）。 |
| Lost Distance | 追跡を終了する距離（m）。 |
| Intaresting Time | 最初の接近が完了してから追跡を終えるまでの時間（秒）。 |
| Eye Contact | アイコンタクトの成立を接近の条件にするか。 |
| Head Target | アイコンタクトを有効にする場合に指定する、NPCの頭のTransform。 |
| Eye Contact Limit Time | アイコンタクトの成立を待つ時間（秒）。 |
| Eye Contact Success Time | アイコンタクトが成立するまで見ている必要がある時間（秒）。 |
| Eye Contact Angle | アイコンタクトの判定角度（度）。 |
