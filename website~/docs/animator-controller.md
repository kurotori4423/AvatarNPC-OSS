---
title: NPC用Animator Controllerの概要
---

標準のAnimator Controllerは `Packages/com.kurotori.avatarnpc/Runtime/Animations/SampleAgentAnimator.controller` にあります。[Easy Setup Tool](./easy-setup.md)はこれを `Assets/` 配下に複製し、NPCのAnimatorに割り当てます。NPCごとのモーションや遷移は、作成された `*_AgentAnimator.controller` を開いて設定します。

## パラメーター {#parameters}

| 名前 | 型 | 用途 |
| --- | --- | --- |
| `Velocity` | Float | 移動速度に応じて待機・歩き・走りをブレンドします。 |
| `Facial` | Int | 表情ステートを切り替えます。 |
| `OffMeshLink` | Int | NavMeshのリンクを通過する際にリンクの種類を渡します。 |
| `Blink` | Float | NPCがまばたきの進行に応じて0〜1の値を書き込みます。標準Controllerではパラメーターが定義されており、独自のまばたき演出から参照できます。 |

## Locomotionレイヤー {#locomotion}

レイヤー0です。移動用の `IDLE`、NavMeshのリンクを通過するときのステート、アクションとして再生するモーションを置きます。

<details>
<summary>旧版のLocomotionレイヤーの画像</summary>

![AnimatorのLocomotionレイヤー](./img/animator-controller/locomotion-layer.png)

</details>

### IDLEステート {#idle}

`IDLE` のBlend Treeは `Velocity` に応じて、待機の `Idle_short`（0）、歩きの `Walk`（1.5）、走りの `Run`（3.6）をブレンドします。クリップを差し替えるには、Animatorウィンドウで `IDLE` をダブルクリックし、Blend TreeのInspectorで該当する `Motion` に使いたいクリップを指定します。

<details>
<summary>旧版のIDLEステートの設定画像</summary>

![IDLEのVelocity Blend Tree](./img/animator-controller/idle-blend-tree.png)

</details>

### OffMeshLinkのステート {#off-mesh-link}

NPCがNavMeshのリンクを通過するとき、`OffMeshLink` に次の値が入ります。数値を遷移条件に使うことで、リンクの種類に応じたモーションを設定できます。

| 値 | 種類 |
| --- | --- |
| 0 | リンクを通過していない |
| 1 | `Jump` |
| 2 | `Passthrough` |
| 3 | `Teleport` |
| 4 | `Custom1` |
| 5 | `Custom2` |
| 6 | `Custom3` |

標準のLocomotionレイヤーには、`OffMeshLink = 1` で `IDLE` から `OFFNeshLink_JUMP` に移る遷移が設定されています。他の種類に専用のモーションを付ける場合は、対応する値を条件にした遷移を追加します。

### アクションステート {#action-states}

通常の遷移に接続されていないステートは、[アクション](./actions.md)の `Anim State Name` にステート名を指定して呼び出します。

| ステート名 | モーション |
| --- | --- |
| `Greeting` | 挨拶する |
| `StandToSit` | 立った姿勢から座る |
| `SittingIdle` | 座った姿勢で待機する |
| `SitToStand` | 座った姿勢から立ち上がる |
| `Viewing` | 遠くを見る |
| `IdleMotion1` | 背伸びして待機姿勢に戻る |
| `IdleMotion2` | 左手を眺めて待機姿勢に戻る |
| `IdleMotion3` | 身体を左右に振って運動する |
| `Joy` | 喜ぶ |
| `Suprise` | 驚く |
| `Sorrow` | がっかりする |
| `Angry` | 怒ったり悔しがったりする |

<details>
<summary>旧版のアクションステートの設定画像</summary>

![Locomotionレイヤーのアクションステート](./img/animator-controller/action-states.png)

</details>

### Agent Animation State Installer {#state-installer}

ワールドで使いたいモーションは、シーン上のGameObjectに **Agent Animation State Installer** を追加して設定できます。シーンの処理時に、対象NPCのLocomotionレイヤーへステートを追加します。同名のステートがある場合は既存の設定が使われます。

| 項目 | 設定内容 |
| --- | --- |
| `Agents` | 追加先のNPC。空の場合はシーン内の全NPCが対象です。 |
| `State Name` | 追加するステート名。アクションの `Anim State Name` にも同じ名前を指定します。 |
| `Clip` | 再生するアニメーションクリップ。 |

手順は[自作のモーションを使う例](./action-examples.md#animation-state-installer)にあります。

<details>
<summary>旧版のAgent Animation State Installerの設定画像</summary>

![Agent Animation State Installerの設定](./img/animator-controller/animation-state-installer.png)

</details>

## Facialレイヤー {#facial}

レイヤー1です。整数パラメーター `Facial` で表情ステートを切り替えます。モデル固有の表情を使うには、Easy Setup Toolの**アニメーター設定**で対応するクリップを指定するか、生成されたControllerで対象ステートの `Motion` を差し替えます。

| 値 | ステート名 | 表情 |
| --- | --- | --- |
| 0 | `Natural` | デフォルトの表情 |
| 1 | `Joy` | 喜び |
| 2 | `Fun` | 楽しい |
| 3 | `Angry` | 怒り |
| 4 | `Sorrow` | 悲しみ |
| 5 | `Suprised` | 驚き |
| 6 | `Sleep` | 眠っているとき |
| 7 | `Rubbing` | 頭を撫でられているとき |
| 8 | `Custom1` | 独自の表情 |
| 9 | `Custom2` | 独自の表情 |
| 10 | `Custom3` | 独自の表情 |
| 11 | `Custom4` | 独自の表情 |
| 12 | `Custom5` | 独自の表情 |

アクションの表情設定では、値0が `Neutral` と表示されます。

<details>
<summary>旧版のFacialレイヤーの画像</summary>

![AnimatorのFacialレイヤー](./img/animator-controller/facial-layer.png)

</details>
