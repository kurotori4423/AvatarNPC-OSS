# AvatarNPC

AvatarNPCはVRChatのアバターをNPCとしてワールド内で歩き回らせたり、触れ合ったり、様々な行動をカスタマイズできるUdonSharpシステムです。

[AvatarNPCの利用ガイド](https://kurotori4423.github.io/AvatarNPC-OSS/) · [変更履歴](CHANGELOG.md) · [貢献ガイド](https://github.com/kurotori4423/AvatarNPC-OSS/blob/main/CONTRIBUTING.md)

AvatarNPCには以下の機能があります

- Navmeshを使用したワールド内移動機能（OffmeshLinkにも対応）
- 「アクション」「アクショントリガー」を使用したスクリプト無しでカスタマイズ可能なNPCの行動設定システム
- NPCを複数体同時置きでもアクションの設定が容易な「環境アクション」システム
- 頭を撫でたときに首が追従するナデIK機能
- アバターにプレイヤーの方向を見させる視線IK機能
- プレイヤー間での見た目の差異を可能な限り低減したNPC同期管理

AvatarNPCには大きく２つの機能に分かれています。

・UdonIK
Udonで実装されたIK機能。現在はLookAtIKとRubIKがあります。
LookAtIKはプレイヤーの方向を、胸、首、頭をいい感じに動かして見てくれる機能です。
RubIKはプレイヤーがキャラクターの頭を撫でたときに手の動きに合わせて頭を動かして、撫でている感じを表現する機能です。

・EnvironmentAgent
Udonで実装されたカスタマイズ可能なエージェント（NPC）の行動決定システムです。NPCが取れる行動をアクションとしてワールド内に設置することで、ワールドに配置したNPCはそのアクションをおこないます。どのようなアクションを置くかで行動がカスタマイズできます。
UdonIKはEnvironmentAgentに組み込まれています。

## サンプルに使用しているアセット
- シャペル 【[https://booth.pm/ja/items/1349366](https://booth.pm/ja/items/1349366)】
- arktoon shader（シャペル用）【[https://github.com/arktoon-archive/arktoon](https://github.com/arktoon-archive/arktoon)】
