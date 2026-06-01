import {themes as prismThemes} from 'prism-react-renderer';
import type {Config} from '@docusaurus/types';
import type * as Preset from '@docusaurus/preset-classic';

const config: Config = {
  title: 'CRM Docs',
  tagline: '.NET 10 · HotChocolate 15 · Next.js 16 · Native AOT',
  favicon: 'img/logo.svg',

  url: 'https://your-org.github.io',
  baseUrl: '/crm/',

  onBrokenLinks: 'throw',
  onBrokenMarkdownLinks: 'warn',

  i18n: {
    defaultLocale: 'en',
    locales: ['en'],
  },

  markdown: {
    mermaid: true,
  },
  themes: ['@docusaurus/theme-mermaid'],

  presets: [
    [
      'classic',
      {
        docs: {
          sidebarPath: './sidebars.ts',
          routeBasePath: '/',
        },
        blog: false,
        theme: {
          customCss: './src/css/custom.css',
        },
      } satisfies Preset.Options,
    ],
  ],

  themeConfig: {
    navbar: {
      title: 'CRM Docs',
      logo: {
        alt: 'CRM Logo',
        src: 'img/logo.svg',
      },
      items: [
        {type: 'docSidebar', sidebarId: 'architecture', position: 'left', label: 'Architecture'},
        {type: 'docSidebar', sidebarId: 'api',          position: 'left', label: 'GraphQL API'},
        {type: 'docSidebar', sidebarId: 'guides',       position: 'left', label: 'Guides'},
        {type: 'docSidebar', sidebarId: 'security',     position: 'left', label: 'Security'},
      ],
    },
    footer: {
      style: 'dark',
      copyright: `CRM · Built with Docusaurus`,
    },
    prism: {
      theme: prismThemes.github,
      darkTheme: prismThemes.dracula,
      additionalLanguages: ['bash', 'yaml', 'csharp', 'graphql', 'json'],
    },
    mermaid: {
      theme: {light: 'neutral', dark: 'dark'},
    },
  } satisfies Preset.ThemeConfig,
};

export default config;
