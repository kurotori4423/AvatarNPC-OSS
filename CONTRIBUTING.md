# AvatarNPCへの貢献

## Issueを作成する

[Issues](https://github.com/kurotori4423/AvatarNPC-OSS/issues) で似た報告を確認し、内容に合うフォームを選んでください。不具合報告では使ったUnity、VRChat SDK - Worlds、AvatarNPCのバージョンと、再現手順、期待した動作、実際の動作を記載します。機能提案では、利用場面と実現したい動作を記載します。

## Pull Requestを作成する

変更理由、検証結果、既存ワールドへの影響をテンプレートに記載してください。一緒に移す `.meta` や、追加した素材の出典とライセンスがあれば記載してください。意図的な互換性の変更には、利用者に必要な移行手順も添えてください。

- Unityでアセットを作成・移動し、`.meta` を一緒にコミットします。既存アセットを移す場合はGUIDを維持します。
- 自作素材を追加する場合はMITで配布できるものを使用します。第三者素材には再配布と改変の条件を確認し、出所とライセンスを [Third Party Notices](Third%20Party%20Notices.md) と同梱のライセンスに記載します。
- Unityプロジェクト全体、開発用の検証シーン、`Assets/SerializedUdonPrograms/` の生成物は開発環境に置きます。

## 開発環境

VRChat Worldsプロジェクトの `Packages/com.kurotori.avatarnpc/` にこのリポジトリをチェックアウトします。初回版の確認環境は Unity 2022.3.22f1、VRChat SDK - Worlds 3.10.4 です。必要に応じて **Window → TextMeshPro → Import TMP Essential Resources** で基本リソースを導入します。

## ビルドする

配布候補は Python 3.11 で生成します。リポジトリのルートで次を実行します。新しい配布ファイルはGitに追加してから実行してください。

```sh
python .github/scripts/build_vpm.py
```

`dist~/` にZIPとVPMの `index.json` が生成されます。公開済みバージョンがある場合は、前回の一覧を `--previous-listing <path>` で渡すと既存のバージョンを維持できます。タグと照合する場合は `--tag v1.0.0` のように指定します。GitHub Actionsはタグのビルド時に自動で照合します。

ドキュメントサイトは Node.js 24 で確認します。

```sh
cd 'website~'
npm ci
npm run build
npm run serve -- --host 127.0.0.1
```

ローカルのURLは `http://localhost:3000/AvatarNPC-OSS/` です。CIはZIP、VPM一覧、サイトを別々のArtifactsとして生成します。

## 公開する

1. 検証済みのZIPと `index.json` を添付して、GitHub Releaseを公開します。
2. Actionsの **Deploy documentation and VPM listing** を `main` で手動実行します。

ワークフローは最新のReleaseに添付された `index.json` をサイトのルートに置き、一覧にある全ZIPを公開URLから取得してSHA-256を照合します。サイトだけを更新するときは、手順2だけを実行します。
