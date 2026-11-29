---
title: VCCで導入する
---

## 対応環境

AvatarNPC 1.0.0の確認環境は Unity 2022.3.22f1、VRChat SDK - Worlds 3.10.4 です。Creator Companion（VCC）で新しく作る場合は **Unity 2022 World Project** を選びます。

## リポジトリを追加する

1. VCCの **Settings → Packages → Add Repository** を開きます。
2. 一覧のURLとして `https://kurotori4423.github.io/AvatarNPC-OSS/index.json` を入力し、**Add** を選びます。
3. 内容を確認して **I Understand, Add Repository** を選びます。
4. 対象のWorldsプロジェクトで **Manage Project** を開き、**AvatarNPC** を追加します。
5. Unityでプロジェクトを開き、Projectウィンドウの **Packages → AvatarNPC** を確認します。

AvatarNPC 1.0.0を追加するとき、WorldsとBaseが3.10.4以外の場合は、VCCの **Confirm Project Changes** に変更されるSDKバージョンが表示されます。既存ワールドではプロジェクトのコピーで動作を確認してください。

初めてTextMeshProを使うプロジェクトでは、Unityの **Window → TextMeshPro → Import TMP Essential Resources** で基本リソースを導入します。AvatarNPCのデバッグ表示とデモがこのリソースを使います。

[Creator Companionのコミュニティリポジトリガイド](https://vcc.docs.vrchat.com/guides/community-repositories/)

## 配布候補のZIPを検証する

配布候補を受け取った場合は、ZIPを展開し、`package.json` が直下にあるフォルダーを **Settings → Packages → User Packages → Add** で登録します。検証用のWorldsプロジェクトで **Manage Project** を開き、AvatarNPCを追加します。

導入後は[自分のモデルをNPCにする](./easy-setup.md)か、[シャペルのデモ](./shapell-demo.md)を試せます。EasySetupToolsは本体に含まれます。
