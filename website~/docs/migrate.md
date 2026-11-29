---
title: 旧版から移行する
---

旧 `.unitypackage` を使っているワールドは、プロジェクトのコピーで移行を確認してください。既存のシーン、ユーザーが編集したPrefab、Animator Controller、自作素材は参照を維持するために `.meta` ごと保管します。

1. Unityを閉じ、旧 `Assets/AvatarNPC/` と `Assets/EasySetupTools/` のうち、VPM版と重複するファイルをプロジェクト外に `.meta` ごと退避します。旧 `Assets/EasySetupTools/` が空になったら、フォルダー本体と隣の `Assets/EasySetupTools.meta` も退避します。旧EasySetupToolsで自分のモデル用に生成した `*_AgentAnimator.controller` とその `.meta` は、保存先に残してください。
2. [VCCでAvatarNPCを追加](./install.md)してからUnityを開き、C#とUdonSharpがコンパイルされることを確認します。
3. 既存のシーンにシャペルのモデルやPrefabが必要な場合は、[Shapell DemoをImport](./shapell-demo.md)します。
4. シーンとPrefabを開き、Animator Controller、UdonBehaviour、アクション、トリガーの参照を確認します。旧版とVPM版で同じGUIDを維持しているアセットは移動後も参照できます。導入時に自分で変更したオーバーライドや素材がある場合は、退避したコピーと照合してください。
5. ClientSimとVRChatで動作を確認してから、元の作業用プロジェクトにも同じ手順を適用します。

MixamoのモデルとNoto SansはVPM版の収録対象外です。既存ワールドで参照している場合は、そのワールドの利用条件に従って使用中の素材を維持するか、代替素材に差し替えてください。旧版とVPM版の本体を同じUnityプロジェクトに入れると、シーンを分けていてもGUIDやスクリプトが重複します。
