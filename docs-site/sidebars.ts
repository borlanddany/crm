import type {SidebarsConfig} from '@docusaurus/plugin-content-docs';

const sidebars: SidebarsConfig = {
  architecture: [
    {
      type: 'category',
      label: 'Architecture',
      items: [
        'architecture/overview',
        'architecture/tech-stack',
        'architecture/aot',
      ],
    },
  ],
  api: [
    {
      type: 'category',
      label: 'GraphQL API',
      items: [
        'api/overview',
        'api/queries',
        'api/mutations',
      ],
    },
  ],
  guides: [
    {
      type: 'category',
      label: 'Guides',
      items: [
        'guides/local-dev',
        'guides/deployment',
      ],
    },
  ],
  security: [
    {
      type: 'category',
      label: 'Security',
      items: [
        'security/permissions',
        'security/keycloak',
      ],
    },
  ],
};

export default sidebars;
