// @ts-check

/** @type {import('@docusaurus/types').Config} */
const config = {
  title: 'AvatarNPC',
  url: 'https://kurotori4423.github.io',
  baseUrl: '/AvatarNPC-OSS/',
  organizationName: 'kurotori4423',
  projectName: 'AvatarNPC-OSS',
  trailingSlash: true,
  onBrokenLinks: 'throw',
  markdown: {
    hooks: { onBrokenMarkdownLinks: 'throw' },
  },
  i18n: {
    defaultLocale: 'ja',
    locales: ['ja'],
  },
  presets: [
    [
      'classic',
      {
        docs: {
          // ガイドをサイトの入口にし、各ページのURLを公開時も維持する。
          routeBasePath: '/',
          sidebarPath: './sidebars.js',
        },
        blog: false,
        theme: { customCss: './src/css/custom.css' },
      },
    ],
  ],
  themeConfig: {
    navbar: {
      title: 'AvatarNPC',
      items: [
        {
          href: 'https://github.com/kurotori4423/AvatarNPC-OSS',
          label: 'GitHub',
          position: 'right',
        },
      ],
    },
    colorMode: { respectPrefersColorScheme: true },
  },
};

module.exports = config;
